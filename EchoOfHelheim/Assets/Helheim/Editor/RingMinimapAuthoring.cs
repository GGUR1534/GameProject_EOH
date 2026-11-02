using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace Helheim
{
    public static class RingMinimapAuthoring
    {
        public static void Apply()
        {
            var hub=Object.FindFirstObjectByType<HubWorld>(); var hud=Object.FindFirstObjectByType<HelheimHUD>();
            if(hub.MapPanel) return;
            const int size=128; var texture=new Texture2D(size,size,TextureFormat.RGBA32,false);texture.name="Three regions map";texture.filterMode=FilterMode.Point;
            var brass=new Color(.55f,.4f,.22f);var background=new Color(.02f,.03f,.025f,.95f);
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                float px=x-63.5f,py=y-63.5f,r=Mathf.Sqrt(px*px+py*py);float a=Mathf.Repeat(Mathf.Atan2(px,py)*Mathf.Rad2Deg,360);
                Color c=background;
                if(r<62)c=r<20?new Color(.45f,.33f,.16f):a<60||a>=300?new Color(.13f,.29f,.19f):a<180?new Color(.12f,.25f,.32f):new Color(.30f,.14f,.14f);
                if(Mathf.Abs(r-62)<1||Mathf.Abs(r-20)<.8f)c=brass;
                if(r>20&&r<62&&(Mathf.Abs(a-60)<1||Mathf.Abs(a-180)<1||Mathf.Abs(a-300)<1))c=brass;
                texture.SetPixel(x,y,c);
            }
            texture.Apply();AssetDatabase.CreateAsset(texture,"Assets/Helheim/Art/RingWorld/Minimap.asset");
            var panel=new GameObject("Region minimap",typeof(RectTransform),typeof(UnityEngine.UI.RawImage));panel.transform.SetParent(hud.transform,false);
            var rect=panel.GetComponent<RectTransform>();rect.anchorMin=rect.anchorMax=new Vector2(1,1);rect.pivot=new Vector2(1,1);rect.sizeDelta=new Vector2(210,210);rect.anchoredPosition=new Vector2(-24,-160);
            var raw=panel.GetComponent<UnityEngine.UI.RawImage>();raw.texture=texture;raw.raycastTarget=false;
            var marker=new GameObject("Current position",typeof(RectTransform),typeof(UnityEngine.UI.Image));marker.transform.SetParent(panel.transform,false);
            var mr=marker.GetComponent<RectTransform>();mr.anchorMin=mr.anchorMax=new Vector2(.5f,.5f);mr.sizeDelta=new Vector2(6,6);
            marker.GetComponent<UnityEngine.UI.Image>().color=new Color(1,.82f,.4f);marker.GetComponent<UnityEngine.UI.Image>().raycastTarget=false;
            hub.MapMarker=mr;hub.MapPanel=panel;
            var label=Object.Instantiate(hud.stats,panel.transform);label.name="Map legend";label.text="N / RUINS\n<size=13>FIRE   ·   HUB   ·   FROST</size>";label.fontSize=16;label.alignment=TMPro.TextAlignmentOptions.Center;
            label.rectTransform.anchorMin=label.rectTransform.anchorMax=new Vector2(.5f,0);label.rectTransform.pivot=new Vector2(.5f,1);label.rectTransform.anchoredPosition=new Vector2(0,-3);label.rectTransform.sizeDelta=new Vector2(240,50);
            panel.SetActive(false);EditorUtility.SetDirty(hub);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(hub.gameObject.scene);EditorSceneManager.SaveScene(hub.gameObject.scene);
        }
    }
}
