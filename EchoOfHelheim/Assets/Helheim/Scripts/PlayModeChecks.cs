#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Helheim
{
    // Development-only integration smoke test. Excluded from Windows players.
    public sealed class PlayModeChecks : MonoBehaviour
    {
        readonly List<string> results = new List<string>();
        int failures;
        Keyboard original, simulated;
        void Check(bool value, string name) { results.Add((value ? "PASS " : "FAIL ") + name); if (!value) failures++; }
        void Interact(HelheimGame g, Relic r)
        { g.Player.Teleport(r.transform.position + Vector3.back * .8f); g.SendMessage("InteractNearest"); }
        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);
            original = Keyboard.current;
            if (original != null) InputSystem.DisableDevice(original);
            simulated = InputSystem.AddDevice<Keyboard>("Helheim test keyboard");
            var g = HelheimGame.Instance; g.BeginRun();
            foreach (var e in g.Enemies) e.enabled = false;
            Check(g.Enemies.Count == 7, "Seven enemies spawned in three reaches");
            Check(g.Relics.Count == 16, "All required relics spawned");
            Check(g.Relics.First(r => r.Kind == RelicKind.Upgrade).Prompt.Contains("rune sequence"), "Locked frost altar explains missing rune prerequisite");
            g.Say("Keep this guidance"); g.FirePuzzle.ReceiveFire(new Vector3(0,1,2), 5.5f);
            Check(g.Message == "Keep this guidance" && !g.FirePuzzle.Burned, "Distant fire does not replace local guidance or solve puzzle");
            float startZ = g.Player.transform.position.z;
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.W));
            yield return new WaitForSeconds(.3f);
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
            yield return null;
            Check(g.Player.transform.position.z > startZ + .5f, "W input moves the actual CharacterController: " + startZ + " -> " + g.Player.transform.position.z);
            foreach (var r in g.Relics.Where(r => r.Kind == RelicKind.Soul && r.transform.position.z < 20).ToArray()) Interact(g, r);
            Check(g.State.Souls == 3, "Three fixed souls are collectable through proximity interaction");
            var runes = g.Relics.Where(r => r.Kind == RelicKind.Rune).OrderBy(r => r.Index).ToArray();
            g.Player.Teleport(new Vector3(0, 1, 10)); g.Ring();
            Interact(g, runes[1]); Check(g.RuneStep == 0 && g.State.Keys == 0, "Wrong rune order does not grant a shard");
            Interact(g, runes[0]); Interact(g, runes[1]);
            Check(g.State.Keys == 1 && g.RuneSolved, "Revealed rune sequence grants first shard");
            Interact(g, g.Relics.First(r => r.Kind == RelicKind.Upgrade));
            yield return null;
            Check(g.State.FrostUnlocked && !g.Gate.gameObject.activeSelf && g.State.Souls == 0, "Upgrade spends souls and opens collision gate");
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.Digit2)); yield return null; yield return null;
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState()); yield return null;
            Check(g.FrostSelected, "Digit 2 selects unlocked frost");
            yield return new WaitForSeconds(Mathf.Max(0, g.State.BellReadyAt - Time.time) + .1f);
            var wet = g.Enemies.First(e => !e.Hunter && e.MinZ == 23);
            wet.transform.position = new Vector3(-4, 1, 26); g.Player.Teleport(new Vector3(-3, 1, 26)); g.Ring(); wet.Hit();
            yield return null;
            Check(!wet && g.Enemies.Count == 6, "Wet enemy freezes and one strike shatters it");
            g.Player.Teleport(new Vector3(0, 1, 30)); yield return null;
            g.Player.Teleport(new Vector3(0, 1, 35)); yield return null; yield return null;
            Check(g.Player.transform.position.z < 32, "Unfrozen channel returns player to bank");
            yield return new WaitForSeconds(Mathf.Max(0, g.State.BellReadyAt - Time.time) + .1f);
            g.Player.Teleport(new Vector3(0, 1, 30)); g.Ring(); yield return null;
            g.Player.Teleport(new Vector3(0, 1, 35)); yield return null; yield return null;
            Check(g.Ice.gameObject.activeSelf && g.Player.transform.position.z > 32, "Frost creates a traversable bridge");
            yield return new WaitForSeconds(12.2f);
            Check(g.Player.transform.position.z < 32 && !g.Ice.gameObject.activeSelf, "Expired bridge safely returns player to bank: " + g.Player.transform.position + " ice=" + g.Ice.gameObject.activeSelf);
            Interact(g, g.Relics.First(r => r.Kind == RelicKind.Key));
            Check(g.State.Keys == 2, "Far bank grants second shard");
            Check(g.Relics.First(r => r.Kind == RelicKind.FireUpgrade).Prompt.Contains("MORE SOULS"), "Second altar shows missing soul cost");
            Check(!g.State.OpenPortal(), "Two shards cannot bypass fire puzzle");
            var final = g.Relics.First(r => r.Kind == RelicKind.FinalKey);
            Interact(g, final); Check(g.State.Keys == 2, "Sealed ember shard cannot be collected");
            foreach (var soul in g.Relics.Where(r => r.Kind == RelicKind.Soul && !r.Used).ToArray()) Interact(g, soul);
            Interact(g, g.Relics.First(r => r.Kind == RelicKind.FireUpgrade));
            Check(g.State.FireUnlocked, "Guaranteed far-bank souls unlock fire");
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.Digit3)); yield return null; yield return null;
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState()); yield return null;
            Check(g.SelectedBell == BellElement.Fire, "Digit 3 selects fire");
            g.Player.Teleport(new Vector3(8, 1, 43)); g.Ring(); yield return null;
            Check(g.FirePuzzle.Burned && !g.FirePuzzle.Vines.activeSelf && !g.FirePuzzle.Solved, "Fire at outer edge burns actual barrier without solving braziers");
            foreach (var brazier in g.FirePuzzle.Braziers)
            {
                yield return new WaitForSeconds(Mathf.Max(0, g.State.BellReadyAt - Time.time) + .1f);
                g.Player.Teleport(brazier.position + Vector3.back); g.Ring(); yield return null;
            }
            Check(g.FirePuzzle.Solved && g.FirePuzzle.Flames.All(f => f.activeSelf), "Both fire braziers unlock shard");
            Check(g.Objective().Contains("Seal broken") && final.Prompt.Contains("Recover"), "Solved puzzle directs player to collect the ember shard");
            g.Say("Retain message"); g.FirePuzzle.ReceiveFire(g.FirePuzzle.Braziers[0].position, 5.5f);
            Check(g.Message == "Retain message", "Already-lit brazier does not repeat puzzle notification");
            Interact(g, final); final.Interact(); Check(g.State.Keys == 3, "Ember shard grants exactly one key");
            var a = g.Enemies[0]; var b = g.Enemies[1]; var c = g.Enemies[2];
            a.transform.position = new Vector3(-5,1,12); b.transform.position = new Vector3(-4,1,12); c.transform.position = new Vector3(5,1,12);
            a.ReceiveBell(BellElement.Fire); b.ReceiveBell(BellElement.Fire);
            int ah=a.Health, bh=b.Health, ch=c.Health; a.Hit();
            Check(a.Health == ah-2 && b.Health == bh-1 && b.FireMarked && c.Health == ch, "Fire strike bursts locally without chain detonation");
            b.ReceiveBell(BellElement.Frost); Check(!b.FireMarked, "Frost overwrites fire");
            b.transform.position = new Vector3(-4,1,26); b.ReceiveBell(BellElement.Frost); b.ReceiveBell(BellElement.Fire);
            bh=b.Health; b.Hit(); Check(b.Health == bh-2, "Fire overwrites freeze instead of shattering");
            c.FireDuration=.1f; c.ReceiveBell(BellElement.Fire); yield return new WaitForSeconds(.2f);
            Check(!c.FireMarked, "Fire mark expires");
            var shrine = g.Relics.First(r => r.Kind == RelicKind.Purify);
            Interact(g, shrine); int echo = g.State.Echo; shrine.Interact();
            Check(shrine.Used && g.State.Echo == echo, "Shrine cannot be used twice");
            Interact(g, g.Relics.First(r => r.Kind == RelicKind.Portal)); yield return null;
            Check(g.State.PortalOpen && g.State.Echo == 100 && !g.State.Won, "Gate activation starts danger without immediate victory");
            g.Player.Teleport(new Vector3(0, 1, 57)); yield return null; yield return null;
            Check(g.State.Won, "Walking into active gate wins");
            g.Restart(); yield return new WaitForSeconds(.5f); g = HelheimGame.Instance;
            Check(g.State.Health == 5 && g.State.Keys == 0 && !g.State.FrostUnlocked && g.State.Echo == 0 && !g.State.FireUnlocked && !g.FirePuzzle.Burned && !g.FirePuzzle.Solved && g.FirePuzzle.Vines.activeSelf && g.Enemies.Count == 7, "Restart rebuilds enemies and resets progression");
            for (int i = 0; i < 5; i++) g.State.Hurt(); yield return null;
            Check(g.State.Finished && !g.State.Won, "Death ends the run");
            g.Restart(); yield return new WaitForSeconds(.5f);
            Check(HelheimGame.Instance.State.Health == 5, "Restart after death restores health");
            Directory.CreateDirectory("../Artifacts");
            File.WriteAllLines("../Artifacts/playmode-checks.txt", results);
            if (failures > 0) Debug.LogError("Helheim playmode checks: " + failures + " failures. See Artifacts/playmode-checks.txt");
            else Debug.Log("Helheim playmode checks: " + results.Count + " passed.");
            Destroy(gameObject);
        }
        void OnDestroy()
        {
            if (simulated != null && simulated.added) InputSystem.RemoveDevice(simulated);
            if (original != null && original.added) InputSystem.EnableDevice(original);
        }
    }
}
#endif
