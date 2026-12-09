using UnityEngine;
using UnityEngine.InputSystem;

namespace LastSignal
{
    /// <summary>Orbit rotation is owned by the controller. This boom resolves world collision in LateUpdate.</summary>
    [DefaultExecutionOrder(100)]
    public sealed class ThirdPersonCamera : MonoBehaviour
    {
        [SerializeField] Transform followTarget;
        [SerializeField] Camera view;
        [SerializeField] float distance = 4f;
        [SerializeField] float shoulder = 0.45f;
        [SerializeField] float collisionRadius = 0.18f;
        readonly RaycastHit[] hits = new RaycastHit[32];
        PlayerController player;
        float currentDistance;
        public Camera View => view;
        public float Distance => currentDistance;

        void Awake() { player = followTarget != null ? followTarget.GetComponent<PlayerController>() : null; Snap(); }
        public void Snap() { currentDistance = distance; Resolve(0f); }
        void LateUpdate()
        {
            if (view == null || followTarget == null) return;
            if (player != null && player.MotionActive && Mouse.current != null)
                distance = Mathf.Clamp(distance - Mouse.current.scroll.ReadValue().y * 0.003f, 2.4f, 5.5f);
            Resolve(Time.unscaledDeltaTime);
        }
        void Resolve(float dt)
        {
            if (view == null || followTarget == null) return;
            // A pivot at shoulder height gives the player a stable reference while orbiting.
            transform.position = followTarget.position + Vector3.up * 1.5f;
            var desired = transform.rotation * new Vector3(shoulder, 0.15f, -distance);
            var length = desired.magnitude;
            var direction = desired / length;
            var allowed = length;
            int count = Physics.SphereCastNonAlloc(transform.position, collisionRadius, direction, hits, length,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (!hits[i].transform.IsChildOf(followTarget)) allowed = Mathf.Min(allowed, Mathf.Max(0.08f, hits[i].distance - 0.08f));
            // Pull in immediately at obstacles; ease out without passing through them.
            currentDistance = dt <= 0f || allowed < currentDistance ? allowed : Mathf.Lerp(currentDistance, allowed, 1f - Mathf.Exp(-10f * dt));
            view.transform.position = transform.position + direction * currentDistance;
            view.transform.rotation = transform.rotation;
        }
    }
}
