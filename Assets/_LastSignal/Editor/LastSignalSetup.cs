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
    /// Import settings and definition assets are only created when missing (team edits win). The game scene itself is
    /// built by <see cref="CoastalIslandBuilder"/>.
    /// </summary>
    public static class LastSignalSetup
    {
        const string InputPath = "Assets/InputSystem_Actions.inputactions";

        [MenuItem("Last Signal/Setup/Build Foundation (data, imports, build settings)")]
        public static void BuildFoundationMenu() => Debug.Log(BuildFoundation());

        [MenuItem("Last Signal/Validate Open Scene")]
        public static void ValidateMenu()
        {
            // Island_v2 is a systems-only scene until the mission is placed there.
            var systemsOnly = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path == CoastalIslandBuilder.ScenePath;
            var problems = SceneValidator.ValidateOpenScene(requireMission: !systemsOnly);
            if (problems.Count == 0) Debug.Log("[LastSignal] Validation passed: no problems found.");
            foreach (var p in problems) Debug.LogError("[LastSignal] " + p);
        }

        /// <summary>Entry point for `unity command script run`. Returns a human-readable report.</summary>
        public static string BuildFoundation()
        {
            var report = new System.Text.StringBuilder();
            report.AppendLine(ConfigureOfficialImports());
            var content = ContentDefinitions.CreateOrLoad();
            report.AppendLine("Definitions ready: " + content.Config.Objectives.Count + " objectives, " + content.Config.Items.Count + " items, " + content.Config.Clues.Count + " clues.");
            if (AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath) == null)
                throw new InvalidOperationException($"Missing {InputPath}. It is the project's action asset with Player/UI maps.");
            if (File.Exists(CoastalIslandBuilder.ScenePath))
            {
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(CoastalIslandBuilder.ScenePath, true) };
                report.AppendLine("Build settings: Island_v2 is the only scene in the build.");
            }
            else report.AppendLine("Island_v2 does not exist yet: run Last Signal > Setup > Build Island v2.");
            PlayerSettings.productName = "Last Signal";
            AssetDatabase.SaveAssets();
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
