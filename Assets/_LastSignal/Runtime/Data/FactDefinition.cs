using UnityEngine;

namespace LastSignal
{
    /// <summary>
    /// A named progression fact such as <c>station.power_on</c>. The asset is a read-only definition;
    /// whether the fact is true in the current run lives in <see cref="ProgressionState"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "Last Signal/Fact", fileName = "Fact_")]
    public sealed class FactDefinition : ScriptableObject
    {
        [Tooltip("Stable semantic id. Never rename once referenced by saves or tests.")]
        [SerializeField] string id;
        [SerializeField, TextArea] string description;

        public string Id => id;
        public string Description => description;

        /// <summary>Authoring/test helper. Do not call on shared assets during play.</summary>
        public void Configure(string newId, string newDescription)
        {
            id = newId;
            description = newDescription;
        }

        public static FactDefinition Create(string id, string description = "")
        {
            var fact = CreateInstance<FactDefinition>();
            fact.Configure(id, description);
            fact.name = id;
            return fact;
        }
    }
}
