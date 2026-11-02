#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Helheim
{
    public sealed class SoundChecks : MonoBehaviour
    {
        readonly List<string> results = new List<string>();
        Keyboard original, keyboard;
        bool backedUp, hadVolume, hadMute;
        float oldVolume;
        int oldMute, failures;
        void Check(bool ok, string text) { results.Add((ok ? "PASS " : "FAIL ") + text); if (!ok) failures++; }
        IEnumerator Press(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key)); yield return null; yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null;
        }
        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);
            hadVolume = PlayerPrefs.HasKey(SoundPreferences.VolumeKey); hadMute = PlayerPrefs.HasKey(SoundPreferences.MuteKey);
            oldVolume = PlayerPrefs.GetFloat(SoundPreferences.VolumeKey); oldMute = PlayerPrefs.GetInt(SoundPreferences.MuteKey); backedUp = true;
            PlayerPrefs.DeleteKey(SoundPreferences.VolumeKey); PlayerPrefs.DeleteKey(SoundPreferences.MuteKey);
            var settings = FindFirstObjectByType<SoundPreferences>(); settings.Reload();
            float maximum = settings.Source.volume;
            original = Keyboard.current; if (original != null) InputSystem.DisableDevice(original);
            keyboard = InputSystem.AddDevice<Keyboard>("Sound test keyboard");
            yield return null;
            Check(settings.Volume == 1 && !settings.Muted && settings.Label.gameObject.activeSelf, "Default preserves authored maximum and shows settings at title");
            yield return Press(Key.Minus);
            Check(Mathf.Abs(settings.Volume - .9f) < .001f && Mathf.Abs(settings.Source.volume - maximum * .9f) < .001f, "Minus changes saved volume and actual AudioSource gain");
            yield return Press(Key.M);
            Check(settings.Muted && settings.Source.mute && settings.Label.text.Contains("MUTED"), "M mutes source and updates visible status");
            yield return Press(Key.Equals);
            Check(settings.Volume == 1 && settings.Muted, "Volume adjustment retains mute preference");
            settings.SetVolume(2); Check(settings.Volume == 1, "Volume clamps at maximum");
            settings.SetVolume(-1); Check(settings.Volume == 0 && settings.Source.volume == 0, "Volume clamps at silence");
            settings.SetVolume(.6f);
            yield return Press(Key.Enter); yield return Press(Key.Minus);
            Check(Mathf.Abs(settings.Volume - .6f) < .001f && !settings.Label.gameObject.activeSelf, "Gameplay ignores settings hotkeys and hides settings label");
            yield return Press(Key.Escape); yield return Press(Key.M);
            Check(!settings.Muted && !settings.Source.mute && settings.Label.gameObject.activeSelf, "Paused settings remain interactive at zero time scale");
            settings.ToggleMute();
            HelheimGame.Instance.Restart(); yield return new WaitForSecondsRealtime(.5f);
            settings = FindFirstObjectByType<SoundPreferences>();
            Check(Mathf.Abs(settings.Volume - .6f) < .001f && settings.Muted && settings.Source.mute, "New scene instance restores saved volume and mute");
            Check(Mathf.Abs(PlayerPrefs.GetFloat(SoundPreferences.VolumeKey) - .6f) < .001f && PlayerPrefs.GetInt(SoundPreferences.MuteKey) == 1, "Both preferences written to persistent storage");
            Directory.CreateDirectory("../Artifacts"); File.WriteAllLines("../Artifacts/sound-checks.txt", results);
            if (failures > 0) Debug.LogError("Sound checks: " + failures + " failed"); else Debug.Log("Sound checks: " + results.Count + " passed");
            Destroy(gameObject);
        }
        void OnDestroy()
        {
            if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
            if (original != null && original.added) InputSystem.EnableDevice(original);
            if (!backedUp) return;
            if (hadVolume) PlayerPrefs.SetFloat(SoundPreferences.VolumeKey, oldVolume); else PlayerPrefs.DeleteKey(SoundPreferences.VolumeKey);
            if (hadMute) PlayerPrefs.SetInt(SoundPreferences.MuteKey, oldMute); else PlayerPrefs.DeleteKey(SoundPreferences.MuteKey);
            PlayerPrefs.Save();
            var settings = FindFirstObjectByType<SoundPreferences>(); if (settings) settings.Reload();
        }
    }
}
#endif
