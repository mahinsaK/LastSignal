using System;
using UnityEngine;

namespace LastSignal
{
    /// <summary>
    /// Camera-relative third-person movement with CharacterController grounding, sprint, jump, wading and surface
    /// swimming. Reads input only through <see cref="InputRouter"/>, which is silent outside gameplay context.
    /// Water comes from <see cref="WaterBody"/>; scenes without one never wade or swim.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerController : MonoBehaviour
    {
        [SerializeField] Transform cameraPivot;
        [SerializeField] float walkSpeed = 4.2f;
        [SerializeField] float sprintSpeed = 7f;
        [SerializeField] float acceleration = 14f;
        [SerializeField] float jumpHeight = 1.1f;
        [SerializeField] float gravity = -22f;
        [SerializeField] float groundedStickForce = -2f;
        [Tooltip("Degrees per second at full stick deflection.")]
        [SerializeField] float gamepadLookSpeed = 160f;
        [SerializeField] float pitchLimit = 85f;
        [SerializeField] float coyoteTime = 0.12f;
        [Tooltip("Camera distance change per mouse-wheel unit.")]
        [SerializeField] float wheelZoomStep = 0.003f;
        [Tooltip("Camera distance change per second with gamepad shoulders held.")]
        [SerializeField] float gamepadZoomSpeed = 3f;
        [SerializeField] SwimSettings swim = new SwimSettings();

        GameSession session;
        InputRouter previewInput;
        CharacterController controller;
        ThirdPersonCamera follow;
        Vector3 planarVelocity;
        float verticalVelocity;
        float pitch = 12f;
        float cameraYaw;
        bool thirdPerson;
        float lastGroundedTime = float.NegativeInfinity;
        float nextShoreSearch;
        bool shoreKnown;
        Vector2 nearestLand;
        Vector3 lastLandPosition;

        public bool IsSprinting { get; private set; }
        public bool IsGrounded { get; private set; }
        public bool JustJumped { get; private set; }
        public WaterState Water { get; private set; } = WaterState.Dry;
        public bool IsSwimming => Water == WaterState.Swimming;
        /// <summary>Water surface minus feet height while in water; 0 when dry.</summary>
        public float WaterDepth { get; private set; }
        /// <summary>Horizontal distance to the nearest land while swimming; 0 otherwise.</summary>
        public float OffshoreDistance { get; private set; }
        public bool BeyondSwimWarning => IsSwimming && OffshoreDistance > swim.warnDistance;
        public SwimSettings Swim => swim;
        public float WalkSpeed => walkSpeed;
        public float SprintSpeed => sprintSpeed;
        public Transform CameraPivot => cameraPivot;
        public float HorizontalSpeed => planarVelocity.magnitude;
        public bool MotionActive => session != null ? session.Mode == GameMode.Playing : previewInput != null && previewInput.Current == InputRouter.Context.Gameplay;
        InputRouter ActiveInput => session != null ? session.Input : previewInput;

        /// <summary>Raised when the player starts wading, starts swimming or leaves the water.</summary>
        public event Action<WaterState> WaterStateChanged;
        /// <summary>Raised once each time the player swims past the warning distance.</summary>
        public event Action SwimWarning;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            lastLandPosition = transform.position;
        }

        public void Bind(GameSession owner)
        {
            session = owner;
            BindCommon();
            if (cameraPivot == null) Debug.LogError("[LastSignal] PlayerController.cameraPivot is not assigned.", this);
        }

        /// <summary>Use the same movement motor in isolated asset previews without mission/survival systems.</summary>
        public void BindPreview(InputRouter input)
        {
            session = null;
            previewInput = input;
            BindCommon();
        }

        void BindCommon()
        {
            follow = GetComponentInChildren<ThirdPersonCamera>();
            thirdPerson = follow != null;
            cameraYaw = transform.eulerAngles.y;
        }

        void Update()
        {
            if (!MotionActive) return;
            Look();
            Zoom(Time.deltaTime);
            Move(Time.deltaTime);
        }

