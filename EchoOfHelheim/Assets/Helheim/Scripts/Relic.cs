using UnityEngine;
using TMPro;

namespace Helheim
{
    public enum RelicKind { Soul, Rune, Upgrade, Purify, Key, Portal, FireUpgrade, FinalKey }
    public sealed class Relic : MonoBehaviour
    {
        public RelicKind Kind;
        public int Index;
        public bool Used;
        public Transform Ornament;
        public TextMeshPro Label;
        HelheimGame G => HelheimGame.Instance;
        public string Prompt
        {
            get
            {
                switch (Kind)
                {
                    case RelicKind.Soul: return "E  /  Gather soul";
                    case RelicKind.Rune: return Time.time >= G.RevealUntil ? "1 + RMB / Reveal rune order, then E" : "E / Awaken rune " + (Index + 1);
                    case RelicKind.Upgrade: return G.State.Keys < 1 ? "SEALED / Solve the rune sequence first" : G.State.Souls < 3 ? $"NEED {3 - G.State.Souls} MORE SOULS / Collect gold motes" : "E / Unlock FROST - spend 3 souls";
                    case RelicKind.Purify: return "E  /  Purify · -60 echo, +2 health · once";
                    case RelicKind.FireUpgrade: return G.State.Keys < 2 || !G.State.FrostUnlocked ? "SEALED / Recover the channel shard first" : G.State.Souls < 3 ? $"NEED {3 - G.State.Souls} MORE SOULS / Search this bank" : "E / Unlock FIRE - spend 3 souls";
                    case RelicKind.FinalKey: return G.FirePuzzle && G.FirePuzzle.Solved ? "E / Recover ember shard" : $"SEALED / Light both braziers with FIRE ({(G.FirePuzzle ? G.FirePuzzle.LitCount : 0)}/2)";
                    case RelicKind.Key: return "E  /  Recover channel shard";
                    default: return G.State.Keys < 3 || !G.State.FireUnlocked ? $"SEALED / Special shards {G.State.Keys}/3 - unlock FIRE" : "E / Awaken return gate - echo rises to 100";
                }
            }
        }
        void Start() { G.Relics.Add(this); }
        void Update()
        {
            if (Ornament && Kind != RelicKind.Rune) Ornament.Rotate(0, 25 * Time.deltaTime, 0);
            if (Label)
            {
                Label.transform.rotation = G.View.transform.rotation;
                if (Kind == RelicKind.Rune) Label.text = G.RuneSolved ? "AWAKENED" : Time.time < G.RevealUntil ? (Index == 0 ? "I" : "II") : "?";
            }
            if (Kind == RelicKind.Rune && G.RuneSolved) Used = true;
        }
        public void Interact()
        {
            if (Used || !G.Running) return;
            switch (Kind)
            {
                case RelicKind.Soul: G.State.CollectSoul(); Consume(); G.Tone(770); break;
                case RelicKind.Rune: G.UseRune(Index); break;
                case RelicKind.Upgrade:
                    if (G.State.Upgrade()) { Used = true; G.Pulse(transform.position, G.Cyan, 5, 1); G.Say("FROST awakened. Press 2 to select it. The sealed passage is open.", 7); G.Tone(880); }
                    else G.Say("The altar needs the rune shard and 3 souls. Gold motes along the path contain souls.");
                    break;
                case RelicKind.Purify: Used = true; G.State.Purify(); G.Say("The echo settles. This shrine is now spent."); G.Tone(330); if (Label) Label.text = "SPENT"; break;
                case RelicKind.FireUpgrade:
                    if (G.State.UpgradeFire()) { Used = true; G.Say("FIRE awakened. Press 3, then RMB to burn vines and light braziers.", 8); G.Tone(550); }
                    else G.Say("The ember altar needs FROST, the channel shard and 3 souls.");
                    break;
                case RelicKind.FinalKey:
                    if (!G.FirePuzzle || !G.FirePuzzle.Solved) { G.Say("Burn vines and light both braziers with FIRE first."); break; }
                    G.State.CollectKey(); Consume(); G.Say("Ember shard recovered. Awaken the return gate."); G.Tone(990); break;
                case RelicKind.Key: G.State.CollectKey(); Consume(); G.Say("Channel shard recovered. Gather 3 souls nearby and use the ember altar.", 6); G.Tone(880); break;
                case RelicKind.Portal:
                    if (G.State.OpenPortal())
                    {
                        Used = true; G.Say("The final toll wakes the dead. Enter the light beyond the gate!", 8); G.Tone(220);
                        G.Portal.gameObject.SetActive(true);
                        foreach (var enemy in G.Enemies) if (enemy) enemy.Hear(transform.position, 15);
                    }
                    else G.Say("The gate requires all three special shards and the awakened fire bell.");
                    break;
            }
        }
        void Consume() { Used = true; gameObject.SetActive(false); }
        void OnDestroy() { if (HelheimGame.Instance) HelheimGame.Instance.Relics.Remove(this); }
    }
}
