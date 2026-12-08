using UnityEngine;

namespace LastSignal
{
    /// <summary>
    /// A barred gate that can only be opened from its "inside" (the +forward side of this transform).
    /// Opening it sets a fact; <see cref="FactVisual"/> swings it open. Used as the station-to-camp shortcut.
    /// </summary>
    public sealed class OneWayGate : Interactable, IVolatilePrompt
    {
        [SerializeField] FactDefinition openFact;
        [SerializeField] string lockedFromOutsideText = "Barred from the other side.";

        public override InteractionPrompt GetPrompt(GameSession session)
        {
            if (openFact == null || session.State.Progression.Has(openFact)) return InteractionPrompt.None;
            return IsOnOpeningSide(session.Player.transform.position)
                ? InteractionPrompt.Ready($"Lift the bar: {displayName}", "Opens a shortcut.")
                : InteractionPrompt.Blocked(displayName, lockedFromOutsideText);
        }

        public override void Interact(GameSession session)
        {
            if (openFact == null || !IsOnOpeningSide(session.Player.transform.position)) return;
            if (session.State.Progression.Set(openFact)) session.Feedback.Success("The gate swings open. A shortcut back to camp.");
        }

        public bool IsOnOpeningSide(Vector3 position) =>
            Vector3.Dot(position - transform.position, transform.forward) > 0f;
    }
}
