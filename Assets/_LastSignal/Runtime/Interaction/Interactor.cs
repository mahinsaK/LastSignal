using UnityEngine;

namespace LastSignal
{
    /// <summary>
    /// Finds the single focused interactable with one ray per frame, caches it while the same collider stays in view,
    /// and recomputes its prompt only when the target or the session state changes.
    /// </summary>
    public sealed class Interactor : MonoBehaviour
    {
        [SerializeField] Transform viewOrigin;
        [SerializeField] float range = 2.8f;
        [SerializeField] LayerMask mask = ~0;

        GameSession session;
        Collider focusedCollider;
        int promptVersion = -1;
        readonly RaycastHit[] viewHits = new RaycastHit[32];
        ThirdPersonCamera follow;

        public IInteractable Current { get; private set; }
        public InteractionPrompt CurrentPrompt { get; private set; }
        /// <summary>Bumped whenever <see cref="CurrentPrompt"/> changes, so the HUD only rebuilds text when needed.</summary>
        public int PromptRevision { get; private set; }

        public void Bind(GameSession owner)
        {
            session = owner;
            follow = owner.Player.GetComponentInChildren<ThirdPersonCamera>();
            if (viewOrigin == null) Debug.LogError("[LastSignal] Interactor.viewOrigin is not assigned (use the player camera).", this);
        }

        void Update()
        {
            if (session == null || viewOrigin == null) return;
            if (session.Mode != GameMode.Playing)
            {
                SetFocus(null, null);
                return;
            }

            Collider hitCollider = null;
            if (follow == null)
            {
                if (Physics.Raycast(viewOrigin.position, viewOrigin.forward, out var hit, range, mask, QueryTriggerInteraction.Ignore))
                    hitCollider = hit.collider;
            }
            else
            {
                var cameraTransform = follow.View.transform;
                var count = Physics.RaycastNonAlloc(cameraTransform.position, cameraTransform.forward, viewHits,
                    range + Vector3.Distance(cameraTransform.position, transform.position) + 1f, mask, QueryTriggerInteraction.Ignore);
                var nearest = float.PositiveInfinity;
                for (int i = 0; i < count; i++)
                {
                    var candidate = viewHits[i];
                    if (candidate.transform.IsChildOf(transform) || candidate.distance >= nearest) continue;
                    nearest = candidate.distance;
                    hitCollider = candidate.collider;
                }
                if (hitCollider != null)
                {
                    // Camera distance must never grant long-distance interaction or reach through a wall.
                    var reachOrigin = transform.position + Vector3.up * 1.1f;
                    var closest = hitCollider.ClosestPoint(reachOrigin);
                    var delta = closest - reachOrigin;
                    if (delta.magnitude > range) hitCollider = null;
                    else if (delta.sqrMagnitude > 0.01f && Physics.Raycast(reachOrigin, delta.normalized, out var block, delta.magnitude, mask, QueryTriggerInteraction.Ignore)
                        && block.collider != hitCollider && !block.transform.IsChildOf(transform)
                        && block.collider.GetComponentInParent<IInteractable>() != hitCollider.GetComponentInParent<IInteractable>()) hitCollider = null;
                }
            }

            if (hitCollider != focusedCollider)
            {
                var target = hitCollider != null ? hitCollider.GetComponentInParent<IInteractable>() : null;
                // A disabled behaviour is not interactable.
                if (target is Behaviour behaviour && !behaviour.isActiveAndEnabled) target = null;
                SetFocus(hitCollider, target);
            }
            RefreshPrompt();

            if (session.Input.InteractPressed && Current != null) session.TryInteract(Current);
        }

        void SetFocus(Collider hitCollider, IInteractable target)
        {
            focusedCollider = hitCollider;
            if (ReferenceEquals(target, Current)) return;
            Current = target;
            promptVersion = -1;
            RefreshPrompt();
        }

        void RefreshPrompt()
        {
            var version = session.State.Version;
            if (version == promptVersion && !(Current is IVolatilePrompt)) return;
            promptVersion = version;
            var next = Current != null ? Current.GetPrompt(session) : InteractionPrompt.None;
            if (next.Equals(CurrentPrompt)) return;
            CurrentPrompt = next;
            PromptRevision++;
        }

        /// <summary>Forces a prompt refresh, e.g. after an object toggled without changing session state.</summary>
        public void Invalidate() => promptVersion = -1;
    }
}
