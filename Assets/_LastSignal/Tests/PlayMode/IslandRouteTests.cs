using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace LastSignal.Tests
{
    /// <summary>
    /// Integration tests on the real Island scene. Interactions go through GameSession.TryInteract, the same path the
    /// Interactor uses for an [E] press, so prompts, prerequisites and consumption are exercised as in play.
    /// </summary>
    public class IslandRouteTests
    {
        GameSession session;
        bool wildlifeBefore;

        [UnitySetUp]
        public IEnumerator LoadIsland()
        {
            wildlifeBefore = LastSignalSettings.WildlifeEnabled;
            LastSignalSettings.WildlifeEnabled = true;
            yield return SceneManager.LoadSceneAsync("Island", LoadSceneMode.Single);
            yield return null;
            session = Object.FindAnyObjectByType<GameSession>();
            Assert.IsNotNull(session, "Island scene has no GameSession.");
            Assert.IsTrue(session.IsValid, "GameSession failed validation; see console.");
            Assert.AreEqual(GameMode.Title, session.Mode, "A fresh launch starts on the title screen.");
            session.BeginPlay();
            yield return null;
        }

        [TearDown]
        public void RestoreSettings()
        {
            LastSignalSettings.WildlifeEnabled = wildlifeBefore;
            Time.timeScale = 1f;
        }

        // ------------------------------------------------------------ helpers

        static T Find<T>(System.Func<T, bool> match) where T : Object =>
            Object.FindObjectsByType<T>(FindObjectsInactive.Include).First(match);

        RepairSocket Socket(string factId) => Find<RepairSocket>(s => s.ResultFact.Id == factId);
        ContainerInteractable Crate(string id) => Find<ContainerInteractable>(c => c.ContainerId == id);
        PickupInteractable Pickup(string id) => Find<PickupInteractable>(p => p.PlacementId == id);
        bool Has(string fact) => session.State.Progression.Has(fact);
        int Count(string item) => session.State.Inventory.Count(item);

        bool Use(IInteractable target)
        {
            var result = session.TryInteract(target);
            if (session.UI.IsModalOpen) session.UI.CloseModal();
            return result;
        }

        // ------------------------------------------------------------ tests

        [UnityTest]
        public IEnumerator FullRoute_WithWrongOrderAndRepeats_ReachesRescue()
        {
            var winch = Socket("bridge.restored");
            var rack = Socket("station.module_installed");
            var leadSocket = Socket("station.cable_installed");
            var supply = Crate("camp.supply_crate");
            var cache = Crate("jungle.operator_cache");
            var lead = Pickup("camp.power_lead");
            var panel = Object.FindAnyObjectByType<PowerPanel>();
            var breakers = Object.FindObjectsByType<BreakerSwitch>(FindObjectsInactive.Include).OrderBy(b => b.CircuitIndex).ToArray();
            var lever = Object.FindAnyObjectByType<StartLever>();
            var radio = Object.FindAnyObjectByType<RadioConsole>();
            var diagnostics = Object.FindAnyObjectByType<StationDiagnostics>();
            var note = Find<ClueInteractable>(c => c.Clue.Id == "clue.camp_note");

            // Objective is understandable from the start.
            yield return null;
            StringAssert.Contains("Search the abandoned camp", session.UI.Hud.ObjectivesText);

            // Wrong order: winch without crank is refused and costs nothing.
            Assert.IsFalse(Use(winch));
            Assert.IsFalse(Has("bridge.restored"));
            StringAssert.Contains("Winch crank", winch.GetPrompt(session).Detail);

            Assert.IsTrue(Use(note));
            Assert.IsTrue(Has("camp.investigated"));
            Assert.IsTrue(session.State.Journal.Contains("clue.camp_note"));

            // Crate grants once; searching again does not duplicate.
            Assert.IsTrue(Use(supply));
            Assert.AreEqual(1, Count("item.winch_crank"));
            Assert.AreEqual(2, Count("item.first_aid"));
            Use(supply);
            Assert.AreEqual(1, Count("item.winch_crank"), "Searching twice must not duplicate items.");

            // Bridge: crank consumed exactly once; collision only after the motion settles.
            Assert.IsTrue(Use(winch));
            Assert.IsTrue(Has("bridge.restored"));
            Assert.AreEqual(0, Count("item.winch_crank"));
            Assert.IsFalse(Use(winch), "A completed repair is blocked, not repeated.");
            var bridge = Object.FindObjectsByType<FactVisual>(FindObjectsInactive.Include).First(v => v.Fact.Id == "bridge.restored");
            Assert.IsFalse(bridge.MotionComplete);
            yield return new WaitUntil(() => bridge.MotionComplete);
            Assert.IsTrue(GameObject.Find("DeckCollider").GetComponent<Collider>().enabled);

            // Alternate order: find and install the module before ever diagnosing the station.
            Assert.IsTrue(Use(cache));
            Assert.AreEqual(1, Count("item.transceiver_module"));
            Assert.IsTrue(Use(rack));
            Assert.IsTrue(Has("station.module_installed"));
            Assert.AreEqual(0, Count("item.transceiver_module"));
            Assert.IsFalse(Has("station.diagnosed"));

            // Radio refuses while unpowered and never pretends to receive.
            Assert.IsFalse(radio.GetPrompt(session).Available);
            StringAssert.Contains("No power", radio.GetPrompt(session).Detail);

            session.TryInteract(diagnostics);
            Assert.IsTrue(session.UI.IsModalOpen);
            StringAssert.Contains("[ OK ]  Transceiver module", session.UI.ReaderBody, "The fault list reflects the module already installed.");
            StringAssert.Contains("[FAULT] Generator output lead", session.UI.ReaderBody);
            session.UI.CloseModal();
            Assert.IsTrue(Has("station.diagnosed"));

            // Power: lever needs the lead first.
            Assert.IsFalse(Use(lever));
            Assert.IsTrue(Use(lead));
            Assert.IsFalse(lead.gameObject.activeSelf);
            Assert.IsTrue(Use(leadSocket));
            Assert.IsTrue(Has("station.cable_installed"));

            // As found: overload. Then a missing feed. Neither attempt loses anything.
            Assert.IsTrue(Use(lever));
            Assert.IsFalse(Has("station.power_on"));
            StringAssert.Contains("relay trips", session.UI.Hud.LastToast);
            Use(breakers[0]); Use(breakers[2]); Use(breakers[1]); // A off, C off, B on
            Assert.AreEqual(2, panel.Model.LoadKw);
            Use(lever);
            Assert.IsFalse(Has("station.power_on"));
            StringAssert.Contains("AMP FEED", session.UI.Hud.LastToast);
            Use(breakers[3]); // D on
            Use(lever);
            Assert.IsTrue(Has("station.power_on"));
            Assert.IsFalse(Use(breakers[0]), "Breakers lock once the generator runs.");
            Assert.AreEqual(3, panel.Model.LoadKw);

            // Tune: the old net answers only with a beacon; the new one accepts.
            Assert.IsTrue(session.TryInteract(radio));
            Assert.AreEqual(GameMode.Modal, session.Mode);
            var tuning = session.UI.Tuning;
            tuning.Station.Tuning.SetFrequency(27.25f);
            tuning.Transmit();
            Assert.IsFalse(Has("radio.transmitted"));
            StringAssert.Contains("automated beacon", tuning.ResultText);
            tuning.Station.Tuning.SetFrequency(27.65f);
            tuning.Transmit();
            Assert.IsTrue(Has("radio.transmitted"));
            Assert.AreEqual(GameMode.Ending, session.Mode);
            StringAssert.Contains("Rescue Coordination", session.UI.Hud.LastCaption ?? "");

            var timeout = Time.realtimeSinceStartup + 60f;
            yield return new WaitUntil(() => session.Mode == GameMode.Won || Time.realtimeSinceStartup > timeout);
            Assert.AreEqual(GameMode.Won, session.Mode);
            Assert.IsTrue(GameObject.Find("WinPanel").activeInHierarchy);
        }

        [UnityTest]
        public IEnumerator Restart_ReturnsAFreshUsableWorld()
        {
            Use(Crate("camp.supply_crate"));
            session.State.Survival.Damage(30f, Time.time);
            session.Pause();
            Assert.AreEqual(0f, Time.timeScale);
            var old = session;
            session.Restart();
            yield return new WaitUntil(() => Object.FindAnyObjectByType<GameSession>() != null && Object.FindAnyObjectByType<GameSession>() != old);
            yield return null;
            session = Object.FindAnyObjectByType<GameSession>();
            Assert.AreEqual(GameMode.Playing, session.Mode, "Restart skips the title and starts play.");
            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(CursorLockMode.Locked, Cursor.lockState);
            Assert.AreEqual(0, session.State.Inventory.ItemIdsInPickupOrder.Count);
            Assert.AreEqual(0, session.State.Progression.FactsInOrder.Count);
            Assert.AreEqual(session.State.Survival.MaxHealth, session.State.Survival.Health);
            Assert.IsTrue(Crate("camp.supply_crate").GetPrompt(session).Available);
        }

        [UnityTest]
        public IEnumerator Collapse_KeepsBelongings_AndRespawnsAtCheckpoint()
        {
            Use(Crate("camp.supply_crate"));
            var checkpoint = session.CurrentCheckpoint;
            session.Player.Teleport(new Vector3(0f, 0.05f, -40f), Quaternion.identity);
            session.State.Survival.Damage(999f, Time.time);
            yield return null;
            Assert.AreEqual(GameMode.Collapsed, session.Mode);
            Assert.AreEqual(0f, Time.timeScale);
            yield return new WaitForSecondsRealtime(3f);
            Assert.AreEqual(GameMode.Playing, session.Mode);
            Assert.AreEqual(60f, session.State.Survival.Health, 0.01f);
            Assert.AreEqual(1, Count("item.winch_crank"), "Failure never removes essential items.");
            Assert.Less(Vector3.Distance(session.Player.transform.position, checkpoint.SpawnPosition), 0.5f);
        }

        [UnityTest]
        public IEnumerator FirstAid_HealsOnce_PerKit()
        {
            Use(Crate("camp.supply_crate"));
            Assert.IsFalse(session.TryUseMedkit(), "Not usable at full health; kit is kept.");
            Assert.AreEqual(2, Count("item.first_aid"));
            session.State.Survival.Damage(50f, Time.time);
            Assert.IsTrue(session.TryUseMedkit());
            Assert.AreEqual(90f, session.State.Survival.Health, 0.01f);
            Assert.AreEqual(1, Count("item.first_aid"));
            yield return null;
        }

        [UnityTest]
        public IEnumerator PauseAndModal_StopWorldInput_AndResumeCleanly()
        {
            Assert.AreEqual(InputRouter.Context.Gameplay, session.Input.Current);
            session.Pause();
            Assert.AreEqual(GameMode.Paused, session.Mode);
            Assert.AreEqual(InputRouter.Context.UI, session.Input.Current);
            Assert.AreEqual(Vector2.zero, session.Input.Move);
            Assert.IsFalse(session.TryInteract(Crate("camp.supply_crate")), "No world interaction while paused.");
            session.Resume();
            Assert.AreEqual(GameMode.Playing, session.Mode);
            Assert.AreEqual(1f, Time.timeScale);

            session.UI.OpenJournal();
            Assert.AreEqual(GameMode.Modal, session.Mode);
            Assert.AreEqual(InputRouter.Context.UI, session.Input.Current);
            Assert.AreEqual(CursorLockMode.None, Cursor.lockState);
            session.UI.CloseModal();
            Assert.AreEqual(GameMode.Playing, session.Mode);
            Assert.AreEqual(CursorLockMode.Locked, Cursor.lockState);
            yield return null;
        }

        [UnityTest]
        public IEnumerator SteamVents_HurtOnlyWhileInside()
        {
            session.Player.Teleport(new Vector3(0f, 0.05f, 19f), Quaternion.identity);
            yield return new WaitForSeconds(1f);
            var health = session.State.Survival.Health;
            Assert.Less(health, 100f, "Standing in the vents costs health.");
            session.Player.Teleport(new Vector3(0f, 0.05f, 30f), Quaternion.identity);
            yield return new WaitForSeconds(0.5f);
            var after = session.State.Survival.Health;
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(after, session.State.Survival.Health, 0.01f, "Damage stops after leaving the vents.");
        }

        [UnityTest]
        public IEnumerator FallingIntoRavine_RespawnsWithDamage()
        {
            session.Player.Teleport(new Vector3(0f, 0.05f, -10f), Quaternion.identity);
            yield return new WaitForSeconds(0.3f); // enter "Ravine edge" checkpoint
            Assert.AreEqual("Ravine edge", session.CurrentCheckpoint.DisplayName);
            session.Player.Teleport(new Vector3(10f, 0.5f, 0f), Quaternion.identity); // over the ravine, bridge still down
            var timeout = Time.time + 5f;
            yield return new WaitUntil(() => session.State.Survival.Health < 100f || Time.time > timeout);
            Assert.AreEqual(80f, session.State.Survival.Health, 0.01f);
            yield return null;
            Assert.Less(Vector3.Distance(session.Player.transform.position, session.CurrentCheckpoint.SpawnPosition), 0.5f);
        }

        [UnityTest]
        public IEnumerator PatrolAgent_PursuesThenAlwaysGivesUp()
        {
            var agent = Object.FindAnyObjectByType<PatrolAgent>();
            Assert.IsNotNull(agent, "Agent should be active when the option is on.");
            yield return null;
            Assert.IsTrue(agent.UsesNavMesh, "The agent should find its runtime territory NavMesh.");
            var seen = new System.Collections.Generic.List<PatrolState>();
            agent.Brain.Transitioned += (from, to, reason) => seen.Add(to);
            // Stand in front of it, inside hearing range.
            var p = agent.transform.position + agent.transform.forward * 2f;
            session.Player.Teleport(new Vector3(p.x, 0.05f, p.z), Quaternion.identity);
            var timeout = Time.time + 15f;
            yield return new WaitUntil(() => seen.Contains(PatrolState.Return) || Time.time > timeout);
            CollectionAssert.IsSubsetOf(new[] { PatrolState.Investigate, PatrolState.Pursue, PatrolState.Return }, seen);
            Assert.Less(session.State.Survival.Health, 100f, "Contact costs a little health.");
            Assert.Greater(session.State.Survival.Health, 50f, "Contact is never lethal on its own.");
        }

        [UnityTest]
        public IEnumerator WildlifeOption_RemovesTheAgent()
        {
            LastSignalSettings.WildlifeEnabled = false;
            yield return null;
            Assert.IsNull(Object.FindAnyObjectByType<PatrolAgent>(), "Disabled agent is inactive.");
            LastSignalSettings.WildlifeEnabled = true;
            yield return null;
            Assert.IsNotNull(Object.FindAnyObjectByType<PatrolAgent>());
        }
    }
}
