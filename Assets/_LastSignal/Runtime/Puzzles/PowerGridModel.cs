using System;
using System.Collections.Generic;
using System.Text;

namespace LastSignal
{
    [Serializable]
    public struct CircuitSpec
    {
        public string letter;
        public string symbol;
        public string label;
        public int loadKw;
        public bool startsOn;
        public bool requiredForTransmit;
    }

    public enum PowerStartOutcome
    {
        Success,
        /// <summary>Total load exceeds generator capacity; the relay trips. Nothing is lost.</summary>
        Overload,
        /// <summary>Within capacity but a circuit the transmitter needs is off.</summary>
        MissingFeed,
    }

    public readonly struct PowerStartResult
    {
        public readonly PowerStartOutcome Outcome;
        public readonly int LoadKw;
        public readonly int CapacityKw;
        public readonly string MissingCircuits;

        public PowerStartResult(PowerStartOutcome outcome, int load, int capacity, string missing)
        {
            Outcome = outcome;
            LoadKw = load;
            CapacityKw = capacity;
            MissingCircuits = missing;
        }
    }

    /// <summary>
    /// Power restoration puzzle. Inputs: breaker states. Rule: the generator starts only if total load is within
    /// capacity; the transmitter only works if every required circuit is fed. Wrong attempts change nothing but
    /// the feedback, so there is no way to lose progress.
    /// </summary>
    public sealed class PowerGridModel
    {
        readonly CircuitSpec[] circuits;
        readonly bool[] on;

        public int CapacityKw { get; }
        public int CircuitCount => circuits.Length;

        public PowerGridModel(int capacityKw, IReadOnlyList<CircuitSpec> specs)
        {
            if (specs == null || specs.Count == 0) throw new ArgumentException("At least one circuit is required.", nameof(specs));
            CapacityKw = capacityKw;
            circuits = new CircuitSpec[specs.Count];
            on = new bool[specs.Count];
            for (var i = 0; i < specs.Count; i++)
            {
                circuits[i] = specs[i];
                on[i] = specs[i].startsOn;
            }
        }

        public CircuitSpec Circuit(int index) => circuits[index];
        public bool IsOn(int index) => on[index];
        public void Toggle(int index) => on[index] = !on[index];
        public void Set(int index, bool value) => on[index] = value;

        public int LoadKw
        {
            get
            {
                var load = 0;
                for (var i = 0; i < circuits.Length; i++) if (on[i]) load += circuits[i].loadKw;
                return load;
            }
        }

        public PowerStartResult Evaluate()
        {
            var load = LoadKw;
            if (load > CapacityKw) return new PowerStartResult(PowerStartOutcome.Overload, load, CapacityKw, string.Empty);
            var missing = new StringBuilder();
            for (var i = 0; i < circuits.Length; i++)
            {
                if (!circuits[i].requiredForTransmit || on[i]) continue;
                if (missing.Length > 0) missing.Append(", ");
                missing.Append(circuits[i].letter).Append(' ').Append(circuits[i].label);
            }
            return missing.Length > 0
                ? new PowerStartResult(PowerStartOutcome.MissingFeed, load, CapacityKw, missing.ToString())
                : new PowerStartResult(PowerStartOutcome.Success, load, CapacityKw, string.Empty);
        }
    }
}
