using UnityEngine;

namespace LastSignal
{
    /// <summary>Inspecting the station records the diagnosis fact and shows a fault list that reflects real state.</summary>
    public sealed class StationDiagnostics : MonoBehaviour, IInteractable
    {
        [SerializeField] RadioStation station;

        public InteractionPrompt GetPrompt(GameSession session) =>
            InteractionPrompt.Ready(session.State.Progression.Has(station.DiagnosedFact)
                ? "Check station faults"
                : "Inspect the radio station");

        public void Interact(GameSession session)
        {
            if (session.State.Progression.Set(station.DiagnosedFact))
                session.Feedback.Info("You understand what's wrong. Check your objectives [J].");
            session.UI.OpenReader("RADIO STATION - DIAGNOSIS", "Inspected in person", station.StatusReport(session.State.Progression));
        }
    }
}
