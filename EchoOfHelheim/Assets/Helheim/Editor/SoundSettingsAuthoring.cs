using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace Helheim
{
    public static class SoundSettingsAuthoring
    {
        [MenuItem("Helheim/Add sound settings")]
        public static void Apply()
        {
            if (Application.isPlaying) throw new System.InvalidOperationException("Stop Play first.");
            var game = Object.FindFirstObjectByType<HelheimGame>();
            var hud = Object.FindFirstObjectByType<HelheimHUD>();
            var settings = game.GetComponent<SoundPreferences>();
            if (!settings) settings = game.gameObject.AddComponent<SoundPreferences>();
            settings.Source = game.GetComponent<AudioSource>();
            if (!settings.Label)
            {
                settings.Label = Object.Instantiate(hud.ending, hud.transform);
                settings.Label.name = "Sound settings";
            }
            var rect = settings.Label.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, 0);
            rect.pivot = new Vector2(.5f, 0); rect.anchoredPosition = new Vector2(0, 60);
            rect.sizeDelta = new Vector2(1300, 90);
            settings.Label.fontSize = 24;
            settings.Label.text = "SOUND 100%\n<size=20>- / + Volume     M Mute     Settings saved automatically</size>";
            settings.Label.gameObject.SetActive(false);
            EditorUtility.SetDirty(settings);
            EditorSceneManager.MarkSceneDirty(game.gameObject.scene); EditorSceneManager.SaveScene(game.gameObject.scene);
        }
    }
}
