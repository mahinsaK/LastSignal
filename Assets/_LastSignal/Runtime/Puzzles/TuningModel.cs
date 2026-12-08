using System;
using System.Collections.Generic;

namespace LastSignal
{
    [Serializable]
    public struct SignalSource
    {
        public float frequencyMHz;
        [UnityEngine.Tooltip("How the signal reads when tuned in, e.g. 'Repeating tone - automated beacon'.")]
        public string description;
        [UnityEngine.Tooltip("Only a source marked as the rescue channel accepts a transmission.")]
        public bool isRescueChannel;
    }

    public enum TransmitOutcome
    {
        Accepted,
        /// <summary>Tuned to a source, but nobody there can answer (for example an automated beacon).</summary>
        NoOperator,
        /// <summary>Nothing receivable on this frequency.</summary>
        Static,
    }

    public readonly struct SignalReading
    {
        public readonly float Strength;
        public readonly string Description;
        public readonly int SourceIndex;

        public SignalReading(float strength, string description, int sourceIndex)
        {
            Strength = strength;
            Description = description;
            SourceIndex = sourceIndex;
        }
    }

    /// <summary>
    /// Radio tuning puzzle. Strength falls off linearly within <see cref="BandwidthMHz"/> of a source, so the meter
    /// guides the player near a carrier, but the clues decide which carrier is the live rescue net.
    /// </summary>
    public sealed class TuningModel
    {
        readonly SignalSource[] sources;

        public float MinMHz { get; }
        public float MaxMHz { get; }
        public float StepMHz { get; }
        public float BandwidthMHz { get; }
        public float FrequencyMHz { get; private set; }
        public const float LockStrength = 0.8f;

        public TuningModel(float minMHz, float maxMHz, float stepMHz, float bandwidthMHz, float startMHz, IReadOnlyList<SignalSource> signalSources)
        {
            if (maxMHz <= minMHz || stepMHz <= 0f || bandwidthMHz <= 0f) throw new ArgumentException("Invalid tuning range.");
            MinMHz = minMHz;
            MaxMHz = maxMHz;
            StepMHz = stepMHz;
            BandwidthMHz = bandwidthMHz;
            sources = new SignalSource[signalSources?.Count ?? 0];
            for (var i = 0; i < sources.Length; i++) sources[i] = signalSources[i];
            SetFrequency(startMHz);
        }

        /// <summary>Clamps and snaps to the dial step, avoiding float drift (27.65 stays 27.65).</summary>
        public void SetFrequency(float mhz)
        {
            var clamped = Math.Max(MinMHz, Math.Min(MaxMHz, mhz));
            var steps = (float)Math.Round((clamped - MinMHz) / StepMHz);
            FrequencyMHz = (float)Math.Round(MinMHz + steps * StepMHz, 3);
        }

        public void Step(int steps) => SetFrequency(FrequencyMHz + steps * StepMHz);

        public SignalReading Read()
        {
            var best = 0f;
            var bestIndex = -1;
            for (var i = 0; i < sources.Length; i++)
            {
                var distance = Math.Abs(sources[i].frequencyMHz - FrequencyMHz);
                var strength = Math.Max(0f, 1f - distance / BandwidthMHz);
                if (strength > best)
                {
                    best = strength;
                    bestIndex = i;
                }
            }
            if (bestIndex < 0 || best <= 0f) return new SignalReading(0f, "Static. No carrier.", -1);
            var text = best >= LockStrength ? sources[bestIndex].description : "Faint carrier nearby. Keep tuning.";
            return new SignalReading(best, text, bestIndex);
        }

        public TransmitOutcome Transmit()
        {
            var reading = Read();
            if (reading.SourceIndex < 0 || reading.Strength < LockStrength) return TransmitOutcome.Static;
            return sources[reading.SourceIndex].isRescueChannel ? TransmitOutcome.Accepted : TransmitOutcome.NoOperator;
        }
    }
}
