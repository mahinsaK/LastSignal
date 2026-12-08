using UnityEngine;

namespace LastSignal
{
    /// <summary>The official military radio. Opens the tuning panel once the station can actually operate it.</summary>
    public sealed class RadioConsole : MonoBehaviour, IInteractable
    {
        [SerializeField] RadioStation station;

        public InteractionPrompt GetPrompt(GameSession session)
        {
            const string name = "Field radio";
            if (session.State.Progression.Has(station.TransmittedFact)) return InteractionPrompt.Blocked(name, "Contact made. Help is coming.");
            var reason = station.BlockingReason(session.State.Progression);
            return reason == null ? InteractionPrompt.Ready($"Operate: {name}") : InteractionPrompt.Blocked($"Operate: {name}", reason);
        }

        public void Interact(GameSession session) => session.UI.OpenTuning(station);
    }
}
