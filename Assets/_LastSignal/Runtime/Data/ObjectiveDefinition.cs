using UnityEngine;

namespace LastSignal
{
    /// <summary>
    /// An objective is derived entirely from facts: it is visible once every <see cref="ShowWhen"/> fact is set
    /// and complete once <see cref="CompleteWhen"/> is set. It holds no runtime state of its own.
    /// </summary>
    [CreateAssetMenu(menuName = "Last Signal/Objective", fileName = "Objective_")]
    public sealed class ObjectiveDefinition : ScriptableObject
    {
        [SerializeField] string id;
        [SerializeField] string text;
        [SerializeField] FactDefinition[] showWhen = new FactDefinition[0];
        [SerializeField] FactDefinition completeWhen;

        public string Id => id;
        public string Text => text;
        public FactDefinition[] ShowWhen => showWhen;
        public FactDefinition CompleteWhen => completeWhen;

        /// <summary>Authoring/test helper. Do not call on shared assets during play.</summary>
        public void Configure(string newId, string newText, FactDefinition complete, params FactDefinition[] show)
        {
            id = newId;
            text = newText;
            completeWhen = complete;
            showWhen = show ?? new FactDefinition[0];
        }

        public static ObjectiveDefinition Create(string id, string text, FactDefinition complete, params FactDefinition[] show)
        {
            var objective = CreateInstance<ObjectiveDefinition>();
            objective.Configure(id, text, complete, show);
            objective.name = id;
            return objective;
        }

        public bool IsVisible(ProgressionState progression)
        {
            foreach (var fact in showWhen)
            {
                if (fact != null && !progression.Has(fact.Id)) return false;
            }
            return true;
        }

        public bool IsComplete(ProgressionState progression) =>
            completeWhen != null && progression.Has(completeWhen.Id);
    }
}
