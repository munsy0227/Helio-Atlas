// SPDX-License-Identifier: GPL-3.0-only

using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor.Build;
using UnityEditor.Rendering;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;


namespace HelioAtlas.Editor
{
    // The assistant uses inference inside the editor. This standalone player has no ML models.
    internal sealed class AtlasShaderFilter : IPreprocessShaders, IPreprocessComputeShaders
    {
        public int callbackOrder => 0;
        public static bool Active;

        public void OnProcessShader(Shader shader, ShaderSnippetData snippet, IList<ShaderCompilerData> data)
        {
            if (Active && shader.name.StartsWith("Hidden/Sentis/", StringComparison.Ordinal))
            {
                data.Clear();
            }
        }

        public void OnProcessComputeShader(ComputeShader shader, string name, IList<ShaderCompilerData> data)
        {
            if (Active && AssetDatabase.GetAssetPath(shader).StartsWith("Packages/com.unity.ai.inference/", StringComparison.Ordinal))
            {
                data.Clear();
            }
        }
    }

    public static class BuildAtlas
    {
        private const string ScenePath = "Assets/Scenes/HelioAtlas.unity";

        [MenuItem("Helio Atlas/Open simulation")]
        public static void OpenAtlas()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                EditorSceneManager.OpenScene(ScenePath);
            }
        }

        public static void Prepare()
        {
            OpticsProfile.Ensure();
            if (!File.Exists(ScenePath))
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                new GameObject("Helio Atlas").AddComponent<AtlasApp>();
                var camera = new GameObject("Observatory", typeof(Camera), typeof(AudioListener));
                camera.tag = "MainCamera";
                camera.GetComponent<Camera>().clearFlags = CameraClearFlags.SolidColor;
                camera.GetComponent<Camera>().backgroundColor = Color.black;
                if (!EditorSceneManager.SaveScene(scene, ScenePath))
                {
                    throw new IOException("Unable to save Helio Atlas scene");
                }
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            }
            foreach (string key in ShapeOcclusion.Shapes)
            {
                var model = Resources.Load<GameObject>("Atlas/Shapes/" + key);
                var mesh = model.GetComponentInChildren<MeshFilter>().sharedMesh;
                if (!mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color))
                {
                    AssetDatabase.ImportAsset(AssetDatabase.GetAssetPath(model), ImportAssetOptions.ForceUpdate);
                }
            }
            const string belt = "Assets/HelioAtlas/Resources/Atlas/Belt.mat";
            if (!File.Exists(belt))
            {
                var rocks = new Material(Resources.Load<Shader>("Atlas/Shaders/Pebbles")) { enableInstancing = true };
                AssetDatabase.CreateAsset(rocks, belt);
            }
            foreach (Shader shader in Resources.LoadAll<Shader>("Atlas/Shaders"))
            {
                var errors = ShaderUtil.GetShaderMessages(shader).Where(m =>
                    m.severity == UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error);
                foreach (var err in errors)
                {
                    throw new InvalidOperationException($"{shader.name} line {err.line}: {err.message}");
                }
            }
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Helio Atlas/Build Linux")]
        public static void Linux() => Build(BuildTarget.StandaloneLinux64, false);

        [MenuItem("Helio Atlas/Build Windows")]
        public static void Windows() => Build(BuildTarget.StandaloneWindows64, false);

        public static void Review() => Build(BuildTarget.StandaloneLinux64, true);

        public static void ReviewWindows() => Build(BuildTarget.StandaloneWindows64, true);

        private static void Build(BuildTarget target, bool review)
        {
            Prepare();
            AtlasChecks.Verify();
            bool linux = target == BuildTarget.StandaloneLinux64;
            string folder = "Builds/" + (review ? linux ? "Review" : "ReviewWindows" : linux ? "Linux" : "Windows");
            string path = folder + (linux ? "/HelioAtlas.x86_64" : "/HelioAtlas.exe");
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = path,
                target = target,
                options = BuildOptions.CompressWithLz4,
                extraScriptingDefines = review ? new[] { "ATLAS_REVIEW" } : Array.Empty<string>()
            };
            var desktop = NamedBuildTarget.Standalone;
            var currentIcons = PlayerSettings.GetIcons(desktop, IconKind.Application);
            var icon = Resources.Load<Texture2D>("Atlas/UI/HelioAtlas");
            int iconCount = PlayerSettings.GetIconSizes(desktop, IconKind.Application).Length;
            bool useIcon = icon && iconCount > 0 && !currentIcons.Any(t => t != null);
            BuildReport report;
            AtlasShaderFilter.Active = true;
            try
            {
                if (useIcon)
                {
                    PlayerSettings.SetIcons(desktop, Enumerable.Repeat(icon, iconCount).ToArray(), IconKind.Application);
                }
                report = BuildPipeline.BuildPlayer(options);
            }
            finally
            {
                AtlasShaderFilter.Active = false;
                if (useIcon)
                {
                    PlayerSettings.SetIcons(desktop, currentIcons, IconKind.Application);
                }
            }
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException("Helio Atlas build failed");
            }
            CopyDocumentation(folder);
            Debug.Log($"Helio Atlas built {path} ({report.summary.totalSize} bytes)");
        }

        private static void CopyDocumentation(string folder)
        {
            // Keep the source notices usable offline in a standalone player folder.
            string credits = folder + "/Credits";
            Directory.CreateDirectory(credits);
            Directory.CreateDirectory(folder + "/Licenses");
            File.Copy("LICENSE", folder + "/LICENSE", true);
            foreach (string file in Directory.GetFiles("Licenses"))
            {
                File.Copy(file, folder + "/Licenses/" + Path.GetFileName(file), true);
            }
            string notices = File.ReadAllText("THIRD_PARTY_NOTICES.md");
            foreach (string source in new[]
            {
                "Tools/Maps/Night/Credits.md", "Tools/Weather/README.md",
                "Tools/Maps/Credits.md", "Tools/Catalog/README.md", "Tools/Ephemeris/README.md",
                "Tools/Maps/Relief/Credits.md", "Tools/Maps/Jupiter/README.md", "Tools/Catalog/Rings/README.md",
                "Assets/HelioAtlas/Resources/Atlas/Fonts/LICENSE.txt", "Assets/StreamingAssets/Stars/LICENSE.txt",
                "Packages/manifest.json", "Assets/HelioAtlas/Resources/Atlas/UI/Portraits.png"
            })
            {
                string label = Path.GetFileName(Path.GetDirectoryName(source));
                string target = "Credits/" + label + Path.GetExtension(source);
                File.Copy(source, folder + "/" + target, true);
                notices = notices.Replace("](" + source + ")", "](" + target + ")");
            }
            File.WriteAllText(folder + "/THIRD_PARTY_NOTICES.md", notices);
            if (File.Exists("작업내용.md"))
            {
                File.Copy("작업내용.md", folder + "/작업내용.md", true);
                if (Directory.Exists("Tools/Guide"))
                {
                    Directory.CreateDirectory(folder + "/Tools/Guide");
                    foreach (string file in Directory.GetFiles("Tools/Guide", "*.png"))
                    {
                        File.Copy(file, folder + "/" + file, true);
                    }
                }
            }
        }
    }
}