        void Look()
        {
            var look = ActiveInput.Look;
            if (look == Vector2.zero)
            {
                if (thirdPerson) cameraPivot.rotation = Quaternion.Euler(pitch, cameraYaw, 0f);
                return;
            }
            Vector2 delta;
            if (ActiveInput.LookIsPointer) delta = look * LastSignalSettings.LookSensitivity;
            else delta = look * (gamepadLookSpeed * Time.deltaTime);
            if (LastSignalSettings.InvertY) delta.y = -delta.y;
            if (thirdPerson)
            {
                cameraYaw += delta.x;
                pitch = Mathf.Clamp(pitch - delta.y, -30f, 58f);
                cameraPivot.rotation = Quaternion.Euler(pitch, cameraYaw, 0f);
            }
            else
            {
                transform.Rotate(0f, delta.x, 0f, Space.Self);
                pitch = Mathf.Clamp(pitch - delta.y, -pitchLimit, pitchLimit);
                cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            }
        }

        void Zoom(float dt)
        {
            if (follow == null) return;
            var z = ActiveInput.Zoom;
            if (z == 0f) return;
            follow.AdjustDistance(ActiveInput.ZoomIsPointer ? -z * wheelZoomStep : -z * gamepadZoomSpeed * dt);
        }

        float FeetHeight => transform.position.y + controller.center.y - controller.height * 0.5f;

