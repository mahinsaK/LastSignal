using UnityEngine;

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
        [SerializeField] float minDistance = 2.4f;
        [SerializeField] float maxDistance = 5.5f;
        [Tooltip("While the pivot is above water, the camera is kept at least this far above the surface, so the view never splits at the waterline.")]
        [SerializeField] float waterClearance = 0.25f;
        readonly RaycastHit[] hits = new RaycastHit[32];
        float currentDistance;
        public Camera View => view;
        public float Distance => currentDistance;
        public float TargetDistance => distance;

        void Awake() => Snap();
        public void Snap() { currentDistance = distance; Resolve(0f); }

        /// <summary>Changes the desired boom length. Input is read by the player controller through the InputRouter.</summary>
        public void AdjustDistance(float delta) => distance = Mathf.Clamp(distance + delta, minDistance, maxDistance);

        void LateUpdate()
        {
            if (view == null || followTarget == null) return;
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
            var position = transform.position + direction * currentDistance;
            if (WaterBody.TryGetSurface(transform.position, out var surface) && transform.position.y > surface)
                position.y = Mathf.Max(position.y, surface + Mathf.Min(waterClearance, transform.position.y - surface));
            view.transform.position = position;
            view.transform.rotation = transform.rotation;
        }
    }
}
