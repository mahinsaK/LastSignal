using System.Collections;
using UnityEngine;

namespace LastSignal
{
    /// <summary>
    /// World consequence of a fact: shows/hides objects, swaps materials, enables lights, and optionally rotates a
    /// pivot (gate, bridge). It initialises from the current snapshot and then listens, so it is correct regardless
    /// of whether it existed when the fact was first set. Colliders listed in <see cref="enableAfterMotion"/> switch
    /// on only after the motion finishes, so the player never stands on moving collision.
    /// </summary>
    public sealed class FactVisual : MonoBehaviour
    {
        [SerializeField] GameSession session;
        [SerializeField] FactDefinition fact;
        [SerializeField] GameObject[] showWhenSet = new GameObject[0];
        [SerializeField] GameObject[] hideWhenSet = new GameObject[0];
        [SerializeField] Renderer[] recolor = new Renderer[0];
        [SerializeField] Material setMaterial;
        [Header("Optional motion")]
        [SerializeField] Transform pivot;
        [SerializeField] Vector3 setLocalEuler;
        [SerializeField] float motionSeconds = 2f;
        [SerializeField] Collider[] enableAfterMotion = new Collider[0];
        [SerializeField] Collider[] disableWhenSet = new Collider[0];

        bool applied;

        public FactDefinition Fact => fact;
        public bool IsApplied => applied;
        public bool MotionComplete { get; private set; }

        void Start()
        {
            if (session == null || session.State == null || fact == null)
            {
                Debug.LogError("[LastSignal] FactVisual needs a GameSession and a FactDefinition.", this);
                return;
            }
            Apply(session.State.Progression.Has(fact), true);
            session.State.Progression.FactSet += OnFactSet;
        }

        void OnDestroy()
        {
            if (session != null && session.State != null) session.State.Progression.FactSet -= OnFactSet;
        }

        void OnFactSet(string id)
        {
            if (fact != null && id == fact.Id) Apply(true, false);
        }

        void Apply(bool isSet, bool instant)
        {
            foreach (var go in showWhenSet) if (go != null) go.SetActive(isSet);
            foreach (var go in hideWhenSet) if (go != null) go.SetActive(!isSet);
            foreach (var c in disableWhenSet) if (c != null) c.enabled = !isSet;
            if (!isSet)
            {
                foreach (var c in enableAfterMotion) if (c != null) c.enabled = false;
                MotionComplete = false;
                return;
            }
            if (applied) return;
            applied = true;
            if (setMaterial != null) foreach (var r in recolor) if (r != null) r.sharedMaterial = setMaterial;
            if (pivot == null || instant) FinishMotion();
            else StartCoroutine(Move());
        }

        IEnumerator Move()
        {
            var from = pivot.localRotation;
            var to = Quaternion.Euler(setLocalEuler);
            for (var t = 0f; t < motionSeconds; t += Time.deltaTime)
            {
                var k = Mathf.SmoothStep(0f, 1f, t / motionSeconds);
                pivot.localRotation = Quaternion.Slerp(from, to, k);
                yield return null;
            }
            FinishMotion();
        }

        void FinishMotion()
        {
            if (pivot != null) pivot.localRotation = Quaternion.Euler(setLocalEuler);
            foreach (var c in enableAfterMotion) if (c != null) c.enabled = true;
            MotionComplete = true;
        }
    }
}
