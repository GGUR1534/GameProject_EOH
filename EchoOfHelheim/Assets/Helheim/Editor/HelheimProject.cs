using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Helheim.Editor
{
    [InitializeOnLoad]
    public static class HelheimProject
    {
        const string ScenePath = "Assets/Helheim/Scenes/Helheim.unity";
        static HelheimProject() { EditorApplication.delayCall += PrepareFirstImport; }
        static void PrepareFirstImport()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += PrepareFirstImport; return; }
            if (!File.Exists(ScenePath) && !Application.isBatchMode && !EditorApplication.isPlayingOrWillChangePlaymode) CreateScene();
        }
        [MenuItem("Helheim/Create or open MVP scene")]
        public static void CreateScene()
        {
            if (File.Exists(CircularWorldAuthoring.Path))
            {
                if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path == CircularWorldAuthoring.Path) return;
                if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene(CircularWorldAuthoring.Path); return;
            }
            if (!File.Exists("Assets/TextMesh Pro/Resources/TMP Settings.asset"))
            {
                AssetDatabase.importPackageCompleted += AfterTextResources;
                TMPro.TMP_PackageResourceImporter.ImportResources(true, false, false);
                return;
            }
            if (File.Exists(ScenePath))
            {
                if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path == ScenePath) return;
                if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene(ScenePath); return;
            }
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Directory.CreateDirectory("Assets/Helheim/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var game = new GameObject("Game Manager").AddComponent<HelheimGame>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Configure();
            SceneAuthoring.Convert(game);
            AssetDatabase.SaveAssets();
            Debug.Log("Helheim MVP ready. All level objects are saved in the scene.");
        }
        [MenuItem("Helheim/Convert MVP to editable scene")]
        public static void ConvertScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new System.InvalidOperationException("Stop Play mode first.");
            CreateScene();
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (scene.path != ScenePath) return;
            var game = UnityEngine.Object.FindFirstObjectByType<HelheimGame>();
            if (!game) throw new System.InvalidOperationException("No Helheim Game Manager in the scene.");
            Configure();
            SceneAuthoring.Convert(game);
        }
        static void AfterTextResources(string package)
        {
            AssetDatabase.importPackageCompleted -= AfterTextResources;
            EditorApplication.delayCall += CreateScene;
        }
        [MenuItem("Helheim/Configure project")]
        public static void Configure()
        {
            PlayerSettings.companyName = "Helheim Prototype";
            PlayerSettings.productName = "Echo of Helheim";
            PlayerSettings.defaultScreenWidth = 1600; PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.runInBackground = true;
            QualitySettings.SetQualityLevel(QualitySettings.names.Length - 1);
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp != null) { urp.supportsHDR = true; EditorUtility.SetDirty(urp); }
            // Retain only the variants used by these runtime material templates.
            Directory.CreateDirectory("Assets/Helheim/Resources");
            var litShader = Shader.Find("Universal Render Pipeline/Lit");
            foreach (string assetName in new[] { "RuntimeLit", "RuntimeGlow" })
            {
                string path = "Assets/Helheim/Resources/" + assetName + ".mat";
                if (AssetDatabase.LoadAssetAtPath<Material>(path)) continue;
                var material = new Material(litShader);
                if (assetName == "RuntimeGlow") { material.EnableKeyword("_EMISSION"); material.SetColor("_EmissionColor", Color.white); }
                AssetDatabase.CreateAsset(material, path);
            }
            var graphics = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]);
            var shaders = graphics.FindProperty("m_AlwaysIncludedShaders");
            for (int i = shaders.arraySize - 1; i >= 0; i--)
                if (shaders.GetArrayElementAtIndex(i).objectReferenceValue == litShader)
                { shaders.GetArrayElementAtIndex(i).objectReferenceValue = null; shaders.DeleteArrayElementAtIndex(i); }
            foreach (string name in new[] { "TextMeshPro/Distance Field", "TextMeshPro/Mobile/Distance Field" })
            {
                var shader = Shader.Find(name);
                if (!shader) throw new System.Exception("Required shader unavailable: " + name);
                bool exists = false;
                for (int i = 0; i < shaders.arraySize; i++) if (shaders.GetArrayElementAtIndex(i).objectReferenceValue == shader) exists = true;
                if (!exists) { int i = shaders.arraySize; shaders.InsertArrayElementAtIndex(i); shaders.GetArrayElementAtIndex(i).objectReferenceValue = shader; }
            }
            graphics.ApplyModifiedPropertiesWithoutUndo();
        }
        [MenuItem("Helheim/Build Windows MVP")]
        public static void BuildWindows()
        {
            if (!File.Exists(ScenePath)) { CreateScene(); Debug.Log("Scene preparation requested. After import finishes, choose Build Windows MVP again."); return; }
            CreateScene(); Configure(); AssetDatabase.SaveAssets();
            Directory.CreateDirectory("Builds/Windows");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { File.Exists(CircularWorldAuthoring.Path) ? CircularWorldAuthoring.Path : ScenePath }, locationPathName = "Builds/Windows/EchoOfHelheim.exe",
                target = BuildTarget.StandaloneWindows64, options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded) throw new System.Exception("Build failed: " + report.summary.result);
            Debug.Log("Windows MVP built: " + Path.GetFullPath("Builds/Windows/EchoOfHelheim.exe"));
        }
    }
}
