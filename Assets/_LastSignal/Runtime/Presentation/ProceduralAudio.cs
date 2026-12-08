using UnityEngine;

namespace LastSignal
{
    /// <summary>
    /// Generates simple placeholder sounds at startup so every feedback hook is audible without imported audio.
    /// Replace any of them by assigning a clip in the Inspector.
    /// </summary>
    public static class ProceduralAudio
    {
        const int Rate = 44100;

        public static AudioClip Tones(string name, float volume, params (float hz, float seconds)[] notes)
        {
            var total = 0;
            foreach (var n in notes) total += (int)(n.seconds * Rate);
            var data = new float[total];
            var offset = 0;
            foreach (var (hz, seconds) in notes)
            {
                var count = (int)(seconds * Rate);
                for (var i = 0; i < count; i++)
                {
                    var t = (float)i / Rate;
                    var envelope = Mathf.Min(1f, i / (Rate * 0.005f)) * Mathf.Clamp01((count - i) / (Rate * 0.04f));
                    data[offset + i] = Mathf.Sin(2f * Mathf.PI * hz * t) * envelope * volume;
                }
                offset += count;
            }
            return Make(name, data);
        }

        public static AudioClip Buzz(string name, float hz, float seconds, float volume)
        {
            var count = (int)(seconds * Rate);
            var data = new float[count];
            for (var i = 0; i < count; i++)
            {
                var t = (float)i / Rate;
                var square = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * hz * t));
                var envelope = Mathf.Clamp01((count - i) / (Rate * 0.05f));
                data[i] = square * envelope * volume * 0.5f;
            }
            return Make(name, data);
        }

        /// <summary>Filtered noise. Loopable when <paramref name="loop"/> is true (no fade).</summary>
        public static AudioClip Noise(string name, float seconds, float volume, float smoothing, bool loop, int seed = 7)
        {
            var random = new System.Random(seed);
            var count = (int)(seconds * Rate);
            var data = new float[count];
            var last = 0f;
            for (var i = 0; i < count; i++)
            {
                var white = (float)(random.NextDouble() * 2.0 - 1.0);
                last = Mathf.Lerp(white, last, smoothing);
                var envelope = loop ? 1f : Mathf.Clamp01((count - i) / (Rate * 0.1f));
                data[i] = last * envelope * volume;
            }
            return Make(name, data);
        }

        /// <summary>A steady carrier hum with slight wobble, loopable.</summary>
        public static AudioClip Carrier(string name, float hz, float volume)
        {
            var count = Rate; // 1 s, integer number of cycles for clean looping
            var data = new float[count];
            for (var i = 0; i < count; i++)
            {
                var t = (float)i / Rate;
                data[i] = (Mathf.Sin(2f * Mathf.PI * hz * t) * 0.7f + Mathf.Sin(2f * Mathf.PI * hz * 2f * t) * 0.3f)
                          * (0.85f + 0.15f * Mathf.Sin(2f * Mathf.PI * 3f * t)) * volume;
            }
            return Make(name, data);
        }

        static AudioClip Make(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
