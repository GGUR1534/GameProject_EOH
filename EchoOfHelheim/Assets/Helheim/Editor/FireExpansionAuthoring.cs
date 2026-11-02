using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace Helheim
{
    public static class FireExpansionAuthoring
    {
        [MenuItem("Helheim/Add fire expansion to scene")]
        public static void Apply()
        {
            if (Application.isPlaying) throw new System.InvalidOperationException("Stop Play first.");
            var g = Object.FindFirstObjectByType<HelheimGame>();
            if (g.FirePuzzle) return;
            var root = new GameObject("Fire expansion");
            Undo.RegisterCreatedObjectUndo(root, "Add fire expansion");
            var puzzle = root.AddComponent<FirePuzzle>();
            var vines = new GameObject("Spirit vines - burn with FIRE");
            vines.transform.SetParent(root.transform); vines.transform.position = new Vector3(0, 1, 46);
            var barrier = vines.AddComponent<BoxCollider>(); barrier.size = new Vector3(18, 2.5f, .6f);
            for (int x = -8; x <= 8; x += 2)
            {
                var stalk = WorldBuilder.Shape("Twisted vine", PrimitiveType.Cube, new Vector3(x, 0, 0), new Vector3(.35f, 2.6f, .4f), g.Gold, vines.transform);
                stalk.transform.localRotation = Quaternion.Euler(0, 0, x % 4 == 0 ? 30 : -30);
            }
            WorldBuilder.Label("SPIRIT VINES / FIRE", new Vector3(0, 1.8f, 0), 2.3f, vines.transform);
            puzzle.Vines = vines;
            puzzle.Braziers = new Transform[2]; puzzle.Flames = new GameObject[2];
            for (int i = 0; i < 2; i++)
            {
                var brazier = new GameObject("Brazier " + (i + 1)); brazier.transform.SetParent(root.transform); brazier.transform.position = new Vector3(i == 0 ? -6 : 6, .6f, 49);
                WorldBuilder.Shape("Bowl", PrimitiveType.Cylinder, Vector3.zero, new Vector3(1.3f, .6f, 1.3f), g.Dark, brazier.transform);
                var flame = WorldBuilder.Shape("Flame", PrimitiveType.Sphere, Vector3.up, new Vector3(.6f, 1.3f, .6f), g.Red, brazier.transform);
                var light = flame.AddComponent<Light>(); light.color = new Color(1, .25f, .04f); light.range = 5; light.intensity = 2;
                flame.SetActive(false); puzzle.Braziers[i] = brazier.transform; puzzle.Flames[i] = flame;
                WorldBuilder.Label("FIRE " + (i + 1), new Vector3(0, 2, 0), 2.2f, brazier.transform);
            }
            puzzle.Status = WorldBuilder.Label("FIRE / BRAZIERS 0 / 2", new Vector3(0, .3f, 49), 2.5f, root.transform);
            Add(RelicKind.FireUpgrade, new Vector3(-4, .8f, 42), "EMBER ALTAR", root.transform, g);
            Add(RelicKind.FinalKey, new Vector3(0, 1, 51), "EMBER SHARD", root.transform, g);
            Add(RelicKind.Soul, new Vector3(-5, .8f, 39.5f), "SOUL", root.transform, g);
            Add(RelicKind.Soul, new Vector3(4, .8f, 40), "SOUL", root.transform, g);
            Add(RelicKind.Soul, new Vector3(5, .8f, 43), "SOUL", root.transform, g);
            g.FirePuzzle = puzzle; EditorUtility.SetDirty(g);
            foreach (var text in Object.FindObjectsByType<TMPro.TextMeshProUGUI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            { text.text = text.text.Replace("1 / 2  Bell", "1 / 2 / 3  Bell").Replace("SHARDS  0 / 2", "SHARDS  0 / 3"); EditorUtility.SetDirty(text); }
            AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(g.gameObject.scene); EditorSceneManager.SaveScene(g.gameObject.scene);
            Selection.activeGameObject = root;
        }
        static void Add(RelicKind kind, Vector3 position, string label, Transform parent, HelheimGame g)
        {
            var template = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Helheim/Prefabs/Interactables/" + (kind == RelicKind.Soul ? "Soul" : kind == RelicKind.FireUpgrade ? "Upgrade" : "Key") + ".prefab");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(template); go.transform.SetParent(parent); go.transform.position = position; go.name = label;
            var relic = go.GetComponent<Relic>(); relic.Kind = kind; relic.Label.text = label;
            relic.Ornament.GetComponent<Renderer>().sharedMaterial = kind == RelicKind.Soul ? g.Gold : g.Red;
            PrefabUtility.RecordPrefabInstancePropertyModifications(relic); PrefabUtility.RecordPrefabInstancePropertyModifications(relic.Label);
            PrefabUtility.RecordPrefabInstancePropertyModifications(relic.Ornament.GetComponent<Renderer>());
        }
    }
}
