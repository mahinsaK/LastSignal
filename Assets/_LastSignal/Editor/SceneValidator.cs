using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LastSignal.EditorTools
{
    /// <summary>Static checks for the open scene. Each message says what is wrong and where to fix it.</summary>
    public static class SceneValidator
    {
        /// <param name="requireMission">
        /// False for a systems-only scene such as Island_v2 before the mission is placed: a missing radio station is then
        /// not reported. Every reference that does exist is still checked.
        /// </param>
        public static List<string> ValidateOpenScene(bool requireMission = true)
        {
            var problems = new List<string>();
            var scene = SceneManager.GetActiveScene();
            var sessions = Object.FindObjectsByType<GameSession>(FindObjectsInactive.Include);
            if (sessions.Length != 1)
            {
                problems.Add($"Scene '{scene.name}' needs exactly one GameSession (found {sessions.Length}).");
                return problems;
            }
            var session = sessions[0];
            problems.AddRange(session.ValidateReferences());
            var config = session.Config;

            foreach (var root in scene.GetRootGameObjects())
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                var missing = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                if (missing > 0) problems.Add($"'{Path(t)}' has {missing} missing script reference(s).");
            }

            var placementIds = new HashSet<string>();
            foreach (var p in Object.FindObjectsByType<PickupInteractable>(FindObjectsInactive.Include))
            {
                if (string.IsNullOrWhiteSpace(p.PlacementId)) problems.Add($"Pickup '{Path(p.transform)}' has no placementId.");
                else if (!placementIds.Add("pickup:" + p.PlacementId)) problems.Add($"Duplicate pickup placementId '{p.PlacementId}'.");
                if (p.Item == null) problems.Add($"Pickup '{Path(p.transform)}' has no item.");
                else if (config != null && config.FindItem(p.Item.Id) == null) problems.Add($"Item '{p.Item.Id}' (at '{Path(p.transform)}') is not registered in GameConfig.items.");
            }
            foreach (var c in Object.FindObjectsByType<ContainerInteractable>(FindObjectsInactive.Include))
                if (string.IsNullOrWhiteSpace(c.ContainerId) || !placementIds.Add("container:" + c.ContainerId))
                    problems.Add($"Container '{Path(c.transform)}' has a missing or duplicate containerId.");
            foreach (var clue in Object.FindObjectsByType<ClueInteractable>(FindObjectsInactive.Include))
            {
                if (clue.Clue == null) problems.Add($"Clue object '{Path(clue.transform)}' has no ClueDefinition.");
                else if (config != null && config.FindClue(clue.Clue.Id) == null) problems.Add($"Clue '{clue.Clue.Id}' is not registered in GameConfig.clues, so the journal cannot list it.");
            }
            foreach (var socket in Object.FindObjectsByType<RepairSocket>(FindObjectsInactive.Include))
                if (socket.ResultFact == null) problems.Add($"RepairSocket '{Path(socket.transform)}' has no resultFact.");

            RequireRef<FactVisual>("session", problems);
            RequireRef<FactVisual>("fact", problems);
            RequireRef<Checkpoint>("session", problems);
            RequireRef<HazardVolume>("session", problems);
            RequireRef<FallVolume>("session", problems);
            RequireRef<BreakerSwitch>("panel", problems);
            RequireRef<StartLever>("panel", problems);
            RequireRef<RadioConsole>("station", problems);
            RequireRef<StationDiagnostics>("station", problems);

            foreach (var panel in Object.FindObjectsByType<PowerPanel>(FindObjectsInactive.Include))
            {
                var so = new SerializedObject(panel);
                if (so.FindProperty("circuits").arraySize != so.FindProperty("switches").arraySize)
                    problems.Add($"PowerPanel '{Path(panel.transform)}' has a different number of circuits and switches.");
            }
            if (requireMission && Object.FindObjectsByType<RadioStation>(FindObjectsInactive.Include).Length == 0) problems.Add("No RadioStation in the scene: the run cannot be won.");
            if (Camera.main == null) problems.Add("No camera tagged MainCamera.");
            if (Object.FindObjectsByType<WaterBody>(FindObjectsInactive.Include).Length > 0 && Object.FindObjectsByType<UnderwaterView>(FindObjectsInactive.Include).Length == 0)
                problems.Add("The scene has water but the camera has no UnderwaterView.");
            var ui = Object.FindAnyObjectByType<GameUI>(FindObjectsInactive.Include);
            var map = Object.FindAnyObjectByType<IslandMapView>(FindObjectsInactive.Include);
            if (ui != null && map != null && new SerializedObject(ui).FindProperty("map").objectReferenceValue == null)
                problems.Add("The scene has an IslandMapView but GameUI.map is not assigned, so [M] cannot open it.");
            return problems;
        }

        static void RequireRef<T>(string field, List<string> problems) where T : Component
        {
            foreach (var c in Object.FindObjectsByType<T>(FindObjectsInactive.Include))
            {
                var p = new SerializedObject(c).FindProperty(field);
                if (p != null && p.objectReferenceValue == null) problems.Add($"{typeof(T).Name} on '{Path(c.transform)}' has no '{field}' assigned.");
            }
        }

        static string Path(Transform t) => t.parent == null ? t.name : Path(t.parent) + "/" + t.name;
    }
}
