using System;
using UnityEngine;

namespace LastSignal
{
    /// <summary>Per-machine comfort settings (PlayerPrefs). These are not game progress and survive restarts.</summary>
    public static class LastSignalSettings
    {
        const string SensitivityKey = "LastSignal.LookSensitivity";
        const string VolumeKey = "LastSignal.MasterVolume";
        const string WildlifeKey = "LastSignal.WildlifeEnabled";
        const string InvertYKey = "LastSignal.InvertY";

        public const float MinSensitivity = 0.02f;
        public const float MaxSensitivity = 0.4f;
        public const float DefaultSensitivity = 0.1f;

        public static event Action Changed;

        public static float LookSensitivity
        {
            get => Mathf.Clamp(PlayerPrefs.GetFloat(SensitivityKey, DefaultSensitivity), MinSensitivity, MaxSensitivity);
            set { PlayerPrefs.SetFloat(SensitivityKey, Mathf.Clamp(value, MinSensitivity, MaxSensitivity)); Changed?.Invoke(); }
        }

        public static float MasterVolume
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, 0.8f));
            set { PlayerPrefs.SetFloat(VolumeKey, Mathf.Clamp01(value)); AudioListener.volume = MasterVolume; Changed?.Invoke(); }
        }

        /// <summary>Optional placeholder patrol agent. On by default; can be disabled from the pause menu.</summary>
        public static bool WildlifeEnabled
        {
            get => PlayerPrefs.GetInt(WildlifeKey, 1) == 1;
            set { PlayerPrefs.SetInt(WildlifeKey, value ? 1 : 0); Changed?.Invoke(); }
        }

        public static bool InvertY
        {
            get => PlayerPrefs.GetInt(InvertYKey, 0) == 1;
            set { PlayerPrefs.SetInt(InvertYKey, value ? 1 : 0); Changed?.Invoke(); }
        }
    }
}
