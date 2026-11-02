#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Helheim
{
    public sealed class MenuChecks : MonoBehaviour
    {
        readonly List<string> results = new List<string>();
        Keyboard original, keyboard;
        int failures;
        void Check(bool ok, string text) { results.Add((ok ? "PASS " : "FAIL ") + text); if (!ok) failures++; }
        IEnumerator Press(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key)); yield return null; yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null;
        }
        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);
            original = Keyboard.current; if (original != null) InputSystem.DisableDevice(original);
            keyboard = InputSystem.AddDevice<Keyboard>("Menu test keyboard");
            var g = HelheimGame.Instance; var hud = FindFirstObjectByType<HelheimHUD>();
            Vector3 p = g.Player.transform.position, e = g.Enemies[0].transform.position;
            yield return Press(Key.W); g.Ring(); g.Player.Attack();
            yield return new WaitForSecondsRealtime(1.1f);
            Check(!g.Running && hud.startPanel.activeSelf, "Saved start screen blocks gameplay before Enter");
            Check(g.Player.transform.position == p && g.Enemies[0].transform.position == e && g.State.Echo == 0, "Start screen prevents player movement, AI movement and bell use");
            Check(g.Elapsed() == "00:00", "Waiting at title does not count toward run time");
            yield return Press(Key.Enter);
            Check(g.Started && g.Running && !hud.startPanel.activeSelf, "Enter begins run and dismisses title");
            yield return new WaitForSecondsRealtime(1.1f);
            Check(g.Elapsed() != "00:00", "Run timer advances after starting");
            yield return Press(Key.Escape); string time = g.Elapsed();
            yield return new WaitForSecondsRealtime(1.1f);
            Check(g.Paused && hud.endPanel.activeSelf && hud.ending.text.Contains("Frost freezes"), "Pause displays controls and elemental help");
            Check(g.Elapsed() == time && Time.timeScale == 0, "Pause freezes gameplay and run timer");
            yield return Press(Key.Escape); Check(g.Running && Time.timeScale == 1, "Escape resumes gameplay");
            yield return Press(Key.Escape); yield return Press(Key.R);
            yield return new WaitForSecondsRealtime(.5f);
            g = HelheimGame.Instance; hud = FindFirstObjectByType<HelheimHUD>();
            Check(!g.Started && !g.Running && hud.startPanel.activeSelf && g.Elapsed() == "00:00", "Restart returns to title with clean timer");
            Directory.CreateDirectory("../Artifacts"); File.WriteAllLines("../Artifacts/menu-checks.txt", results);
            if (failures > 0) Debug.LogError("Menu checks: " + failures + " failed"); else Debug.Log("Menu checks: " + results.Count + " passed");
            Destroy(gameObject);
        }
        void OnDestroy()
        {
            if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
            if (original != null && original.added) InputSystem.EnableDevice(original);
        }
    }
}
#endif
