using UnityEngine;
using TMPro;
namespace Helheim
{
    public static class HUDBuilder
    {
        static readonly Color Ink = new Color(.025f, .055f, .075f, .94f);
        static readonly Color Pale = new Color(.8f, .9f, .9f);
        public static HelheimHUD Build()
        {
            var root = new GameObject("Helheim HUD", typeof(RectTransform), typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
            var hud = root.AddComponent<HelheimHUD>();
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.GetComponent<UnityEngine.UI.CanvasScaler>(); scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1600, 900); scaler.matchWidthOrHeight = .5f;
            var top = Panel(root.transform, "Header", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -138), Vector2.zero);
            Text(top, "ECHO OF HELHEIM", 26, new Vector2(30, -18), new Vector2(550, 38), new Color(.94f, .68f, .32f));
            hud.stats = Text(top, "", 21, new Vector2(30, -62), new Vector2(700, 32), Pale);
            hud.objective = Text(top, "", 19, new Vector2(30, -102), new Vector2(1250, 30), Pale);
            Text(top, "ECHO  /  EVERY TOLL IS HEARD", 15, new Vector2(1120, -22), new Vector2(440, 25), Pale);
            var echoBg = Panel(top, "Echo bar", Vector2.up, Vector2.up, new Vector2(1120, -69), new Vector2(1560, -53));
            echoBg.GetComponent<UnityEngine.UI.Image>().color = new Color(.12f, .2f, .24f);
            hud.echoFill = Fill(echoBg, "Echo amount", new Color(.9f, .62f, .22f));
            var bottom = Panel(root.transform, "Footer", Vector2.zero, Vector2.right, Vector2.zero, new Vector2(0, 110));
            hud.bell = Text(bottom, "", 22, new Vector2(30, -14), new Vector2(1000, 35), Pale);
            Text(bottom, "WASD  Move     LMB  Strike     RMB  Ring     1 / 2 / 3  Bell     E  Interact     Esc  Pause", 17, new Vector2(30, -64), new Vector2(1500, 30), Pale);
            var cd = Panel(bottom, "Cooldown bar", Vector2.up, Vector2.up, new Vector2(1130, -47), new Vector2(1550, -30));
            hud.cooldownFill = Fill(cd, "Cooldown amount", new Color(.24f, .8f, .9f));
            hud.notice = Text(root.transform, "", 21, new Vector2(200, -155), new Vector2(1200, 70), Pale); hud.notice.alignment = TextAlignmentOptions.Center;
            hud.prompt = Text(root.transform, "", 23, Vector2.zero, new Vector2(1250, 65), new Color(1, .76f, .4f));
            hud.prompt.rectTransform.anchorMin = hud.prompt.rectTransform.anchorMax = new Vector2(.5f, 0); hud.prompt.rectTransform.pivot = new Vector2(.5f, 0); hud.prompt.rectTransform.anchoredPosition = new Vector2(0, 128); hud.prompt.alignment = TextAlignmentOptions.Center;
            hud.endPanel = Panel(root.transform, "Ending and pause", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            hud.ending = Text(hud.endPanel.transform, "", 34, Vector2.zero, new Vector2(1100, 350), Pale);
            hud.ending.rectTransform.anchorMin = hud.ending.rectTransform.anchorMax = new Vector2(.5f, .5f); hud.ending.rectTransform.pivot = new Vector2(.5f, .5f); hud.ending.rectTransform.anchoredPosition = Vector2.zero; hud.ending.alignment = TextAlignmentOptions.Center;
            hud.endPanel.SetActive(false);
            hud.stats.text = "VITALITY  5 / 5       SOULS  0       SHARDS  0 / 3       00:00";
            hud.objective.text = "01  /  Reveal the runes and awaken I, then II";
            hud.bell.text = "01  RESONANCE     /     READY        QUIET · 0";
            hud.echoFill.rectTransform.anchorMax = new Vector2(0, 1);
            hud.stats.name = "Status"; hud.objective.name = "Objective";
            hud.bell.name = "Bell status"; hud.notice.name = "Notification";
            hud.prompt.name = "Interaction prompt"; hud.ending.name = "Ending text";
            return hud;
        }
        static RectTransform Panel(Transform parent, string name, Vector2 min, Vector2 max, Vector2 lo, Vector2 hi)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image)); obj.transform.SetParent(parent, false);
            var r = obj.GetComponent<RectTransform>(); r.anchorMin = min; r.anchorMax = max; r.offsetMin = lo; r.offsetMax = hi;
            var image = obj.GetComponent<UnityEngine.UI.Image>(); image.color = Ink; image.raycastTarget = false; return r;
        }
        static UnityEngine.UI.Image Fill(Transform parent, string name, Color color)
        { var r = Panel(parent, name, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero); var img = r.GetComponent<UnityEngine.UI.Image>(); img.color = color; return img; }
        static TextMeshProUGUI Text(Transform parent, string text, float size, Vector2 p, Vector2 dimensions, Color color)
        {
            var obj = new GameObject("Text", typeof(RectTransform)); obj.transform.SetParent(parent, false);
            var label = obj.AddComponent<TextMeshProUGUI>(); label.font = WorldBuilder.Font; label.text = text; label.fontSize = size; label.color = color; label.raycastTarget = false;
            var r = label.rectTransform; r.anchorMin = r.anchorMax = Vector2.up; r.pivot = Vector2.up; r.anchoredPosition = p; r.sizeDelta = dimensions;
            return label;
        }
    }
}

