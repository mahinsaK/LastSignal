using UnityEngine;

namespace LastSignal
{
    public enum ItemKind
    {
        /// <summary>Essential for progression. Can only be removed by the repair that needs it.</summary>
        RepairPart,
        /// <summary>Used up for a survival benefit.</summary>
        Consumable,
    }

    [CreateAssetMenu(menuName = "Last Signal/Item", fileName = "Item_")]
    public sealed class ItemDefinition : ScriptableObject
    {
        [Tooltip("Stable semantic id, e.g. item.power_cable.")]
        [SerializeField] string id;
        [SerializeField] string displayName;
        [SerializeField, TextArea] string description;
        [SerializeField] ItemKind kind;
        [Tooltip("Health restored when a Consumable is used.")]
        [SerializeField] float healthRestore;

        public string Id => id;
        public string DisplayName => displayName;
        public string Description => description;
        public ItemKind Kind => kind;
        public float HealthRestore => healthRestore;

        /// <summary>Authoring/test helper. Do not call on shared assets during play.</summary>
        public void Configure(string newId, string newName, string newDescription, ItemKind newKind, float newHealthRestore = 0f)
        {
            id = newId;
            displayName = newName;
            description = newDescription;
            kind = newKind;
            healthRestore = newHealthRestore;
        }

        public static ItemDefinition Create(string id, string name, ItemKind kind, float healthRestore = 0f)
        {
            var item = CreateInstance<ItemDefinition>();
            item.Configure(id, name, string.Empty, kind, healthRestore);
            item.name = id;
            return item;
        }
    }
}
