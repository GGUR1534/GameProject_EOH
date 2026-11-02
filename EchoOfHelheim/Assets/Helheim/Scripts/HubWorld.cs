using UnityEngine;
using TMPro;

namespace Helheim
{
    public sealed class HubWorld : MonoBehaviour
    {
        public Transform Sanctuary, Ruins, Channel, Embers;
        public TextMeshProUGUI RegionLabel;
        public RectTransform MapMarker;
        public GameObject MapPanel;
        public string Region(Vector3 p)
        {
            if (new Vector2(p.x, p.z).magnitude < 13) return "SANCTUARY / SAFE HAVEN";
            float angle = Mathf.Repeat(Mathf.Atan2(p.x, p.z) * Mathf.Rad2Deg, 360);
            return angle < 60 || angle >= 300 ? "FORGOTTEN RUINS" : angle < 180 ? "FROZEN CHANNEL" : "EMBER WILDS";
        }
        void Update()
        {
            var g=HelheimGame.Instance;
            if (!g) return;
            if (RegionLabel) RegionLabel.text = Region(g.Player.transform.position);
            if (MapMarker) MapMarker.anchoredPosition = new Vector2(g.Player.transform.position.x,g.Player.transform.position.z)*(100f/36);
            if (MapPanel) MapPanel.SetActive(g.Started&&!g.Paused&&!g.State.Finished);
        }
    }
}
