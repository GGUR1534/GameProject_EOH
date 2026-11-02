using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Helheim
{
    [DefaultExecutionOrder(-100)]
    public sealed class HelheimGame : MonoBehaviour
    {
        public static HelheimGame Instance { get; private set; }
        public RunState State { get; private set; }
        [SerializeField] Wanderer player;
        [SerializeField] Camera view;
        public Wanderer Player => player;
        public Camera View => view;
        public readonly List<Wraith> Enemies = new List<Wraith>();
        public readonly List<Relic> Relics = new List<Relic>();
        public BellElement SelectedBell { get; private set; }
        public bool FrostSelected => SelectedBell == BellElement.Frost;
        public FirePuzzle FirePuzzle;
        public HubWorld Hub;
        public bool Paused { get; private set; }
        public bool Started { get; private set; }
        public float RevealUntil { get; private set; }
        public float IceUntil { get; private set; }
        public string Message { get; private set; }
        public float MessageUntil { get; private set; }
        public int RuneStep { get; private set; }
        public bool RuneSolved { get; private set; }
        public Material Stone, Dark, Gold, Cyan, Water, Red, White;
        public Transform Gate, Ice, Portal;
        [Header("Scene-authored gameplay areas (move/resize in Scene view)")]
        public BoxCollider WetArea, RiverArea, IceArea, FrostCastArea, EscapeArea;
        public float BellRadius = 5.5f;
        [SerializeField] AudioSource audioSource;
        public bool IsSceneAuthored => player && view && WetArea && RiverArea && IceArea && FrostCastArea && EscapeArea;
        readonly Dictionary<int, AudioClip> tones = new Dictionary<int, AudioClip>();
        float elapsed;
        bool endSound;
        public bool Running => Started && !State.Finished && !Paused;

        void Awake()
        {
            Instance = this;
            State = new RunState();
            Time.timeScale = 1;
            Application.runInBackground = true;
            if (!IsSceneAuthored)
            {
                Debug.LogError("Helheim scene references are missing. Use Helheim > Convert MVP to editable scene.", this);
                enabled = false;
                return;
            }
            Ice.gameObject.SetActive(false);
            Portal.gameObject.SetActive(false);
            Say("Find the two rune stones. Ring RESONANCE to reveal their order.", 9);
        }
        public void SetPlayer(Wanderer p, Camera c) { player = p; view = c; }
        public void BeginRun()
        {
            if (Started) return;
            Started = true;
            Say("Find the two rune stones. Ring RESONANCE to reveal their order.", 9);
        }
        public void SetAudio(AudioSource source) { audioSource = source; }
        void Update()
        {
            var kb = Keyboard.current;
            if (!Started && kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)) BeginRun();
            if (kb != null && kb.rKey.wasPressedThisFrame && (State.Finished || Paused)) Restart();
            if (Started && kb != null && kb.escapeKey.wasPressedThisFrame && !State.Finished)
            {
                Paused = !Paused;
                Time.timeScale = Paused ? 0 : 1;
            }
            if (Running && kb != null)
            {
                if (kb.digit1Key.wasPressedThisFrame) SelectedBell = BellElement.Resonance;
                if (kb.digit2Key.wasPressedThisFrame)
                {
                    if (State.FrostUnlocked) SelectedBell = BellElement.Frost;
                    else Say("FROST is sealed. Bring 3 souls and the rune shard to the altar.");
                }
                if (kb.digit3Key.wasPressedThisFrame)
                { if (State.FireUnlocked) SelectedBell = BellElement.Fire; else Say("FIRE is sealed. Bring 3 souls and the channel shard to the ember altar."); }
                if (kb.eKey.wasPressedThisFrame) InteractNearest();
            }
            if (Running) elapsed += Time.deltaTime;
            if (Ice) Ice.gameObject.SetActive(Time.time < IceUntil);
            if (Gate) Gate.gameObject.SetActive(!State.FrostUnlocked);
            if (State.Finished && !endSound) { endSound = true; Tone(State.Won ? 880 : 100); }
            if (Running && State.PortalOpen && ContainsXZ(EscapeArea, Player.transform.position))
                State.Escape();
        }
        public void Restart() { Time.timeScale = 1; SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); }
        public void Say(string text, float seconds = 4) { Message = text; MessageUntil = Time.time + seconds; }
        public void Ring()
        {
            if (!Running || !State.Ring(Time.time, SelectedBell)) return;
            Vector3 p = Player.transform.position;
            Pulse(p, SelectedBell == BellElement.Fire ? Red : FrostSelected ? Cyan : Gold, BellRadius, .55f);
            Tone(SelectedBell == BellElement.Fire ? 330 : FrostSelected ? 660 : 440);
            if (SelectedBell == BellElement.Fire && FirePuzzle) FirePuzzle.ReceiveFire(p, BellRadius);
            if (FrostSelected)
            {
                if (ContainsXZ(FrostCastArea, p))
                { IceUntil = Time.time + 12; Say("Ice holds for 12 seconds. Ring again from either bank to refresh it."); }
            }
            else if (SelectedBell == BellElement.Resonance && Relics.Exists(r => r && r.Kind == RelicKind.Rune && Vector3.Distance(p, r.transform.position) < 8))
            { RevealUntil = Time.time + 9; Say("The marks reveal the order: I, then II. Approach each stone and press E.", 9); }
            foreach (var e in Enemies)
            {
                if (!e) continue;
                float d = Vector3.Distance(p, e.transform.position);
                if (d <= BellRadius) e.ReceiveBell(SelectedBell);
                float range = (State.Tier == 0 ? 9 : 16) + (e.Hunter ? 5 : 0);
                if (d <= range) e.Hear(p, State.Tier == 2 ? 10 : 5);
            }
        }
        public Relic Nearest()
        {
            Relic best = null; float min = 2.6f;
            foreach (var r in Relics)
            {
                if (!r || !r.isActiveAndEnabled || r.Used) continue;
                float d = Vector3.Distance(r.transform.position, Player.transform.position);
                if (d < min) { min = d; best = r; }
            }
            return best;
        }
        void InteractNearest() { var r = Nearest(); if (r) r.Interact(); }
        public void UseRune(int index)
        {
            if (RuneSolved) return;
            if (Time.time > RevealUntil) { Say("The rune is hidden. Ring RESONANCE nearby first."); return; }
            if (index != RuneStep) { RuneStep = 0; Say("The sequence fades. Begin again with I."); Tone(150); return; }
            RuneStep++;
            Tone(550 + RuneStep * 110);
            if (RuneStep == 2)
            { RuneSolved = true; State.CollectKey(); Say("Rune shard recovered. Take 3 souls to FROST ALTAR.", 6); }
            else Say("I awakened. Find II.");
        }
        public string Objective()
        {
            if (State.Won) return "You carried an echo back to the living.";
            if (State.Health == 0) return "The silence takes you. Try a quieter path.";
            if (State.PortalOpen) return Hub ? "THE WAY IS OPEN / Enter the return light in the central sanctuary" : "THE WAY IS OPEN  /  Enter the northern gate";
            if (Hub)
            {
                if (!RuneSolved) return "01 / North: FORGOTTEN RUINS - gather 3 souls; reveal runes with 1 + RMB; activate I, II";
                if (!State.FrostUnlocked) return $"02 / Return to SANCTUARY - FROST ALTAR needs 3 souls ({Mathf.Min(State.Souls,3)}/3)";
                if (State.Keys < 2) return "03 / Southeast: FROZEN CHANNEL - 2 + RMB at the crossing; recover the shard";
                if (!State.FireUnlocked) return $"04 / Return to SANCTUARY - EMBER ALTAR needs 3 souls ({Mathf.Min(State.Souls,3)}/3)";
                if (State.Keys < 3) return FirePuzzle.Solved ? "05 / Southwest: collect the unsealed EMBER SHARD" : $"05 / Southwest: EMBER WILDS - 3 + RMB burns vines and lights braziers ({FirePuzzle.LitCount}/2)";
                return "06 / Return to SANCTUARY - activate the central return gate with E";
            }
            if (!RuneSolved) return RuneStep == 1 ? "01 / Rune I awakened - approach II and press E (1 + RMB reveals again)" : "01 / Find the rune stones - 1 + RMB reveals I, then II; E activates";
            if (!State.FrostUnlocked) return State.Souls < 3 ? $"02 / Collect gold souls ({State.Souls}/3), then visit FROST ALTAR" : "02 / Ready to upgrade - press E at FROST ALTAR to open the passage";
            if (State.Keys < 2) return "03 / At FROST CROSSING: 2 + RMB creates a 12s bridge; cross and collect the shard";
            if (!State.FireUnlocked) return State.Souls < 3 ? $"04 / Collect souls on this bank ({State.Souls}/3), then visit EMBER ALTAR" : "04 / Press E at EMBER ALTAR to unlock FIRE";
            if (State.Keys < 3)
            {
                if (FirePuzzle && !FirePuzzle.Burned) return "05 / Approach the spirit vines - 3 + RMB burns a passage";
                if (FirePuzzle && !FirePuzzle.Solved) return $"05 / Approach each brazier and ring FIRE (3 + RMB): {FirePuzzle.LitCount}/2 lit";
                return "05 / Seal broken - press E at EMBER SHARD between the braziers";
            }
            return "06  /  Awaken the return gate and escape";
        }
        public string Elapsed() => $"{(int)elapsed / 60:00}:{(int)elapsed % 60:00}";
        public static bool ContainsXZ(BoxCollider area, Vector3 p, float margin = 0)
        {
            if (!area) return false;
            var local = area.transform.InverseTransformPoint(p) - area.center;
            var scale = area.transform.lossyScale;
            return Mathf.Abs(local.x) < area.size.x * .5f + margin / Mathf.Max(.001f, Mathf.Abs(scale.x))
                && Mathf.Abs(local.z) < area.size.z * .5f + margin / Mathf.Max(.001f, Mathf.Abs(scale.z));
        }
        public bool IsWet(Vector3 p) => ContainsXZ(WetArea, p);
        public bool IsRiver(Vector3 p) => ContainsXZ(RiverArea, p);
        public bool IsIceSafe(Vector3 p) => Time.time < IceUntil && ContainsXZ(IceArea, p);
        public bool IsSafeBank(Vector3 p) => !ContainsXZ(RiverArea, p, 1);
        public bool SameBank(Vector3 a, Vector3 b)
        {
            var pa = RiverArea.transform.InverseTransformPoint(a) - RiverArea.center;
            var pb = RiverArea.transform.InverseTransformPoint(b) - RiverArea.center;
            float edge = RiverArea.size.z * .5f;
            return !((pa.z < -edge && pb.z > -edge) || (pa.z > edge && pb.z < edge));
        }
        public void Pulse(Vector3 position, Material mat, float radius, float duration)
        {
            var ring = new GameObject("Echo wave");
            ring.transform.position = new Vector3(position.x, .15f, position.z);
            var line = ring.AddComponent<LineRenderer>();
            line.sharedMaterial = mat; line.useWorldSpace = false; line.loop = true;
            line.positionCount = 64; line.widthMultiplier = .08f;
            for (int i = 0; i < 64; i++) { float a = i * Mathf.PI * 2 / 64; line.SetPosition(i, new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a))); }
            var effect = ring.AddComponent<RingEffect>(); effect.Radius = radius; effect.Duration = duration;
        }
        public void Tone(int frequency)
        {
            if (!audioSource) return;
            if (!tones.TryGetValue(frequency, out var clip))
            {
                const int count = 22050;
                var data = new float[count];
                for (int i = 0; i < count; i++)
                { float t = i / 22050f; data[i] = (Mathf.Sin(2 * Mathf.PI * frequency * t) + .25f * Mathf.Sin(2 * Mathf.PI * frequency * 2.76f * t)) * Mathf.Exp(-t * 6) * .4f; }
                clip = AudioClip.Create("Bell " + frequency, count, 1, 22050, false); clip.SetData(data, 0); tones[frequency] = clip;
            }
            audioSource.PlayOneShot(clip);
        }
        void OnDestroy() { foreach (var clip in tones.Values) if (clip) Destroy(clip); if (Instance == this) Instance = null; }
    }
    public sealed class RingEffect : MonoBehaviour
    {
        public float Radius, Duration;
        float age;
        void Update() { age += Time.deltaTime; transform.localScale = Vector3.one * Mathf.Lerp(.2f, Radius, age / Duration); if (age >= Duration) Destroy(gameObject); }
    }
}
