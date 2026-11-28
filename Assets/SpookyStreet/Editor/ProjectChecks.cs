using System;
using System.Collections.Generic;
using System.IO;
using SpookyStreet.Core.Build;
using SpookyStreet.Core.Localization;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpookyStreet.EditorTools
{
    /// <summary>
    /// Project invariants that must hold before any player build (and are asserted by EditMode tests).
    /// Returns human-readable problems instead of throwing so CI logs show all of them at once.
    /// </summary>
    public static class ProjectChecks
    {
        public const string GameplayScene = "Assets/SpookyStreet/Scenes/LanternLane.unity";
        public const string EnglishTablePath = "Assets/SpookyStreet/Content/Resources/Localization/en.json";
        public const string PinnedVersionFile = "ProjectSettings/ProjectVersion.txt";

        public static List<string> Run()
        {
            var problems = new List<string>();

            string pinned = ReadPinnedEditorVersion();
            if (pinned != Application.unityVersion)
            {
                problems.Add($"Editor {Application.unityVersion} differs from pinned {pinned} in {PinnedVersionFile}.");
            }

            RenderPipelineAsset pipeline = GraphicsSettings.defaultRenderPipeline;
            if (pipeline == null || pipeline.GetType().FullName !=
                "UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset")
            {
                problems.Add("Graphics settings must use a Universal Render Pipeline asset (found " +
                             (pipeline == null ? "none" : pipeline.GetType().FullName) + ").");
            }

            int inputHandler = ReadActiveInputHandler();
            if (inputHandler != 1)
            {
                problems.Add($"Active Input Handling must be 'Input System Package (New)' (1), found {inputHandler}.");
            }

            var scenes = EditorBuildSettings.scenes;
            if (scenes.Length == 0 || scenes[0].path != GameplayScene || !scenes[0].enabled)
            {
                problems.Add($"Build settings must list {GameplayScene} first and enabled.");
            }

            foreach (var scene in scenes)
            {
                if (scene.enabled && !File.Exists(scene.path))
                {
                    problems.Add("Build settings reference a missing scene: " + scene.path);
                }
            }

            try
            {
                var table = StringTable.Parse(File.ReadAllText(EnglishTablePath));
                foreach (string key in LocalizationKeys.All)
                {
                    if (!table.Contains(key))
                    {
                        problems.Add("Bundled English table is missing key " + key);
                    }
                }
            }
            catch (Exception e) when (e is IOException || e is FormatException)
            {
                problems.Add("Bundled English table unreadable: " + e.Message);
            }

            if (PlayerSettings.defaultInterfaceOrientation != UIOrientation.AutoRotation ||
                PlayerSettings.allowedAutorotateToPortrait || PlayerSettings.allowedAutorotateToPortraitUpsideDown ||
                !PlayerSettings.allowedAutorotateToLandscapeLeft || !PlayerSettings.allowedAutorotateToLandscapeRight)
            {
                problems.Add("Player orientation must be landscape-only auto-rotation.");
            }

            AddAndroidProblems(problems);
            return problems;
        }

        /// <summary>
        /// The family test APK (docs/android.md): IL2CPP, arm64 only (both tablets are arm64), the Core SDK floor, and
        /// the native aspect ratio with the safe area so 16:10 and 5:3 tablets fill the screen like any phone (D25).
        /// </summary>
        private static void AddAndroidProblems(List<string> problems)
        {
            if (PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android) != ScriptingImplementation.IL2CPP)
            {
                problems.Add("Android scripting backend must be IL2CPP.");
            }

            if (PlayerSettings.Android.targetArchitectures != AndroidArchitecture.ARM64)
            {
                problems.Add($"Android must target ARM64 only (found {PlayerSettings.Android.targetArchitectures}).");
            }

            if ((int)PlayerSettings.Android.minSdkVersion != AndroidBuildRules.MinSdk)
            {
                problems.Add($"Android minimum SDK must be {AndroidBuildRules.MinSdk} (found {(int)PlayerSettings.Android.minSdkVersion}).");
            }

            if (PlayerSettings.Android.targetSdkVersion != AndroidSdkVersions.AndroidApiLevelAuto)
            {
                problems.Add("Android target SDK must stay automatic (the pinned image's highest platform; CI checks it).");
            }

            if (!PlayerSettings.Android.renderOutsideSafeArea || PlayerSettings.Android.resizeableActivity)
            {
                problems.Add("Android must draw full screen with the safe area applied in the UI, in a non-resizable activity.");
            }
        }

        public static string ReadPinnedEditorVersion()
        {
            foreach (string line in File.ReadAllLines(PinnedVersionFile))
            {
                if (line.StartsWith("m_EditorVersion:", StringComparison.Ordinal))
                {
                    return line.Substring("m_EditorVersion:".Length).Trim();
                }
            }

            return "(unset)";
        }

        /// <summary>0 = legacy Input Manager, 1 = Input System package, 2 = both.</summary>
        public static int ReadActiveInputHandler()
        {
            var settings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (settings == null || settings.Length == 0)
            {
                return -1;
            }

            var property = new SerializedObject(settings[0]).FindProperty("activeInputHandler");
            return property == null ? -1 : property.intValue;
        }

        /// <summary>Batch entry point: <c>-executeMethod SpookyStreet.EditorTools.ProjectChecks.RunFromCommandLine</c>.</summary>
        public static void RunFromCommandLine()
        {
            var problems = Run();
            foreach (string problem in problems)
            {
                Debug.LogError("[ProjectChecks] " + problem);
            }

            Debug.Log($"[ProjectChecks] {problems.Count} problem(s).");
            EditorApplication.Exit(problems.Count == 0 ? 0 : 1);
        }
    }
}
