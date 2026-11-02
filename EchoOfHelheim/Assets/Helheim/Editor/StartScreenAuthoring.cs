using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;

namespace Helheim
{
    public static class StartScreenAuthoring
    {
        [MenuItem("Helheim/Add start screen")]
        public static void Apply()
        {
            if (Application.isPlaying) throw new System.InvalidOperationException("Stop Play first.");
            var hud = Object.FindFirstObjectByType<HelheimHUD>();
            if (!hud.startPanel)
            {
                hud.startPanel = Object.Instantiate(hud.endPanel, hud.endPanel.transform.parent);
                hud.startPanel.name = "Start screen";
                hud.startText = hud.startPanel.GetComponentInChildren<TextMeshProUGUI>(true);
            }
            hud.startText.text = HelheimHUD.Welcome;
            hud.startText.rectTransform.sizeDelta = new Vector2(1350, 700);
            hud.startText.fontSize = 30;
            hud.startPanel.GetComponent<UnityEngine.UI.Image>().color = new Color(.025f,.055f,.075f,.99f);
            hud.startPanel.SetActive(false); // Keep level visible while editing; activated by HUD on Play.
            hud.ending.rectTransform.sizeDelta = new Vector2(1350, 650);
            EditorUtility.SetDirty(hud); EditorUtility.SetDirty(hud.ending);
            EditorSceneManager.MarkSceneDirty(hud.gameObject.scene); EditorSceneManager.SaveScene(hud.gameObject.scene);
        }
    }
}
