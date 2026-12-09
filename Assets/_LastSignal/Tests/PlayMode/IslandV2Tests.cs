using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace LastSignal.Tests
{
    /// <summary>
    /// Island_v2 (coastal systems scene) driven through real simulated keyboard input: walk/run speeds, continuous
    /// motion, swimming, the shore limit, swimming back to land, and the map modal. Replaces the one-off
    /// AgentScripts checks (TestRemyMovement, TestRemyContinuousMotion, VerifyCoastalPreview).
    /// </summary>
    public class IslandV2Tests
    {
        const string ScenePath = "Assets/_LastSignal/Scenes/Island_v2.unity";
        GameSession session;
        PlayerController player;
        Keyboard keyboard;
        InputSettings.EditorInputBehaviorInPlayMode previousEditorBehavior;
        InputSettings.BackgroundBehavior previousBackground;
        bool previousRunInBackground;

        [UnitySetUp]
        public IEnumerator Load()
        {
#if UNITY_EDITOR
            if (!System.IO.File.Exists(ScenePath)) Assert.Ignore("Island_v2 has not been built yet (Last Signal > Setup > Build Island v2).");
            // Simulated keys must reach the game even when the Game view is not focused (the runner window may be).
            previousEditorBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
            previousBackground = InputSystem.settings.backgroundBehavior;
            previousRunInBackground = Application.runInBackground;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            Application.runInBackground = true;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
            Assert.Ignore("Editor-only test.");
#endif
            yield return null;
            session = Object.FindAnyObjectByType<GameSession>();
            Assert.IsNotNull(session, "Island_v2 has no GameSession.");
            Assert.IsTrue(session.IsValid, "GameSession failed validation; see console.");
            Assert.AreEqual(GameMode.Title, session.Mode);
            session.BeginPlay();
            player = session.Player;
            keyboard = InputSystem.AddDevice<Keyboard>();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (keyboard != null)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                InputSystem.RemoveDevice(keyboard);
                keyboard = null;
            }
            InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorBehavior;
            InputSystem.settings.backgroundBehavior = previousBackground;
            Application.runInBackground = previousRunInBackground;
            Time.timeScale = 1f;
            yield return null;
        }

        void Hold(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
        void Release() => InputSystem.QueueStateEvent(keyboard, new KeyboardState());

        IEnumerator Tap(Key key)
        {
            Hold(key); yield return null; yield return null;
            Release(); yield return null;
        }

        static float Sea => WaterBody.TryGetSurface(new Vector3(1250, 0, 1250), out var s) ? s : float.NaN;
        static Vector3 OnGround(Vector2 xz) => new Vector3(xz.x, WaterBody.GroundHeight(xz) + 0.05f, xz.y);

        /// <summary>Searches outward from the spawn for a water point whose nearest land is between min and max metres away.</summary>
        static bool FindWater(Vector3 near, float minShore, float maxShore, out Vector2 point, out Vector2 land)
        {
            var sea = Sea;
            for (var r = 20f; r < 900f; r += 10f)
            for (var i = 0; i < 48; i++)
            {
                var a = i * Mathf.PI * 2f / 48f;
                point = new Vector2(near.x, near.z) + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                if (WaterBody.GroundHeight(point) > sea - 4f) continue; // need deep water
                if (!ShoreSearch.FindNearestLand(point, WaterBody.GroundHeight, sea, maxShore, 5f, out land, out var d)) continue;
                if (d >= minShore) return true;
            }
            point = land = Vector2.zero;
            return false;
        }

        // ------------------------------------------------------------ tests

        [UnityTest]
        public IEnumerator Boots_WithRemyMapAndWater()
        {
            Assert.IsNotNull(player.GetComponentInChildren<RemyLocomotion>(), "Remy must be the player character.");
            Assert.IsNotNull(Object.FindAnyObjectByType<WaterBody>());
            Assert.IsFalse(float.IsNaN(Sea), "The ocean must cover the island.");
            Assert.IsNotNull(Camera.main.GetComponent<UnderwaterView>());
            Assert.IsTrue(session.UI.HasMap);
            yield return null;
            Assert.IsTrue(session.UI.Map.MinimapVisible, "The minimap shows during play.");
            Assert.AreEqual(WaterState.Dry, player.Water, "The beach start is dry land.");
        }

        [UnityTest]
        public IEnumerator WalkAndRun_ReachChosenSpeeds_AndAdvanceContinuously()
        {
            var animator = player.GetComponentInChildren<Animator>();
            Hold(Key.W);
            yield return new WaitForSeconds(1.2f);
            var walk = player.HorizontalSpeed;
            var previous = player.transform.position;
            var minStep = float.MaxValue;
            for (var i = 0; i < 20; i++)
            {
                yield return new WaitForSeconds(0.05f);
                var step = Vector3.ProjectOnPlane(player.transform.position - previous, Vector3.up).magnitude;
                minStep = Mathf.Min(minStep, step);
                previous = player.transform.position;
            }
            Hold(Key.W, Key.LeftShift);
            yield return new WaitForSeconds(1.2f);
            var run = player.HorizontalSpeed;
            var blend = animator.GetFloat("Speed");
            Release();
            yield return new WaitForSeconds(0.6f);
            Assert.That(walk, Is.EqualTo(player.WalkSpeed).Within(0.25f), "Walk speed");
            Assert.AreEqual(2.2f, player.WalkSpeed, 0.01f);
            Assert.That(run, Is.EqualTo(player.SprintSpeed).Within(0.4f), "Run speed");
            Assert.AreEqual(6f, player.SprintSpeed, 0.01f);
            Assert.Greater(minStep, 0.04f, "Held W must advance every sample (no stalls or backward resets).");
            Assert.Greater(blend, 0.85f, "The animator must be in the run part of the blend while sprinting.");
            Assert.Less(player.HorizontalSpeed, 0.5f, "Releasing keys stops the survivor.");
        }

        [UnityTest]
        public IEnumerator DeepWater_FloatsAtSurface_SwimAnimation_StaminaDrains_CameraStaysAbove()
        {
            Assert.IsTrue(FindWater(player.transform.position, 8f, 40f, out var point, out _), "No deep water near the beach start.");
            var sea = Sea;
            player.Teleport(new Vector3(point.x, sea - 1.6f, point.y), Quaternion.identity);
            yield return new WaitForSeconds(1.5f);
            Assert.AreEqual(WaterState.Swimming, player.Water);
            var cc = player.GetComponent<CharacterController>();
            var feet = player.transform.position.y + cc.center.y - cc.height / 2f;
            Assert.That(sea - feet, Is.EqualTo(player.Swim.floatDepth).Within(0.25f), "Feet float at the configured depth.");
            Assert.IsTrue(player.GetComponentInChildren<RemyLocomotion>().AnimatorSwimming, "The Swim animation must be active.");
            var stamina = session.State.Survival.Stamina;
            Hold(Key.W);
            yield return new WaitForSeconds(1f);
            Release();
            Assert.Less(session.State.Survival.Stamina, stamina, "Swimming drains stamina.");
            Assert.Greater(Camera.main.transform.position.y, sea, "The camera must stay above the waterline while swimming.");
            Assert.IsFalse(Camera.main.GetComponent<UnderwaterView>().IsUnderwater);
        }

        [UnityTest]
        public IEnumerator FarOffshore_WarnsAndPushesBackTowardLand()
        {
            var limit = player.Swim.limitDistance;
            Assert.IsTrue(FindWater(player.transform.position, limit + 12f, limit + 35f, out var point, out _), "No water point beyond the swim limit.");
            var warned = false;
            player.SwimWarning += () => warned = true;
            player.Teleport(new Vector3(point.x, Sea - 1.4f, point.y), Quaternion.identity);
            yield return new WaitForSeconds(0.6f);
            var start = player.OffshoreDistance;
            Assert.Greater(start, limit, "Test point should start beyond the limit.");
            yield return new WaitForSeconds(4f);
            Assert.IsTrue(warned, "Passing the warning distance raises SwimWarning.");
            Assert.Less(player.OffshoreDistance, start - 3f, "The current must carry the swimmer back toward land.");
            StringAssert.Contains("Too far from shore", session.UI.Hud.LastToast);
        }

        [UnityTest]
        public IEnumerator SwimmingTowardShore_ReturnsToWalking()
        {
            Assert.IsTrue(FindWater(player.transform.position, 6f, 18f, out var point, out var land), "No deep water close to shore.");
            var toLand = new Vector3(land.x - point.x, 0f, land.y - point.y);
            player.Teleport(new Vector3(point.x, Sea - 1.4f, point.y), Quaternion.LookRotation(toLand));
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(WaterState.Swimming, player.Water);
            Hold(Key.W, Key.LeftShift);
            var timeout = Time.time + 20f;
            while (player.IsSwimming && Time.time < timeout) yield return null;
            Release();
            Assert.IsFalse(player.IsSwimming, "Swimming at the shore must hand back to wading/walking.");
            Assert.IsFalse(session.State.Survival.SwimFatigued);
        }

        [UnityTest]
        public IEnumerator MapKey_OpensModalMap_ArrowTracksPlayer_AndClosesWithM()
        {
            yield return Tap(Key.M);
            Assert.AreEqual(GameMode.Modal, session.Mode, "The map is a modal panel: world input pauses.");
            Assert.IsTrue(session.UI.IsMapOpen);
            Assert.IsTrue(session.UI.Map.FullPanel.activeSelf);
            Assert.IsFalse(session.UI.Map.MinimapVisible, "The minimap hides behind the full map.");
            yield return null;
            var map = session.UI.Map;
            var expected = (map.PlayerUV - new Vector2(.5f, .5f)) * map.FullChartSize;
            Assert.That(Vector2.Distance(map.FullArrowPosition, expected), Is.LessThan(2f), "The arrow is drawn at the player's map position.");
            yield return Tap(Key.M);
            Assert.AreEqual(GameMode.Playing, session.Mode);
            Assert.IsFalse(map.FullPanel.activeSelf);
            yield return Tap(Key.M);
            Assert.IsTrue(session.UI.IsMapOpen);
            yield return Tap(Key.Escape);
            Assert.AreEqual(GameMode.Playing, session.Mode, "Esc also closes the map without pausing.");
        }

        [UnityTest]
        public IEnumerator FallingThroughTheWorld_ReturnsToCheckpoint()
        {
            var start = player.transform.position;
            player.Teleport(new Vector3(start.x, 0f, start.z), Quaternion.identity);
            yield return null; yield return null;
            Assert.Less(Vector3.Distance(player.transform.position, start), 3f, "Below the safety height, the survivor returns to the last checkpoint.");
        }
    }
}
