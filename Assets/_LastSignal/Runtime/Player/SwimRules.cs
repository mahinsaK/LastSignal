using System;
using UnityEngine;

namespace LastSignal
{
    public enum WaterState
    {
        /// <summary>Feet are above the water surface, or there is no water here.</summary>
        Dry,
        /// <summary>Standing in water: movement is slowed by depth. Jumping still works.</summary>
        Wading,
        /// <summary>Floating at the surface: no gravity, no jumping, stamina drains.</summary>
        Swimming,
    }

    /// <summary>Movement tuning for water. Depths are measured from the water surface down to the player's feet.</summary>
    [Serializable]
    public sealed class SwimSettings
    {
        [Tooltip("Start swimming when the water at the feet is at least this deep (m).")]
        public float enterSwimDepth = 1.35f;
        [Tooltip("Stop swimming and stand when the water at the feet becomes shallower than this (m). Lower than enter, so the state does not flicker.")]
        public float exitSwimDepth = 1.15f;
        [Tooltip("While swimming, the feet float this far under the surface (m). Must be deeper than enterSwimDepth.")]
        public float floatDepth = 1.4f;
        [Tooltip("Wading starts slowing the player at this depth (m).")]
        public float wadeSlowStartDepth = 0.35f;
        [Range(0.2f, 1f)] public float wadeMinSpeedFactor = 0.55f;
        public float swimSpeed = 1.6f;
        public float fastSwimSpeed = 2.7f;
        [Tooltip("Distance from the nearest land (m) at which the player is warned to turn back.")]
        public float warnDistance = 55f;
        [Tooltip("Distance from the nearest land (m) beyond which the player is pushed back toward it.")]
        public float limitDistance = 75f;
        [Tooltip("Speed (m/s) of the push back toward land beyond the limit.")]
        public float pushBackSpeed = 2.4f;
        [Tooltip("Seconds between shore searches. The search samples terrain heights in a ring around the player.")]
        public float shoreSearchInterval = 0.25f;
    }

    /// <summary>Pure water-state rules so they can be unit tested without physics.</summary>
    public static class SwimRules
    {
        /// <param name="depthAtFeet">Water surface height minus feet height. Negative or zero when the feet are dry.</param>
        public static WaterState Next(WaterState current, bool inWater, float depthAtFeet, SwimSettings s)
        {
            if (!inWater || depthAtFeet <= 0f) return WaterState.Dry;
            if (current == WaterState.Swimming) return depthAtFeet < s.exitSwimDepth ? WaterState.Wading : WaterState.Swimming;
            return depthAtFeet >= s.enterSwimDepth ? WaterState.Swimming : WaterState.Wading;
        }

        /// <summary>Speed multiplier for walking through water of the given depth.</summary>
        public static float WadeFactor(float depthAtFeet, SwimSettings s)
        {
            if (depthAtFeet <= s.wadeSlowStartDepth) return 1f;
            var t = Mathf.InverseLerp(s.wadeSlowStartDepth, s.enterSwimDepth, depthAtFeet);
            return Mathf.Lerp(1f, s.wadeMinSpeedFactor, t);
        }
    }

    /// <summary>
    /// Finds the nearest dry land around a point by sampling ground heights in rings. Pure: the caller supplies the
    /// ground-height function (the terrain in play, a synthetic function in tests).
    /// </summary>
    public static class ShoreSearch
    {
        public const int Directions = 24;

        /// <returns>True if land (ground at or above <paramref name="seaLevel"/>) was found within <paramref name="maxRadius"/>.</returns>
        public static bool FindNearestLand(Vector2 origin, Func<Vector2, float> groundHeight, float seaLevel, float maxRadius, float step,
            out Vector2 land, out float distance)
        {
            land = origin;
            distance = 0f;
            if (groundHeight(origin) >= seaLevel) return true;
            for (var r = step; r <= maxRadius + 0.001f; r += step)
            {
                var found = false;
                var best = float.MaxValue;
                for (var i = 0; i < Directions; i++)
                {
                    var angle = i * (Mathf.PI * 2f / Directions);
                    var p = origin + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * r;
                    var h = groundHeight(p);
                    if (h < seaLevel) continue;
                    // Several directions can hit land on the same ring; prefer the highest ground (the real shore, not a sandbar).
                    var score = -h;
                    if (score < best) { best = score; land = p; found = true; }
                }
                if (found)
                {
                    distance = r;
                    return true;
                }
            }
            return false;
        }
    }
}
