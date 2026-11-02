using UnityEngine;
using TMPro;

namespace Helheim
{
    public sealed class HelheimHUD : MonoBehaviour
    {
        public TextMeshProUGUI stats, objective, bell, notice, prompt, ending;
        public UnityEngine.UI.Image echoFill, cooldownFill;
        public GameObject endPanel;
        public GameObject startPanel;
        public TextMeshProUGUI startText;
        public const string Welcome = "<color=#EAB66A><size=48>ECHO OF HELHEIM</size></color>\nA bell to guide you home\n\n<size=24>Gather souls. Awaken Frost and Fire. Recover three shards to escape.\n\nWASD   Move     |     Mouse   Aim\nLeft click   Strike     |     Right click   Ring\n1 / 2 / 3   Select bell     |     E   Interact\nEsc   Pause and help\n\nEach ring attracts spirits. Leave the red attack circle before it fills.</size>\n\n<color=#EAB66A>ENTER / BEGIN JOURNEY</color>";
        HelheimGame G => HelheimGame.Instance;
        void Update()
        {
            if (!stats) return;
            var s = G.State;
            if (startPanel) startPanel.SetActive(!G.Started);
            stats.text = $"VITALITY  {s.Health} / 5       SOULS  {s.Souls}       SHARDS  {s.Keys} / 3       {G.Elapsed()}";
            objective.text = G.Objective();
            float remaining = Mathf.Max(0, s.BellReadyAt - Time.time);
            bell.text = $"{(G.SelectedBell == BellElement.Fire ? "03  FIRE" : G.FrostSelected ? "02  FROST" : "01  RESONANCE")}     /     {(remaining > 0 ? remaining.ToString("0.0") + "s" : "READY")}        {(s.Tier == 0 ? "QUIET" : s.Tier == 1 ? "ALERT" : "DANGER")} · {s.Echo}";
            echoFill.rectTransform.anchorMax = new Vector2(s.Echo / 100f, 1);
            echoFill.color = s.Tier == 2 ? new Color(1, .25f, .2f) : s.Tier == 1 ? new Color(1, .65f, .15f) : new Color(.2f, .8f, .85f);
            cooldownFill.rectTransform.anchorMax = new Vector2(1 - remaining / 4, 1);
            notice.text = Time.time < G.MessageUntil ? G.Message : "";
            var near = G.Nearest(); prompt.text = near ? near.Prompt : G.IsRiver(G.Player.transform.position) ? $"ICE  /  {Mathf.Max(0, G.IceUntil - Time.time):0.0}s" : "";
            endPanel.SetActive(s.Finished || G.Paused);
            if (s.Won) ending.text = $"<color=#EAB66A>THE ECHO RETURNS</color>\n\nYou escaped Helheim in {G.Elapsed()}.\n\n<size=22>R  /  Return to start screen</size>";
            else if (s.Health == 0) ending.text = "THE SILENCE TAKES YOU\n\n<size=24>Ring with purpose. Move before the strike.</size>\n\n<size=22>R  /  Try again</size>";
            else if (G.Paused) ending.text = "BETWEEN TWO WORLDS\n\n<size=22>WASD Move   |   Mouse Aim   |   Left click Strike\nRight click Ring   |   1 / 2 / 3 Select bell   |   E Interact\n\nResonance reveals runes and interrupts attacks.\nFrost freezes wet spirits. Strike frozen spirits to shatter.\nFire marks spirits. Strike a mark for a small explosion.\nEvery ring adds echo and attracts nearby spirits.\n\nEsc / Resume     R / Restart from the beginning</size>";
        }
    }
}

