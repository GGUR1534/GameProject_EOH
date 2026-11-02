using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;

namespace Helheim
{
    public static class CircularWorldAuthoring
    {
        public const string Path = "Assets/Helheim/Scenes/SanctuaryRing.unity";
        const string Art = "Assets/Helheim/Art/RingWorld/";
        static Transform Group(string name, Transform parent, Vector3 position, float angle = 0)
        {
            var t = new GameObject(name).transform; t.SetParent(parent, false); t.localPosition = position; t.localRotation = Quaternion.Euler(0,angle,0); return t;
        }
        static Material Mat(string name, Color color)
        {
            string path = Art + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); m.color = color; AssetDatabase.CreateAsset(m,path); }
            return m;
        }
        static Vector3 Radial(float degrees, float radius) => Quaternion.Euler(0,degrees,0) * Vector3.forward * radius;
        static void Place(Transform t, Transform parent, Vector3 local, float angle = 0)
        { t.SetParent(parent,true); t.localPosition=local; t.localRotation=Quaternion.Euler(0,angle,0); PrefabUtility.RecordPrefabInstancePropertyModifications(t); }
        static void Sector(string name, Transform root, float inner, float outer, float start, float end, Material mat, float y)
        {
            const int segments=40; var verts=new Vector3[(segments+1)*2]; var uv=new Vector2[verts.Length]; var triangles=new int[segments*6];
            for(int i=0;i<=segments;i++)
            { float a=Mathf.Lerp(start,end,i/(float)segments); verts[i*2]=Radial(a,inner); verts[i*2+1]=Radial(a,outer); uv[i*2]=new Vector2(i/(float)segments,0); uv[i*2+1]=new Vector2(i/(float)segments,1); }
            for(int i=0;i<segments;i++) { int v=i*2, k=i*6; triangles[k]=v; triangles[k+1]=v+1; triangles[k+2]=v+2; triangles[k+3]=v+2; triangles[k+4]=v+1; triangles[k+5]=v+3; }
            var mesh=new Mesh {name=name,vertices=verts,triangles=triangles,uv=uv}; mesh.RecalculateNormals();
            AssetDatabase.CreateAsset(mesh,Art+name+".asset");
            var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer)); go.transform.SetParent(root,false); go.transform.localPosition=Vector3.up*y;
            go.GetComponent<MeshFilter>().sharedMesh=mesh; go.GetComponent<MeshRenderer>().sharedMaterial=mat;
        }
        [MenuItem("Helheim/Create sanctuary ring graybox")]
        public static void Create()
        {
            if(Application.isPlaying) throw new InvalidOperationException("Stop Play first.");
            if(File.Exists(Path)) throw new InvalidOperationException("Ring scene already exists. Open and edit it; do not overwrite.");
            var source=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if(source.path!="Assets/Helheim/Scenes/Helheim.unity" || source.isDirty) throw new InvalidOperationException("Open the saved original Helheim scene first.");
            Directory.CreateDirectory(Art); EditorSceneManager.SaveScene(source,Path,true); var scene=EditorSceneManager.OpenScene(Path);
            var g=UnityEngine.Object.FindFirstObjectByType<HelheimGame>();
            var root=Group("World - Sanctuary and three regions",null,Vector3.zero);
            var hub=root.gameObject.AddComponent<HubWorld>(); g.Hub=hub;
            hub.Sanctuary=Group("00 Sanctuary - tutorial safe zone",root,Vector3.zero);
            hub.Ruins=Group("01 Forgotten ruins - resonance",root,Radial(0,14));
            hub.Channel=Group("02 Frozen channel - frost",root,Radial(120,14),120);
            hub.Embers=Group("03 Ember wilds - fire",root,Radial(240,14),240);
            var stone=Mat("Sanctuary slate",new Color(.16f,.15f,.12f));
            var ruins=Mat("Moss ruins",new Color(.10f,.17f,.13f));
            var waterbank=Mat("Cold shale",new Color(.08f,.15f,.19f));
            var ember=Mat("Ash soil",new Color(.19f,.11f,.10f));
            var wall=Mat("Boundary charcoal",new Color(.045f,.055f,.055f));
            var copper=Mat("Old brass",new Color(.43f,.30f,.14f));
            var foundation=WorldBuilder.Shape("Circular collision foundation",PrimitiveType.Cylinder,new Vector3(0,-.3f,0),new Vector3(72,.3f,72),stone,root);
            foundation.AddComponent<BoxCollider>().size=new Vector3(1,2,1);
            Sector("Ruins sector",root,12,36,-60,60,ruins,.015f);
            Sector("Channel sector",root,12,36,60,180,waterbank,.015f);
            Sector("Ember sector",root,12,36,180,300,ember,.015f);
            // Outer and inner walls define a circular hub-and-three-sector topology.
            for(int a=0;a<360;a+=6)
            {
                var outer=WorldBuilder.Shape("Outer boundary",PrimitiveType.Cube,Radial(a,36)+Vector3.up*.8f,new Vector3(3.85f,1.6f,.55f),wall,root,true); outer.transform.localRotation=Quaternion.Euler(0,a,0);
                float gap=Mathf.Abs(Mathf.DeltaAngle(a,Mathf.Round(a/120f)*120));
                if(gap>16)
                { var inner=WorldBuilder.Shape("Sanctuary wall",PrimitiveType.Cube,Radial(a,12)+Vector3.up*.8f,new Vector3(1.35f,1.6f,.55f),wall,root,true); inner.transform.localRotation=Quaternion.Euler(0,a,0); }
            }
            foreach(int a in new[]{60,180,300})
            { var divider=WorldBuilder.Shape("Region divider",PrimitiveType.Cube,Radial(a,24)+Vector3.up*.8f,new Vector3(.55f,1.6f,24),wall,root,true); divider.transform.localRotation=Quaternion.Euler(0,a,0); }
            // Keep the saved gameplay detection objects and move them with their visual parents.
            var wet=g.WetArea.transform.parent; Place(wet,hub.Channel,new Vector3(-4,.12f,4));
            var river=g.RiverArea.transform.parent; Place(river,hub.Channel,new Vector3(0,.13f,10)); river.localScale=new Vector3(52,.12f,6);
            river.GetComponent<Renderer>().enabled=false;
            g.FrostCastArea.size=new Vector3(12f/52,1,3);
            g.Ice.localScale=new Vector3(4.3f/52,1,6.2f/6); g.Ice.localPosition=new Vector3(0,.75f,0);
            WaterBand(root,g.Water);
            Place(g.Gate,hub.Channel,new Vector3(0,1.3f,-2)); g.Gate.localScale=new Vector3(7.3f,2.6f,.55f);
            Place(g.Portal,hub.Sanctuary,new Vector3(0,1.9f,-4));
            var fire=g.FirePuzzle; Place(fire.transform,hub.Embers,Vector3.zero);
            Place(fire.Vines.transform,hub.Embers,new Vector3(0,1,-2)); fire.Vines.transform.localScale=new Vector3(.41f,1,1);
            for(int i=0;i<2;i++) Place(fire.Braziers[i],hub.Embers,new Vector3(i==0?-6:6,.6f,9));
            Place(fire.Status.transform,hub.Embers,new Vector3(0,.25f,12)); fire.Status.transform.rotation=Quaternion.Euler(55,0,0);
            var relics=UnityEngine.Object.FindObjectsByType<Relic>(FindObjectsInactive.Include,FindObjectsSortMode.None);
            int soul=0, shrine=0;
            foreach(var r in relics.OrderBy(r=>r.transform.position.z).ThenBy(r=>r.transform.position.x))
            {
                Transform zone=hub.Sanctuary; Vector3 p=Vector3.zero;
                switch(r.Kind)
                {
                    case RelicKind.Soul:
                        zone=soul<3?hub.Ruins:hub.Channel; int n=soul++%3;
                        p=new Vector3(n==0?-5:n==1?5:0,.8f,zone==hub.Ruins?2+n*4:16+n); break;
                    case RelicKind.Rune: zone=hub.Ruins; p=new Vector3(r.Index==0?-3:3,.8f,r.Index==0?6:8); break;
                    case RelicKind.Upgrade: p=new Vector3(-4,.8f,3); break;
                    case RelicKind.FireUpgrade: p=new Vector3(4,.8f,3); break;
                    case RelicKind.Key: zone=hub.Channel; p=new Vector3(0,1,17); break;
                    case RelicKind.FinalKey: zone=hub.Embers; p=new Vector3(0,1,17); break;
                    case RelicKind.Portal: p=new Vector3(0,.8f,-.8f); break;
                    case RelicKind.Purify: zone=shrine==0?hub.Sanctuary:shrine==1?hub.Channel:hub.Embers; p=new Vector3(shrine==0?-6:7,.8f,shrine++==0?-3:4); break;
                }
                Place(r.transform,zone,p);
                if(r.Label) r.Label.transform.rotation=Quaternion.Euler(55,0,0);
            }
            var patrols=new[]{WorldBuilder.Area("Ruins patrol",hub.Ruins,new Vector3(0,1,12),new Vector3(17,3,15)),WorldBuilder.Area("Channel patrol",hub.Channel,new Vector3(0,1,4),new Vector3(17,3,5)),WorldBuilder.Area("Ember patrol",hub.Embers,new Vector3(0,1,12),new Vector3(17,3,15))};
            int[] counts={0,0,0};
            foreach(var e in UnityEngine.Object.FindObjectsByType<Wraith>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            {
                int z=e.MinZ<20?0:e.MinZ<35?1:2; int n=counts[z]++;
                Place(e.transform,z==0?hub.Ruins:z==1?hub.Channel:hub.Embers,new Vector3(n%2==0?-6:6,1,z==1?4:12+n*3));
                e.PatrolArea=patrols[z]; PrefabUtility.RecordPrefabInstancePropertyModifications(e);
            }
            // Everything still under the old environment is obsolete geometry in the copied scene only.
            var old=scene.GetRootGameObjects().FirstOrDefault(x=>x.name=="Environment"); if(old) UnityEngine.Object.DestroyImmediate(old);
            var oldAreas=scene.GetRootGameObjects().FirstOrDefault(x=>x.name=="Gameplay Areas"); if(oldAreas) UnityEngine.Object.DestroyImmediate(oldAreas);
            g.Player.transform.position=new Vector3(0,1,5);
            g.View.transform.position=new Vector3(0,22,-9); g.View.orthographicSize=12;
            g.View.GetComponent<FollowCamera>().FollowHorizontal=true;
            WorldBuilder.Label("SANCTUARY",new Vector3(0,.25f,7),3,hub.Sanctuary);
            WorldBuilder.Label("WASD / MOVE     E / INTERACT",new Vector3(0,.25f,9),1.7f,hub.Sanctuary);
            WorldBuilder.Label("1 + RMB / RESONANCE     LMB / STRIKE",new Vector3(0,.25f,11),1.6f,hub.Sanctuary);
            foreach(var zone in new[]{hub.Ruins,hub.Channel,hub.Embers})
            {
                string title=zone==hub.Ruins?"I / FORGOTTEN RUINS":zone==hub.Channel?"II / FROZEN CHANNEL":"III / EMBER WILDS";
                var label=WorldBuilder.Label(title,new Vector3(0,.25f,1),2.4f,zone); label.transform.rotation=Quaternion.Euler(55,0,0);
                for(int i=0;i<4;i++)
                {
                    WorldBuilder.Shape("Route marker",PrimitiveType.Cube,new Vector3(0,.06f,3+i*4),new Vector3(.5f,.08f,.7f),copper,zone);
                    foreach(int side in new[]{-1,1})
                        WorldBuilder.Shape("Landmark block",PrimitiveType.Cube,new Vector3(side*(8+i),.6f,5+i*4),new Vector3(.8f,1.2f,.8f),wall,zone);
                }
            }
            WorldBuilder.Label("2 + RMB / ICE CROSSING",new Vector3(0,.25f,6),2,hub.Channel).transform.rotation=Quaternion.Euler(55,0,0);
            Theme(g,hub);
            EditorUtility.SetDirty(g); EditorUtility.SetDirty(g.View); EditorUtility.SetDirty(g.View.GetComponent<FollowCamera>());
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Path,true),new EditorBuildSettingsScene("Assets/Helheim/Scenes/Helheim.unity",false)};
            AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            Selection.activeGameObject=root.gameObject;
            if(SceneView.lastActiveSceneView) SceneView.lastActiveSceneView.LookAt(Vector3.zero,Quaternion.Euler(70,0,0),50);
        }
        static void Theme(HelheimGame g,HubWorld hub)
        {
            var hud=UnityEngine.Object.FindFirstObjectByType<HelheimHUD>();
            foreach(var img in hud.GetComponentsInChildren<UnityEngine.UI.Image>(true))
            {
                if(img==hud.echoFill || img==hud.cooldownFill) continue;
                img.color=new Color(.025f,.035f,.03f,.97f);
                if(img.name!="Header" && img.name!="Footer") continue;
                var border=new GameObject("Worn brass edge",typeof(RectTransform),typeof(UnityEngine.UI.Image)); border.transform.SetParent(img.transform,false);
                var rect=border.GetComponent<RectTransform>(); rect.anchorMin=new Vector2(0,img.name=="Header"?0:1); rect.anchorMax=new Vector2(1,img.name=="Header"?0:1); rect.sizeDelta=new Vector2(0,2); rect.anchoredPosition=Vector2.zero;
                border.GetComponent<UnityEngine.UI.Image>().color=new Color(.48f,.36f,.20f); border.GetComponent<UnityEngine.UI.Image>().raycastTarget=false;
            }
            hub.RegionLabel=UnityEngine.Object.Instantiate(hud.stats,hud.stats.transform.parent); hub.RegionLabel.name="Current region";
            hub.RegionLabel.rectTransform.anchoredPosition=new Vector2(610,-20); hub.RegionLabel.rectTransform.sizeDelta=new Vector2(500,30); hub.RegionLabel.fontSize=18; hub.RegionLabel.color=new Color(.76f,.64f,.4f); hub.RegionLabel.text="SANCTUARY / SAFE HAVEN";
            hud.startText.text=HelheimHUD.Welcome.Replace("A bell to guide you home","A sanctuary amid three broken lands");
            var rt=new RenderTexture(640,360,24,RenderTextureFormat.ARGB32); rt.name="Pixel world 640x360"; rt.filterMode=FilterMode.Point; rt.antiAliasing=1; AssetDatabase.CreateAsset(rt,Art+"PixelWorld.renderTexture");
            g.View.targetTexture=rt;
            var view=new GameObject("Pixel world presentation",typeof(RectTransform),typeof(UnityEngine.UI.RawImage),typeof(UnityEngine.UI.AspectRatioFitter)); view.transform.SetParent(hud.transform,false); view.transform.SetAsFirstSibling();
            var r=view.GetComponent<RectTransform>(); r.anchorMin=Vector2.zero; r.anchorMax=Vector2.one; r.offsetMin=r.offsetMax=Vector2.zero;
            var raw=view.GetComponent<UnityEngine.UI.RawImage>(); raw.texture=rt; raw.raycastTarget=false;
            var aspect=view.GetComponent<UnityEngine.UI.AspectRatioFitter>(); aspect.aspectMode=UnityEngine.UI.AspectRatioFitter.AspectMode.FitInParent; aspect.aspectRatio=16f/9;
            var presentation=view.AddComponent<PixelWorldInput>(); presentation.Camera=g.View; presentation.Rect=r;
            RenderSettings.fog=false; RenderSettings.fogColor=new Color(.025f,.035f,.04f); RenderSettings.ambientLight=new Color(.5f,.53f,.48f);
        }
        static void WaterBand(Transform root,Material material)
        {
            const int count=60; var vertices=new Vector3[(count+1)*2]; var triangles=new int[count*6];
            for(int i=0;i<=count;i++)
            {
                float a=-60+i*2; float cosine=Mathf.Cos(a*Mathf.Deg2Rad);
                vertices[2*i]=Radial(120+a,Mathf.Min(36,21/cosine));
                vertices[2*i+1]=Radial(120+a,Mathf.Min(36,27/cosine));
                if(i==count) continue;
                int v=i*2,k=i*6; triangles[k]=v;triangles[k+1]=v+1;triangles[k+2]=v+2;triangles[k+3]=v+2;triangles[k+4]=v+1;triangles[k+5]=v+3;
            }
            var mesh=new Mesh{name="Channel water",vertices=vertices,triangles=triangles}; mesh.RecalculateNormals(); AssetDatabase.CreateAsset(mesh,Art+"ChannelWater.asset");
            var go=new GameObject("Channel water - matches river bounds",typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(root,false);go.transform.localPosition=Vector3.up*.11f;
            go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<MeshRenderer>().sharedMaterial=material;
        }
    }
}
