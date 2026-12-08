using UnityEngine;

namespace LastSignal
{
    /// <summary>
    /// Picks up an item once. The pickup is recorded as the fact <c>pickup:&lt;placementId&gt;</c>, so repeated
    /// interaction, double input or a re-enabled object can never grant the item twice.
    /// </summary>
    public sealed class PickupInteractable : Interactable
    {
        [Tooltip("Stable placement id, unique in the scene, e.g. camp.power_cable.")]
        [SerializeField] string placementId;
        [SerializeField] ItemDefinition item;
        [SerializeField, Min(1)] int count = 1;
        [Tooltip("Optional clue added to the journal when picked up.")]
        [SerializeField] ClueDefinition clueOnPickup;
        [Tooltip("Object hidden once collected (defaults to this GameObject).")]
        [SerializeField] GameObject visualRoot;

        public string PlacementId => placementId;
        public ItemDefinition Item => item;
        public string PickupFact => "pickup:" + placementId;

        public override InteractionPrompt GetPrompt(GameSession session)
        {
            if (item == null) return InteractionPrompt.None;
            if (session.State.Progression.Has(PickupFact)) return InteractionPrompt.None;
            return InteractionPrompt.Ready($"Take {item.DisplayName}", item.Description);
        }

        public override void Interact(GameSession session)
        {
            if (item == null || !session.State.Progression.Set(PickupFact)) return;
            session.State.Inventory.Add(item.Id, count);
            if (clueOnPickup != null) session.State.Journal.Add(clueOnPickup.Id);
            session.Feedback.Pickup(count > 1 ? $"Picked up {item.DisplayName} x{count}." : $"Picked up {item.DisplayName}.");
            (visualRoot != null ? visualRoot : gameObject).SetActive(false);
        }
    }
}
