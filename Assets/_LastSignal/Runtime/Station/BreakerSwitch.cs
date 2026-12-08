using UnityEngine;

namespace LastSignal
{
    /// <summary>One breaker on the <see cref="PowerPanel"/>. Its label shows letter, symbol, name, load and ON/OFF in text.</summary>
    public sealed class BreakerSwitch : MonoBehaviour, IInteractable
    {
        [SerializeField] PowerPanel panel;
        [SerializeField] int circuitIndex;
        [SerializeField] Transform handle;
        [SerializeField] TextMesh label;
        [SerializeField] Renderer lamp;
        [SerializeField] Material lampOn;
        [SerializeField] Material lampOff;

        public int CircuitIndex => circuitIndex;

        public InteractionPrompt GetPrompt(GameSession session) => panel.BreakerPrompt(session, circuitIndex);

        public void Interact(GameSession session) => panel.ToggleBreaker(session, circuitIndex);

        public void ShowState(bool on)
        {
            if (handle != null) handle.localRotation = Quaternion.Euler(on ? -35f : 35f, 0f, 0f);
            if (lamp != null && lampOn != null && lampOff != null) lamp.sharedMaterial = on ? lampOn : lampOff;
            if (label != null)
            {
                var c = panel.Model.Circuit(circuitIndex);
                label.text = $"{c.letter} {c.symbol}\n{c.label}\n{c.loadKw} kW\n[{(on ? "ON" : "OFF")}]";
            }
        }
    }
}
