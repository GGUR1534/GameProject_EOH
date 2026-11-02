using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace Helheim
{
    public static class CombatFeedbackAuthoring
    {
        [MenuItem("Helheim/Add combat feedback")]
        public static void Apply()
        {
            if (Application.isPlaying) throw new System.InvalidOperationException("Stop Play first.");
            var g = Object.FindFirstObjectByType<HelheimGame>();
            foreach (string name in new[] { "ListeningWraith", "WanderingWraith" })
            {
                string path = "Assets/Helheim/Prefabs/Enemies/" + name + ".prefab";
                var root = PrefabUtility.LoadPrefabContents(path);
                try { Add(root, g); PrefabUtility.SaveAsPrefabAsset(root, path); }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            foreach (var enemy in Object.FindObjectsByType<Wraith>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Add(enemy.gameObject, g);
            Add(g.Player.gameObject, g);
            EditorSceneManager.MarkSceneDirty(g.gameObject.scene);
            EditorSceneManager.SaveScene(g.gameObject.scene); AssetDatabase.SaveAssets();
        }
        static void Add(GameObject owner, HelheimGame g)
        {
            if (owner.GetComponent<CombatFeedback>()) return;
            var feedback = owner.AddComponent<CombatFeedback>();
            feedback.Enemy = owner.GetComponent<Wraith>(); feedback.Player = owner.GetComponent<Wanderer>();
            feedback.Range = Circle(owner.transform, "Attack range - fixed boundary", g.Red, .045f);
            feedback.Charge = Circle(owner.transform, "Attack charge - expands to boundary", g.Gold, .08f);
            feedback.Caption = WorldBuilder.Label(feedback.Enemy ? "HP " + feedback.Enemy.Health + " / " + feedback.Enemy.Health : "", new Vector3(0, feedback.Enemy ? 2.05f : 1.65f, 0), 2.1f, owner.transform);
            feedback.Caption.name = feedback.Enemy ? "Health display" : "Hurt and guard display";
            feedback.Caption.color = Color.white;
        }
        static LineRenderer Circle(Transform parent, string name, Material material, float width)
        {
            var obj = new GameObject(name); obj.transform.SetParent(parent, false);
            var line = obj.AddComponent<LineRenderer>(); line.sharedMaterial = material; line.useWorldSpace = false;
            line.loop = true; line.positionCount = 64; line.widthMultiplier = width;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; line.receiveShadows = false;
            for (int i = 0; i < 64; i++) { float a = i * Mathf.PI * 2 / 64; line.SetPosition(i, new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a))); }
            line.enabled = false; return line;
        }
    }
}
