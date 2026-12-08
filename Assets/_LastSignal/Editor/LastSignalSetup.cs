using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LastSignal.EditorTools
{
    /// <summary>
    /// Explicitly invoked, rerunnable setup. It never runs on import or launch.
    /// - Import settings and definition assets are only created when missing (team edits win).
    /// - The Island scene is only built when it does not exist. A rebuild must be requested explicitly and first
    ///   copies the current scene to Scenes/Backups.
    /// </summary>
    public static class LastSignalSetup
    {
        public const string ScenePath = BuildKit.Root + "/Scenes/Island.unity";
        const string InputPath = "Assets/InputSystem_Actions.inputactions";

        [MenuItem("Last Signal/Setup/Build Foundation (safe, keeps existing scene)")]
        public static void BuildFoundationMenu() => Debug.Log(BuildFoundation(false));

        [MenuItem("Last Signal/Setup/Rebuild Island Scene (backs up current first)")]
        public static void RebuildSceneMenu()
        {
            if (EditorUtility.DisplayDialog("Rebuild Island scene?",
                    "The current Island scene is copied to Scenes/Backups, then regenerated from the builder. Hand edits in the current scene stay only in the backup.",
                    "Back up and rebuild", "Cancel"))
                Debug.Log(BuildFoundation(true));
        }

        [MenuItem("Last Signal/Validate Island Scene")]
        public static void ValidateMenu()
        {
            var problems = SceneValidator.ValidateOpenScene();
            if (problems.Count == 0) Debug.Log("[LastSignal] Validation passed: no problems found.");
            foreach (var p in problems) Debug.LogError("[LastSignal] " + p);
        }

        /// <summary>Entry point for `unity command script run`. Returns a human-readable report.</summary>
        public static string BuildFoundation(bool rebuildScene)
        {
            var report = new System.Text.StringBuilder();
            report.AppendLine(ConfigureOfficialImports());
            var content = ContentDefinitions.CreateOrLoad();
            report.AppendLine("Definitions ready: " + content.Config.Objectives.Count + " objectives, " + content.Config.Items.Count + " items, " + content.Config.Clues.Count + " clues.");

            var input = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath);
            if (input == null) throw new InvalidOperationException($"Missing {InputPath}. It is the project's action asset with Player/UI maps.");

            var exists = File.Exists(ScenePath);
            if (exists && !rebuildScene)
            {
                report.AppendLine($"Kept existing scene {ScenePath} (use the Rebuild menu to regenerate).");
            }
            else
            {
                if (exists)
                {
                    BuildKit.EnsureFolder(BuildKit.Root + "/Scenes/Backups");
                    var backup = $"{BuildKit.Root}/Scenes/Backups/Island_{DateTime.Now:yyyyMMdd_HHmmss}.unity";
                    AssetDatabase.CopyAsset(ScenePath, backup);
                    report.AppendLine("Backed up current scene to " + backup);
                }
                BuildKit.EnsureFolder(BuildKit.Root + "/Scenes");
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                new LevelBuilder(content).Build(new InputActionsRef(input));
                EditorSceneManager.SaveScene(scene, ScenePath);
                report.AppendLine("Built scene " + ScenePath);
            }

            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            PlayerSettings.productName = "Last Signal";
            AssetDatabase.SaveAssets();
            report.AppendLine("Build settings: Island is the only scene in the build.");
            return report.ToString();
        }

        /// <summary>Import settings for the selected official assets. Applied only where they differ.</summary>
        public static string ConfigureOfficialImports()
        {
            var changed = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { BuildKit.Root + "/Art/Official" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var ti = (TextureImporter)AssetImporter.GetAtPath(path);
                var isNormal = path.Contains("_Normal");
                var maxSize = path.Contains("/Crate/") ? 1024 : 2048;
                var linear = path.Contains("_AO") || path.Contains("_Roughness") || path.Contains("_Metalness");
                if ((isNormal && ti.textureType != TextureImporterType.NormalMap) || ti.maxTextureSize != maxSize || (linear && ti.sRGBTexture))
                {
                    if (isNormal) ti.textureType = TextureImporterType.NormalMap;
                    if (linear) ti.sRGBTexture = false;
                    ti.maxTextureSize = maxSize;
                    ti.SaveAndReimport();
                    changed++;
                }
            }
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { BuildKit.Root + "/Art/Official" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var mi = (ModelImporter)AssetImporter.GetAtPath(path);
                var heavy = path.Contains("PowerCable");
                var compression = heavy ? ModelImporterMeshCompression.Medium : ModelImporterMeshCompression.Off;
                if (mi.isReadable || mi.importCameras || mi.importLights || mi.importAnimation || mi.meshCompression != compression)
                {
                    mi.isReadable = false;
                    mi.importCameras = false;
                    mi.importLights = false;
                    mi.importAnimation = false;
                    mi.meshCompression = compression;
                    mi.SaveAndReimport();
                    changed++;
                }
            }
            return $"Official asset import settings checked ({changed} updated).";
        }
    }
}