        void Move(float dt)
        {
            JustJumped = false;
            var input = Vector2.ClampMagnitude(ActiveInput.Move, 1f);
            var moving = input.sqrMagnitude > 0.01f;

            UpdateWaterState();
            var swimming = IsSwimming;

            if (swimming)
            {
                IsSprinting = session != null
                    ? session.State.Survival.TickSwim(dt, ActiveInput.SprintHeld, moving, Time.time)
                    : ActiveInput.SprintHeld && moving;
            }
            else
            {
                IsSprinting = session != null
                    ? session.State.Survival.TickStamina(dt, ActiveInput.SprintHeld && input.y > 0.1f, moving)
                    : ActiveInput.SprintHeld && moving;
            }

            var heading = thirdPerson ? Quaternion.Euler(0f, cameraYaw, 0f) : transform.rotation;
            var direction = heading * new Vector3(input.x, 0f, input.y);
            float speed;
            if (swimming) speed = IsSprinting ? swim.fastSwimSpeed : swim.swimSpeed;
            else speed = (IsSprinting ? sprintSpeed : walkSpeed) * (Water == WaterState.Wading ? SwimRules.WadeFactor(WaterDepth, swim) : 1f);
            var target = direction * speed;
            if (thirdPerson && moving)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), (swimming ? 260f : 650f) * dt);
            if (thirdPerson) cameraPivot.rotation = Quaternion.Euler(pitch, cameraYaw, 0f);
            planarVelocity = Vector3.MoveTowards(planarVelocity, target, (swimming ? acceleration * 0.35f : acceleration) * dt);

            if (swimming)
            {
                IsGrounded = false;
                ApplyShoreLimit(dt);
                // Float: ease the feet toward the float depth instead of falling. No jumping in deep water.
                var targetFeet = surfaceHeight - swim.floatDepth;
                verticalVelocity = Mathf.Clamp((targetFeet - FeetHeight) * 3f, -2.5f, 2.5f);
            }
            else
            {
                IsGrounded = controller.isGrounded;
                if (IsGrounded)
                {
                    lastGroundedTime = Time.time;
                    if (verticalVelocity < 0f) verticalVelocity = groundedStickForce;
                    if (Water == WaterState.Dry) lastLandPosition = transform.position;
                }
                if (ActiveInput.JumpPressed && Time.time - lastGroundedTime <= coyoteTime)
                {
                    verticalVelocity = Mathf.Sqrt(2f * jumpHeight * -gravity);
                    JustJumped = true;
                    lastGroundedTime = float.NegativeInfinity;
                    if (session != null) session.State.Survival.SpendJumpStamina();
                }
                verticalVelocity += gravity * dt;
            }

            controller.Move((planarVelocity + Vector3.up * verticalVelocity) * dt);
        }

        float surfaceHeight;

        void UpdateWaterState()
        {
            var inWater = WaterBody.TryGetSurface(transform.position, out surfaceHeight);
            var depth = inWater ? surfaceHeight - FeetHeight : 0f;
            WaterDepth = Mathf.Max(0f, depth);
            var next = SwimRules.Next(Water, inWater, depth, swim);
            if (next == Water) return;
            var wasSwimming = IsSwimming;
            Water = next;
            if (wasSwimming && !IsSwimming)
            {
                OffshoreDistance = 0f;
                shoreKnown = false;
                if (session != null) session.State.Survival.EndSwim();
            }
            if (IsSwimming)
            {
                // Carry momentum into the water, but stop any fall so the swimmer settles at the surface.
                verticalVelocity = 0f;
                nextShoreSearch = 0f;
            }
            WaterStateChanged?.Invoke(next);
        }

        /// <summary>
        /// Keeps swimmers near land: warn past <see cref="SwimSettings.warnDistance"/>, and beyond
        /// <see cref="SwimSettings.limitDistance"/> remove the outward part of the swim and push toward the nearest land.
        /// </summary>
        void ApplyShoreLimit(float dt)
        {
            if (Time.time >= nextShoreSearch)
            {
                nextShoreSearch = Time.time + swim.shoreSearchInterval;
                var here = new Vector2(transform.position.x, transform.position.z);
                var wasBeyondWarning = BeyondSwimWarning;
                shoreKnown = ShoreSearch.FindNearestLand(here, WaterBody.GroundHeight, surfaceHeight, swim.limitDistance + 40f, 5f,
                    out nearestLand, out var distance);
                if (shoreKnown) OffshoreDistance = distance;
                else
                {
                    // Far out with no land in range (for example after a teleport): head back to where land was last stood on.
                    nearestLand = new Vector2(lastLandPosition.x, lastLandPosition.z);
                    OffshoreDistance = Vector2.Distance(here, nearestLand);
                }
                if (!wasBeyondWarning && BeyondSwimWarning) SwimWarning?.Invoke();
            }
            if (OffshoreDistance <= swim.limitDistance) return;
            var toLand = new Vector3(nearestLand.x - transform.position.x, 0f, nearestLand.y - transform.position.z);
            if (toLand.sqrMagnitude < 0.01f) return;
            toLand.Normalize();
            var outward = Vector3.Dot(planarVelocity, -toLand);
            if (outward > 0f) planarVelocity += toLand * outward;
            planarVelocity += toLand * (swim.pushBackSpeed * 2f * dt);
            planarVelocity = Vector3.ClampMagnitude(planarVelocity, Mathf.Max(swim.fastSwimSpeed, swim.pushBackSpeed));
        }

        public void Teleport(Vector3 position, Quaternion yaw)
        {
            controller.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw.eulerAngles.y, 0f));
            controller.enabled = true;
            planarVelocity = Vector3.zero;
            verticalVelocity = 0f;
            pitch = thirdPerson ? 12f : 0f;
            cameraYaw = yaw.eulerAngles.y;
            if (Water != WaterState.Dry)
            {
                var was = Water;
                Water = WaterState.Dry;
                WaterDepth = OffshoreDistance = 0f;
                shoreKnown = false;
                if (session != null) session.State.Survival.EndSwim();
                if (was != Water) WaterStateChanged?.Invoke(Water);
            }
            if (cameraPivot != null) cameraPivot.rotation = Quaternion.Euler(pitch, cameraYaw, 0f);
            var camera = follow != null ? follow : GetComponentInChildren<ThirdPersonCamera>();
            if (camera != null) camera.Snap();
        }
    }
}
