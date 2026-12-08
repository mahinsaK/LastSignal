using UnityEngine;

namespace LastSignal
{
    /// <summary>
    /// First-person movement: walk/sprint, mouse or stick look, jump, gravity and grounding via CharacterController.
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
        CharacterController controller;
        Vector3 planarVelocity;
        Vector3 impulse;
        float verticalVelocity;
        float pitch;
        float lastGroundedTime = float.NegativeInfinity;

        public bool IsSprinting { get; private set; }
        public bool IsGrounded { get; private set; }
        public Transform CameraPivot => cameraPivot;
        public float HorizontalSpeed => planarVelocity.magnitude;

        void Awake() => controller = GetComponent<CharacterController>();

        public void Bind(GameSession owner)
        {
            session = owner;
            if (cameraPivot == null) Debug.LogError("[LastSignal] PlayerController.cameraPivot is not assigned.", this);
        }

        void Update()
        {
            if (session == null || session.Mode != GameMode.Playing) return;
            Look();
            Move(Time.deltaTime);
        }

        void Look()
        {
            var look = session.Input.Look;
            if (look == Vector2.zero) return;
            Vector2 delta;
            if (session.Input.LookIsPointer) delta = look * LastSignalSettings.LookSensitivity;
            else delta = look * (gamepadLookSpeed * Time.deltaTime);
            if (LastSignalSettings.InvertY) delta.y = -delta.y;
            transform.Rotate(0f, delta.x, 0f, Space.Self);
            pitch = Mathf.Clamp(pitch - delta.y, -pitchLimit, pitchLimit);
            cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        void Move(float dt)
        {
            var input = Vector2.ClampMagnitude(session.Input.Move, 1f);
            var moving = input.sqrMagnitude > 0.01f;
            IsSprinting = session.State.Survival.TickStamina(dt, session.Input.SprintHeld && input.y > 0.1f, moving);

            var target = (transform.right * input.x + transform.forward * input.y) * (IsSprinting ? sprintSpeed : walkSpeed);
            planarVelocity = Vector3.MoveTowards(planarVelocity, target, acceleration * dt);

            IsGrounded = controller.isGrounded;
            if (IsGrounded)
            {
                lastGroundedTime = Time.time;
                if (verticalVelocity < 0f) verticalVelocity = groundedStickForce;
            }
            if (session.Input.JumpPressed && Time.time - lastGroundedTime <= coyoteTime)
            {
                verticalVelocity = Mathf.Sqrt(2f * jumpHeight * -gravity);
                lastGroundedTime = float.NegativeInfinity;
                session.State.Survival.SpendJumpStamina();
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
            pitch = 0f;
            if (cameraPivot != null) cameraPivot.localRotation = Quaternion.identity;
        }
    }
}
