using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

namespace Helheim
{
    public sealed class SoundPreferences : MonoBehaviour
    {
        public const string VolumeKey = "Helheim.Audio.Volume", MuteKey = "Helheim.Audio.Muted";
        public AudioSource Source;
        public TextMeshProUGUI Label;
        public float Volume { get; private set; }
        public bool Muted { get; private set; }
        float authoredVolume;
        void Awake() { authoredVolume = Source.volume; Reload(); }
        public void Reload()
        {
            Volume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, 1));
            Muted = PlayerPrefs.GetInt(MuteKey, 0) != 0;
            Apply();
        }
        public void SetVolume(float value) { Volume = Mathf.Clamp01(value); Save(); }
        public void ToggleMute() { Muted = !Muted; Save(); }
        void Save()
        {
            Apply(); PlayerPrefs.SetFloat(VolumeKey, Volume); PlayerPrefs.SetInt(MuteKey, Muted ? 1 : 0); PlayerPrefs.Save();
        }
        void Apply() { Source.volume = authoredVolume * Volume; Source.mute = Muted; }
        void Update()
        {
            var g = HelheimGame.Instance;
            bool visible = g && (!g.Started || g.Paused);
            Label.gameObject.SetActive(visible);
            if (!visible) return;
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.minusKey.wasPressedThisFrame || kb.numpadMinusKey.wasPressedThisFrame) SetVolume(Volume - .1f);
                if (kb.equalsKey.wasPressedThisFrame || kb.numpadPlusKey.wasPressedThisFrame) SetVolume(Volume + .1f);
                if (kb.mKey.wasPressedThisFrame) ToggleMute();
            }
            Label.text = $"SOUND  {Mathf.RoundToInt(Volume * 100)}%{(Muted ? " / MUTED" : "")}\n<size=20>- / +  Volume     M  Mute     Settings saved automatically</size>";
        }
    }
}
