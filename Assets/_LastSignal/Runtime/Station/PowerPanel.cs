using System.Text;
using UnityEngine;

namespace LastSignal
{
    /// <summary>
    /// Power restoration challenge. Inputs: breaker positions (<see cref="BreakerSwitch"/>) and the start lever
    /// (<see cref="StartLever"/>). Prerequisite: the generator lead is installed. Output: the power fact.
    /// Failure explains itself and keeps every breaker where the player left it.
    /// </summary>
    public sealed class PowerPanel : MonoBehaviour
    {
        [SerializeField] int capacityKw = 4;
        [SerializeField] CircuitSpec[] circuits = new CircuitSpec[0];
        [SerializeField] FactDefinition cableFact;
        [SerializeField] FactDefinition powerFact;
        [SerializeField] TextMesh loadDisplay;
        [SerializeField] BreakerSwitch[] switches = new BreakerSwitch[0];

        PowerGridModel model;

        public PowerGridModel Model => model ??= new PowerGridModel(capacityKw, circuits);
        public FactDefinition PowerFact => powerFact;

        void Start() => RefreshVisuals(false);

        public bool IsPowered(GameSession session) => powerFact != null && session.State.Progression.Has(powerFact);

        public InteractionPrompt BreakerPrompt(GameSession session, int index)
        {
            var c = Model.Circuit(index);
            var name = $"Breaker {c.letter} {c.symbol} {c.label} ({c.loadKw} kW)";
            if (IsPowered(session)) return InteractionPrompt.Blocked(name, "The generator is running. Leave the breakers alone.");
            return InteractionPrompt.Ready($"Switch {(Model.IsOn(index) ? "OFF" : "ON")}: {name}");
        }

        public void ToggleBreaker(GameSession session, int index)
        {
            if (IsPowered(session)) return;
            Model.Toggle(index);
            session.State.Touch();
            session.Feedback.Click();
            RefreshVisuals(false);
        }

        public InteractionPrompt LeverPrompt(GameSession session)
        {
            const string name = "Generator start lever";
            if (IsPowered(session)) return InteractionPrompt.Blocked(name, "The generator is running.");
            if (cableFact != null && !session.State.Progression.Has(cableFact))
                return InteractionPrompt.Blocked(name, "The generator has no output lead. The station's power cable is missing.");
            return InteractionPrompt.Ready($"Pull: {name}", $"Current load {Model.LoadKw} kW of {capacityKw} kW.");
        }

        public void PullLever(GameSession session)
        {
            if (IsPowered(session)) return;
            if (cableFact != null && !session.State.Progression.Has(cableFact)) return;
            var result = Model.Evaluate();
            switch (result.Outcome)
            {
                case PowerStartOutcome.Overload:
                    session.Feedback.Blocked($"The generator coughs and the relay trips: {result.LoadKw} kW is more than its {result.CapacityKw} kW. Switch something off.");
                    break;
                case PowerStartOutcome.MissingFeed:
                    session.Feedback.Blocked("The generator runs, but the transmitter's AMP FEED lamp stays dark. You shut it down. Something it needs is still switched off.");
                    break;
                case PowerStartOutcome.Success:
                    session.State.Progression.Set(powerFact);
                    session.Feedback.Success($"The generator settles at {result.LoadKw} kW. Station lights flicker on. The radio has power.");
                    break;
            }
            RefreshVisuals(result.Outcome == PowerStartOutcome.Success);
        }

        void RefreshVisuals(bool running)
        {
            for (var i = 0; i < switches.Length; i++)
                if (switches[i] != null) switches[i].ShowState(Model.IsOn(i));
            if (loadDisplay == null) return;
            var load = Model.LoadKw;
            var text = new StringBuilder();
            text.Append("LOAD ").Append(load).Append(" / ").Append(capacityKw).Append(" kW");
            text.Append(load > capacityKw ? "   OVER LIMIT" : "   OK");
            if (running) text.Append("\nGENERATOR RUNNING");
            loadDisplay.text = text.ToString();
        }
    }
}
