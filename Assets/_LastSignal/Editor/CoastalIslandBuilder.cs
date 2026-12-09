using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LastSignal.EditorTools
{
    /// <summary>
    /// Builds Island_v2.unity: the Coast A preview (terrain, WaterWorks ocean, Yughues foliage, Remy, map) with every
    /// game system wired in (session, input, interaction, survival, HUD and menus, checkpoint, map modal, swimming).
    /// Mission objects (camp, bridge, station) are deliberately not placed yet; the scene is "systems only".
    /// Rerunnable: an existing Island_v2 is copied to Scenes/Backups first.
    /// </summary>
    public static class CoastalIslandBuilder
    {
        public const string PreviewPath = BuildKit.Root + "/Scenes/Previews/Scene5_CoastalPreview.unity";
        public const string ScenePath = BuildKit.Root + "/Scenes/Island_v2.unity";
        const string ConfigPath = BuildKit.Root + "/Data/GameConfig.asset";
        const string InputPath = "Assets/InputSystem_Actions.inputactions";
        /// <summary>Nothing on this island is below this height except the seabed; a player below it fell through.</summary>
        const float RespawnBelowY = 10f;

        [MenuItem("Last Signal/Setup/Build Island v2 (coastal systems scene, backs up first)")]
        public static void Menu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Debug.Log("[LastSignal] " + Build());
        }

        [MenuItem("Last Signal/Setup/Apply Water + Speeds to Coastal Preview")]
        public static void PreviewMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Debug.Log("[LastSignal] " + PrepareCoastalPreview());
        }

        /// <summary>For batch mode: Unity -batchmode -quit -projectPath . -executeMethod LastSignal.EditorTools.CoastalIslandBuilder.BuildFromCommandLine</summary>
        public static void BuildFromCommandLine()
        {
            try
            {
                Debug.Log("[LastSignal] " + Build());
            }
            catch (Exception e)
            {
                Debug.LogError("[LastSignal] Island_v2 build failed: " + e);
                EditorApplication.Exit(1);
            }
        }

        static void RequireCleanEditor()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play mode first.");
            if (EditorSceneManager.GetActiveScene().isDirty)
                throw new InvalidOperationException($"The open scene '{EditorSceneManager.GetActiveScene().name}' has unsaved changes. Save or discard them first.");
        }

        /// <summary>
        /// Brings the coastal preview up to date: Remy speeds, a WaterBody on the ocean, and the underwater view on the camera.
        /// Idempotent. Saves the preview scene.
        /// </summary>
        public static string PrepareCoastalPreview()
        {
            RequireCleanEditor();
            var animator = RemyAnimatorSetup.Configure();
            var scene = EditorSceneManager.OpenScene(PreviewPath, OpenSceneMode.Single);
            var players = RemyAnimatorSetup.ApplySpeedsToOpenScene();
            var ocean = FindOcean();
            if (ocean.GetComponent<WaterBody>() == null) ocean.AddComponent<WaterBody>();
            var camera = Camera.main;
            if (camera != null && camera.GetComponent<UnderwaterView>() == null) camera.gameObject.AddComponent<UnderwaterView>();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return $"{animator} Coastal preview: speeds on {players} player(s), WaterBody on '{ocean.name}' (surface {ocean.transform.position.y:0.0} m), underwater view on camera.";
        }

        public static string Build()
        {
            RequireCleanEditor();
            var report = new System.Text.StringBuilder();
            report.AppendLine(PrepareCoastalPreview());

            if (File.Exists(ScenePath))
            {
                BuildKit.EnsureFolder(BuildKit.Root + "/Scenes/Backups");
                var backup = $"{BuildKit.Root}/Scenes/Backups/Island_v2_{DateTime.Now:yyyyMMdd_HHmmss}.unity";
                if (!AssetDatabase.CopyAsset(ScenePath, backup)) throw new IOException("Could not back up " + ScenePath);
                AssetDatabase.DeleteAsset(ScenePath);
                report.AppendLine("Backed up the previous Island_v2 to " + backup);
            }
            if (!AssetDatabase.CopyAsset(PreviewPath, ScenePath)) throw new IOException("Could not copy the coastal preview to " + ScenePath);
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var config = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
            var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath);
            if (config == null) throw new InvalidOperationException("Missing " + ConfigPath + ". Run Last Signal > Setup > Build Foundation first.");
            if (actions == null) throw new InvalidOperationException("Missing " + InputPath);

            // The preview driver is replaced by the real session.
            var preview = UnityEngine.Object.FindAnyObjectByType<IslandMovementPreview>();
            if (preview == null) throw new InvalidOperationException("The coastal preview has no IslandMovementPreview to take the spawn point from.");
            var previewSo = new SerializedObject(preview);
            var spawn = previewSo.FindProperty("spawn").vector3Value;
            var spawnYaw = previewSo.FindProperty("spawnYaw").floatValue;
            UnityEngine.Object.DestroyImmediate(preview.gameObject);

            var player = UnityEngine.Object.FindAnyObjectByType<PlayerController>();
            var camera = Camera.main;
            if (player == null || camera == null) throw new InvalidOperationException("The coastal preview needs Remy_Player and a MainCamera.");
            player.transform.SetPositionAndRotation(spawn, Quaternion.Euler(0f, spawnYaw, 0f));

            var systems = BuildKit.Group("_Systems").transform;
            systems.SetAsFirstSibling();
            var session = systems.gameObject.AddComponent<GameSession>();
            var router = systems.gameObject.AddComponent<InputRouter>();
            BuildKit.Wire(router, so => so.Ref("actions", actions));
            var feedback = systems.gameObject.AddComponent<FeedbackPresenter>();
            var uiSource = systems.gameObject.AddComponent<AudioSource>();
            uiSource.playOnAwake = false;
            BuildKit.Wire(feedback, so => so.Ref("uiSource", uiSource));

            var interactor = player.GetComponent<Interactor>();
            if (interactor == null) interactor = player.gameObject.AddComponent<Interactor>();
            BuildKit.Wire(interactor, so =>
            {
                so.Ref("viewOrigin", camera.transform);
                so.P("mask").intValue = ~(1 << BuildKit.IgnoreRaycastLayer);
            });

            var level = BuildKit.Group("_Level").transform;
            var checkpoints = BuildKit.Group("Checkpoints", level).transform;
            var start = BuildKit.Trigger<Checkpoint>("Checkpoint_Beach_start", checkpoints, spawn, new Vector3(10f, 4f, 10f));
            start.transform.rotation = Quaternion.Euler(0f, spawnYaw, 0f);
            BuildKit.Wire(start, so =>
            {
                so.Ref("session", session);
                so.Str("displayName", "Beach start");
                so.Bool("announce", false);
            });
            BuildKit.Group("Mission (not placed yet: camp, bridge, station)", level);

            var map = UnityEngine.Object.FindAnyObjectByType<IslandMapView>();
            if (map != null) BuildKit.Wire(map, so => so.Ref("input", router));

            var ui = UIBuilder.Build(null, out _);
            BuildKit.Wire(ui, so => so.Ref("map", map));
            BuildKit.Wire(session, so =>
            {
                so.Ref("config", config);
                so.Ref("input", router);
                so.Ref("player", player);
                so.Ref("interactor", interactor);
                so.Ref("ui", ui);
                so.Ref("feedback", feedback);
                so.Ref("startCheckpoint", start);
                so.Num("respawnBelowY", RespawnBelowY);
            });

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            var problems = SceneValidator.ValidateOpenScene(requireMission: false);
            report.AppendLine($"Built {ScenePath}: session, input, interaction, survival, HUD/menus, map modal, swimming. Mission objects are not placed yet.");
            report.AppendLine(problems.Count == 0 ? "Validation (systems only): passed." : "Validation problems:\n- " + string.Join("\n- ", problems));
            return report.ToString().TrimEnd();
        }

        static GameObject FindOcean()
        {
            var renderers = UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include);
            var ocean = renderers.FirstOrDefault(r => r.GetComponent<WaterBody>() != null)
                        ?? renderers.FirstOrDefault(r => r.sharedMaterial != null && r.sharedMaterial.shader != null && r.sharedMaterial.shader.name.Contains("Water"));
            if (ocean == null) throw new InvalidOperationException("No ocean surface found (a renderer using a water shader).");
            return ocean.gameObject;
        }
    }
}
