using UnityEngine;

namespace LastSignal
{
    /// <summary>
    /// Camera-relative third-person movement with CharacterController grounding, sprint and jump.
    /// Reads input only through <see cref="InputRouter"/>, which is silent outside gameplay context.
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

        GameSession session;
        InputRouter previewInput;
        CharacterController controller;
        Vector3 planarVelocity;
        Vector3 impulse;
        float verticalVelocity;
        float pitch = 12f;
        float cameraYaw;
        bool thirdPerson;
        float lastGroundedTime = float.NegativeInfinity;

        public bool IsSprinting { get; private set; }
        public bool IsGrounded { get; private set; }
        public bool JustJumped { get; private set; }
        public Transform CameraPivot => cameraPivot;
        public float HorizontalSpeed => planarVelocity.magnitude;
        public bool MotionActive => session != null ? session.Mode == GameMode.Playing : previewInput != null && previewInput.Current == InputRouter.Context.Gameplay;
        InputRouter ActiveInput => session != null ? session.Input : previewInput;

        void Awake() => controller = GetComponent<CharacterController>();

        public void Bind(GameSession owner)
        {
            session = owner;
            thirdPerson = GetComponentInChildren<ThirdPersonCamera>() != null;
            cameraYaw = transform.eulerAngles.y;
            if (cameraPivot == null) Debug.LogError("[LastSignal] PlayerController.cameraPivot is not assigned.", this);
        }

        /// <summary>Use the same movement motor in isolated asset previews without mission/survival systems.</summary>
        public void BindPreview(InputRouter input)
        {
            session = null;
            previewInput = input;
            thirdPerson = GetComponentInChildren<ThirdPersonCamera>() != null;
            cameraYaw = transform.eulerAngles.y;
        }

        void Update()
        {
            if (!MotionActive) return;
            Look();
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

        void Move(float dt)
        {
            JustJumped = false;
            var input = Vector2.ClampMagnitude(ActiveInput.Move, 1f);
            var moving = input.sqrMagnitude > 0.01f;
            IsSprinting = session != null
                ? session.State.Survival.TickStamina(dt, ActiveInput.SprintHeld && input.y > 0.1f, moving)
                : ActiveInput.SprintHeld && moving;

            var heading = thirdPerson ? Quaternion.Euler(0f, cameraYaw, 0f) : transform.rotation;
            var direction = heading * new Vector3(input.x, 0f, input.y);
            var target = direction * (IsSprinting ? sprintSpeed : walkSpeed);
            if (thirdPerson && moving)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), 650f * dt);
            if (thirdPerson) cameraPivot.rotation = Quaternion.Euler(pitch, cameraYaw, 0f);
            planarVelocity = Vector3.MoveTowards(planarVelocity, target, acceleration * dt);

            IsGrounded = controller.isGrounded;
            if (IsGrounded)
            {
                lastGroundedTime = Time.time;
                if (verticalVelocity < 0f) verticalVelocity = groundedStickForce;
            }
            if (ActiveInput.JumpPressed && Time.time - lastGroundedTime <= coyoteTime)
            {
                verticalVelocity = Mathf.Sqrt(2f * jumpHeight * -gravity);
                JustJumped = true;
                lastGroundedTime = float.NegativeInfinity;
                if (session != null) session.State.Survival.SpendJumpStamina();
            }
            verticalVelocity += gravity * dt;

            impulse = Vector3.MoveTowards(impulse, Vector3.zero, 12f * dt);
            controller.Move((planarVelocity + impulse + Vector3.up * verticalVelocity) * dt);
        }

        /// <summary>Push used by the placeholder agent on contact. Decays quickly; never launches the player upward.</summary>
        public void AddImpulse(Vector3 velocity)
        {
            velocity.y = 0f;
            impulse += velocity;
        }

        public void Teleport(Vector3 position, Quaternion yaw)
        {
            controller.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw.eulerAngles.y, 0f));
            controller.enabled = true;
            planarVelocity = impulse = Vector3.zero;
            verticalVelocity = 0f;
            pitch = thirdPerson ? 12f : 0f;
            cameraYaw = yaw.eulerAngles.y;
            if (cameraPivot != null) cameraPivot.rotation = Quaternion.Euler(pitch, cameraYaw, 0f);
            var follow = GetComponentInChildren<ThirdPersonCamera>();
            if (follow != null) follow.Snap();
        }
    }
}
