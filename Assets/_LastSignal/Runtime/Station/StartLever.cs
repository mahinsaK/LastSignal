using UnityEngine;

namespace LastSignal
{
    public sealed class StartLever : MonoBehaviour, IInteractable
    {
        [SerializeField] PowerPanel panel;

        public InteractionPrompt GetPrompt(GameSession session) => panel.LeverPrompt(session);

        public void Interact(GameSession session) => panel.PullLever(session);
    }
}
