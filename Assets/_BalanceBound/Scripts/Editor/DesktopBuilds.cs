using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace BalanceBound.Editor
{
    public static class DesktopBuilds
    {
        [MenuItem("BalanceBound/Build/macOS")]
        public static void MacOS() { Build(BuildTarget.StandaloneOSX, "Builds/macOS/BALANCEBOUND.app"); }
        [MenuItem("BalanceBound/Build/Windows x64")]
        public static void Windows() { Build(BuildTarget.StandaloneWindows64, "Builds/Windows/BALANCEBOUND.exe"); }

        public static void Both()
        {
            MacOS();
            Windows();
        }

        private static void Build(BuildTarget target, string destination)
        {
            EnsurePresentationShaders();
            ProjectValidation.ValidateMenu();
            var group = BuildPipeline.GetBuildTargetGroup(target);
            if (!BuildPipeline.IsBuildTargetSupported(group, target))
                throw new InvalidOperationException("Install the " + target + " Build Support module for this Editor using Unity Hub.");
#if UNITY_EDITOR_OSX
            if (target == BuildTarget.StandaloneOSX)
                UnityEditor.OSXStandalone.UserBuildSettings.architecture = UnityEditor.Build.OSArchitecture.x64ARM64;
#endif
            Directory.CreateDirectory(Path.GetDirectoryName(destination));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = destination,
                target = target,
                options = BuildOptions.None
            });
            Directory.CreateDirectory("Documentation");
            File.WriteAllText("Documentation/Build-" + target + ".txt", report.summary.result + "\n" + report.summary.totalSize + " bytes\n" + report.summary.totalErrors + " errors");
            if (report.summary.result != BuildResult.Succeeded) throw new Exception("Build failed: " + target);
            Debug.Log("Built " + destination);
        }

        public static void EnsurePresentationShaders()
        {
            // Runtime-built UI has no saved scene material for the build dependency
            // collector. Keep its actual UI/font shaders explicitly in desktop builds.
            var settings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset").First();
            var serialized = new SerializedObject(settings);
            var included = serialized.FindProperty("m_AlwaysIncludedShaders");
            // Font's dynamically created built-in material cannot be serialized
            // into Always Included Shaders reliably. UI uses this saved material.
            var ui = Resources.Load<Material>("BalanceBoundUI");
            if (ui == null) throw new InvalidOperationException("Missing saved UI material.");
            for (int i = included.arraySize - 1; i >= 0; i--)
            {
                var shader = included.GetArrayElementAtIndex(i).objectReferenceValue as Shader;
                if (shader != null && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(shader, out string guid, out long fileId)
                    && guid == "0000000000000000e000000000000000" && fileId == 10101)
                {
                    included.GetArrayElementAtIndex(i).objectReferenceValue = null;
                    included.DeleteArrayElementAtIndex(i);
                }
            }
            var shaders = new[] { ui.shader, Shader.Find("Sprites/Default") };
            foreach (var shader in shaders)
            {
                if (shader == null || !shader.isSupported || shader.name.Contains("InternalErrorShader"))
                    throw new InvalidOperationException("A required presentation shader is missing or unsupported.");
                bool found = false;
                for (int i = 0; i < included.arraySize; i++) found |= included.GetArrayElementAtIndex(i).objectReferenceValue == shader;
                if (found) continue;
                included.InsertArrayElementAtIndex(included.arraySize);
                included.GetArrayElementAtIndex(included.arraySize - 1).objectReferenceValue = shader;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }
    }
}
