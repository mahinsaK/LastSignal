using System.Text;
using UnityEngine;

namespace LastSignal
{
    /// <summary>
    /// Coordinates the communication station from committed facts only (module installed, lead installed, power on).
    /// It never inspects UI or object names. It owns the tuning model and decides whether a transmission is accepted.
    /// </summary>
    public sealed class RadioStation : MonoBehaviour
    {
        [Header("Facts consumed")]
        [SerializeField] FactDefinition moduleFact;
        [SerializeField] FactDefinition cableFact;
        [SerializeField] FactDefinition powerFact;
        [Header("Facts produced")]
        [SerializeField] FactDefinition diagnosedFact;
        [SerializeField] FactDefinition transmittedFact;

        [Header("Tuning")]
        [SerializeField] float minMHz = 26f;
        [SerializeField] float maxMHz = 29f;
        [SerializeField] float stepMHz = 0.05f;
        [SerializeField] float bandwidthMHz = 0.2f;
        [SerializeField] float startMHz = 26.5f;
        [SerializeField] SignalSource[] sources = new SignalSource[0];

        TuningModel tuning;

        public TuningModel Tuning => tuning ??= new TuningModel(minMHz, maxMHz, stepMHz, bandwidthMHz, startMHz, sources);
        public FactDefinition DiagnosedFact => diagnosedFact;
        public FactDefinition TransmittedFact => transmittedFact;

        /// <summary>Why the radio cannot be operated yet, or null when it can.</summary>
        public string BlockingReason(ProgressionState progression)
        {
            if (!progression.Has(moduleFact)) return "The rack's slot 2 is empty: the radio has no transceiver module.";
            if (!progression.Has(powerFact)) return "No power. The radio is dead: no lamps, no hiss.";
            return null;
        }

        /// <summary>Live fault list built from current facts; shown when the player inspects the station.</summary>
        public string StatusReport(ProgressionState progression)
        {
            var text = new StringBuilder();
            text.AppendLine("Station fault list (as you find it now):");
            text.AppendLine();
            Line(text, progression.Has(moduleFact), "Transceiver module in rack slot 2",
                "Slot 2 is empty. A tag on the rack reads 'AMP MODULE - spare kept in cache crate past the bridge'.");
            Line(text, progression.Has(cableFact), "Generator output lead",
                "The lead from the generator to the station is gone. Drag marks lead back toward the beach camp.");
            Line(text, progression.Has(powerFact), "Generator running within its limit",
                "Breakers were left in a bad state. See the generator plate and the wiring notes.");
            Line(text, progression.Has(transmittedFact), "Rescue net contacted",
                "Frequency unknown. The logbook on the desk should say where the net moved to.");
            return text.ToString();
        }

        static void Line(StringBuilder text, bool ok, string item, string hint)
        {
            text.Append(ok ? "[ OK ]  " : "[FAULT] ").AppendLine(item);
            if (!ok) text.Append("         ").AppendLine(hint);
        }

        public TransmitOutcome Transmit(GameSession session)
        {
            if (BlockingReason(session.State.Progression) != null) return TransmitOutcome.Static;
            var outcome = Tuning.Transmit();
            if (outcome == TransmitOutcome.Accepted) session.State.Progression.Set(transmittedFact);
            return outcome;
        }
    }
}
