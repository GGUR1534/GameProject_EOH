using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Helheim.Editor
{
    public static class SceneAuthoring
    {
        public static void Convert(HelheimGame game)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play mode before editing the scene.");
            if (game.IsSceneAuthored)
            {
                Selection.activeGameObject = game.gameObject;
                Debug.Log("This scene is already editable. Existing placements were preserved.");
                return;
            }
            var scene = game.gameObject.scene;
            var previousRoots = scene.GetRootGameObjects();
            WorldBuilder.Build(game);
            HUDBuilder.Build();
            var systems = new GameObject("Systems").transform;
            var enemies = new GameObject("Enemies").transform;
            var relics = new GameObject("Interactables").transform;
            var lighting = new GameObject("Lighting").transform;
            var areas = new GameObject("Gameplay Areas").transform;
            game.name = "Game Manager"; game.transform.SetParent(systems, true);
            var audio = game.GetComponent<AudioSource>();
            if (!audio) audio = game.gameObject.AddComponent<AudioSource>();
            audio.playOnAwake = false; audio.volume = .32f; game.SetAudio(audio);
            var patrols = new[]
            {
                WorldBuilder.Area("Threshold patrol", areas, new Vector3(0, 1, 11.5f), new Vector3(15.6f, 3, 13)),
                WorldBuilder.Area("Channel bank patrol", areas, new Vector3(0, 1, 26.75f), new Vector3(15.6f, 3, 7.5f)),
                WorldBuilder.Area("Sanctuary patrol", areas, new Vector3(0, 1, 49.5f), new Vector3(15.6f, 3, 19))
            };
            Directory.CreateDirectory("Assets/Helheim/Prefabs/Enemies");
            Directory.CreateDirectory("Assets/Helheim/Prefabs/Interactables");
            foreach (var obj in scene.GetRootGameObjects().Where(x => !previousRoots.Contains(x)).ToArray())
            {
                if (obj.TryGetComponent<Wraith>(out var enemy))
                {
                    var prefabInstance = Connect(obj, "Assets/Helheim/Prefabs/Enemies/" + (enemy.Hunter ? "ListeningWraith" : "WanderingWraith") + ".prefab");
                    var instance = prefabInstance.GetComponent<Wraith>();
                    instance.MinZ = enemy.MinZ; instance.MaxZ = enemy.MaxZ;
                    instance.PatrolArea = patrols[enemy.MinZ < 20 ? 0 : enemy.MinZ < 35 ? 1 : 2];
                    prefabInstance.transform.SetParent(enemies, true);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
                    if (prefabInstance != obj) UnityEngine.Object.DestroyImmediate(obj);
                }
                else if (obj.TryGetComponent<Relic>(out var relic))
                {
                    if (relic.Kind == RelicKind.Rune) obj.name = "Rune " + (relic.Index == 0 ? "I" : "II");
                    var prefabInstance = Connect(obj, "Assets/Helheim/Prefabs/Interactables/" + relic.Kind + ".prefab");
                    var instance = prefabInstance.GetComponent<Relic>(); instance.Index = relic.Index;
                    prefabInstance.transform.SetParent(relics, true);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
                    if (prefabInstance != obj) UnityEngine.Object.DestroyImmediate(obj);
                }
                else if (obj.GetComponent<Camera>()) obj.name = "Main Camera";
                else if (obj.GetComponent<Light>() || obj.GetComponent<UnityEngine.Rendering.Volume>()) obj.transform.SetParent(lighting, true);
                else if (obj.name == "The three reaches") obj.name = "Environment";
                else if (obj.GetComponent<Wanderer>()) obj.name = "Player";
                else if (obj.GetComponent<Canvas>()) obj.name = "UI - Helheim HUD";
            }
            EditorUtility.SetDirty(game);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Selection.activeGameObject = game.Player.gameObject;
            if (SceneView.lastActiveSceneView)
                SceneView.lastActiveSceneView.LookAt(new Vector3(0, 0, 13), Quaternion.Euler(55, 0, 0), 24);
            Debug.Log("Helheim converted: saved world, player, cameras, HUD, prefab enemies and interactables. Play no longer constructs the level.");
        }
        static GameObject Connect(GameObject source, string path)
        {
            Vector3 p = source.transform.position;
            Quaternion r = source.transform.rotation;
            GameObject instance;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!prefab)
            {
                source.transform.position = Vector3.zero;
                PrefabUtility.SaveAsPrefabAssetAndConnect(source, path, InteractionMode.AutomatedAction);
                instance = source;
            }
            else instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, source.scene);
            instance.name = source.name;
            instance.transform.SetPositionAndRotation(p, r);
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
            return instance;
        }
    }
}
