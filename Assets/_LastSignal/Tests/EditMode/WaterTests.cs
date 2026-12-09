using NUnit.Framework;
using UnityEngine;

namespace LastSignal.Tests
{
    /// <summary>Water-state rules, the shore search and swim stamina: pure logic, no physics.</summary>
    public class SwimRulesTests
    {
        readonly SwimSettings s = new SwimSettings();

        [Test]
        public void DryWhenOutOfWaterOrFeetAboveSurface()
        {
            Assert.AreEqual(WaterState.Dry, SwimRules.Next(WaterState.Swimming, false, 3f, s));
            Assert.AreEqual(WaterState.Dry, SwimRules.Next(WaterState.Wading, true, -0.1f, s));
        }

        [Test]
        public void WadesInShallowWater_SwimsOnlyPastEnterDepth()
        {
            Assert.AreEqual(WaterState.Wading, SwimRules.Next(WaterState.Dry, true, 0.5f, s));
            Assert.AreEqual(WaterState.Wading, SwimRules.Next(WaterState.Wading, true, s.enterSwimDepth - 0.01f, s));
            Assert.AreEqual(WaterState.Swimming, SwimRules.Next(WaterState.Wading, true, s.enterSwimDepth, s));
        }

        [Test]
        public void Hysteresis_SwimmerKeepsSwimmingBetweenExitAndEnterDepth()
        {
            var between = (s.enterSwimDepth + s.exitSwimDepth) / 2f;
            Assert.AreEqual(WaterState.Swimming, SwimRules.Next(WaterState.Swimming, true, between, s), "No flicker at the threshold.");
            Assert.AreEqual(WaterState.Wading, SwimRules.Next(WaterState.Wading, true, between, s));
            Assert.AreEqual(WaterState.Wading, SwimRules.Next(WaterState.Swimming, true, s.exitSwimDepth - 0.01f, s));
        }

        [Test]
        public void FloatDepthKeepsASwimmerSwimming()
        {
            Assert.Greater(s.floatDepth, s.enterSwimDepth, "Floating must not drop the swimmer back to wading.");
            Assert.Less(s.exitSwimDepth, s.enterSwimDepth);
            Assert.Less(s.warnDistance, s.limitDistance);
        }

        [Test]
        public void WadingSlowsWithDepth()
        {
            Assert.AreEqual(1f, SwimRules.WadeFactor(0.1f, s));
            var knee = SwimRules.WadeFactor(0.7f, s);
            var chest = SwimRules.WadeFactor(1.3f, s);
            Assert.Less(knee, 1f);
            Assert.Less(chest, knee);
            Assert.GreaterOrEqual(chest, s.wadeMinSpeedFactor);
        }
    }

    public class ShoreSearchTests
    {
        // Land where x >= 100, sea elsewhere; sea level 0.
        static float Coast(Vector2 p) => p.x >= 100f ? 2f : -5f;

        [Test]
        public void OnLand_DistanceIsZero()
        {
            Assert.IsTrue(ShoreSearch.FindNearestLand(new Vector2(120, 0), Coast, 0f, 50f, 5f, out var land, out var d));
            Assert.AreEqual(0f, d);
            Assert.AreEqual(new Vector2(120, 0), land);
        }

        [Test]
        public void FindsNearestShoreWithinStep()
        {
            Assert.IsTrue(ShoreSearch.FindNearestLand(new Vector2(62, 0), Coast, 0f, 80f, 5f, out var land, out var d));
            Assert.That(d, Is.InRange(38f, 43f), "Shore is 38 m east; rings are 5 m apart.");
            Assert.GreaterOrEqual(land.x, 100f);
        }

        [Test]
        public void ReportsNoLandBeyondRadius()
        {
            Assert.IsFalse(ShoreSearch.FindNearestLand(new Vector2(-200, 0), Coast, 0f, 60f, 5f, out _, out _));
        }
    }

    public class SwimStaminaTests
    {
        static SurvivalState Make() => new SurvivalState(new SurvivalSettings());

        [Test]
        public void SwimmingDrainsStamina_FastSwimDrainsMore()
        {
            var slow = Make();
            var fast = Make();
            slow.TickSwim(1f, false, true, 0f);
            Assert.IsTrue(fast.TickSwim(1f, true, true, 0f), "Sprint held while moving swims fast.");
            Assert.Less(slow.Stamina, slow.MaxStamina);
            Assert.Less(fast.Stamina, slow.Stamina);
        }

        [Test]
        public void TreadingWaterNeverRefillsStamina()
        {
            var s = Make();
            s.TickSwim(5f, false, false, 0f);
            var after = s.Stamina;
            s.TickSwim(5f, false, false, 5f);
            Assert.Less(s.Stamina, after);
        }

        [Test]
        public void EmptyStaminaInWater_CostsHealth_UntilTheSwimEnds()
        {
            var s = Make();
            for (var t = 0; t < 40; t++) s.TickSwim(1f, false, true, t);
            Assert.IsTrue(s.SwimFatigued);
            Assert.IsTrue(s.Exhausted);
            Assert.Less(s.Health, s.MaxHealth, "Out of stamina in deep water must hurt.");
            Assert.IsFalse(s.TickSwim(1f, true, true, 41f), "No fast swimming when exhausted.");
            s.EndSwim();
            Assert.IsFalse(s.SwimFatigued);
            var health = s.Health;
            s.TickStamina(2f, false, true);
            Assert.AreEqual(health, s.Health, "On land, no further health loss.");
            Assert.Greater(s.Stamina, 0f, "Stamina refills on land.");
        }

        [Test]
        public void CollapseRecoveryClearsSwimFatigue()
        {
            var s = Make();
            for (var t = 0; t < 200 && !s.IsCollapsed; t++) s.TickSwim(1f, false, true, t);
            Assert.IsTrue(s.IsCollapsed);
            s.RestoreAfterCollapse();
            Assert.IsFalse(s.SwimFatigued);
            Assert.AreEqual(s.MaxStamina, s.Stamina);
        }
    }

    public class IslandV2SceneTests
    {
        [Test]
        public void IslandV2_SystemsOnlyScene_HasNoValidationProblems()
        {
            var path = EditorTools.CoastalIslandBuilder.ScenePath;
            if (!System.IO.File.Exists(path)) Assert.Ignore("Island_v2 has not been built yet (Last Signal > Setup > Build Island v2).");
            var previous = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene().path;
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path);
            var problems = EditorTools.SceneValidator.ValidateOpenScene(requireMission: false);
            var ocean = Object.FindAnyObjectByType<WaterBody>();
            var oceanHasCollider = ocean != null && ocean.GetComponent<Collider>() != null;
            if (!string.IsNullOrEmpty(previous) && previous != path) UnityEditor.SceneManagement.EditorSceneManager.OpenScene(previous);
            CollectionAssert.IsEmpty(problems, string.Join("\n", problems));
            Assert.IsNotNull(ocean, "Island_v2 needs a WaterBody on the ocean.");
            Assert.IsFalse(oceanHasCollider, "The ocean must not be solid; swimming depends on sinking into it.");
        }
    }
}
