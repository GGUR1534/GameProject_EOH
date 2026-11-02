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
    public sealed class RingWorldChecks : MonoBehaviour
    {
        readonly List<string> results=new List<string>(); int failures;
        Keyboard original,keyboard;
        void Check(bool ok,string name) { results.Add((ok?"PASS ":"FAIL ")+name); if(!ok) failures++; }
        IEnumerator Select(Key key) { InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));yield return null;yield return null;InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return null; }
        IEnumerator Walk(Wanderer p,Vector3 target,float seconds)
        {
            float end=Time.time+seconds; var controller=p.GetComponent<CharacterController>();
            while(Time.time<end) { var d=target-p.transform.position;d.y=0;if(d.magnitude<.3f)break;controller.Move((d.normalized*5+Vector3.down*3)*Time.deltaTime);yield return null; }
        }
        void Use(HelheimGame g,Relic r) { g.Player.Teleport(r.transform.position+Vector3.back*.6f);r.Interact(); }
        IEnumerator Ring(HelheimGame g,Vector3 p) { yield return new WaitForSeconds(Mathf.Max(0,g.State.BellReadyAt-Time.time)+.05f);g.Player.Teleport(p);g.Ring();yield return null; }
        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject); original=Keyboard.current;if(original!=null)InputSystem.DisableDevice(original);keyboard=InputSystem.AddDevice<Keyboard>("Ring world checks");
            var g=HelheimGame.Instance;var hub=g.Hub;g.BeginRun();foreach(var e in g.Enemies)e.enabled=false;
            yield return new WaitForSeconds(.2f);
            Check(g.Player.transform.position.y>.8f&&g.Player.transform.position.y<1.2f,"Flat foundation keeps player grounded in sanctuary");
            Check(g.Enemies.Count==7&&g.Relics.Count==16,"Saved enemies and relics survive new scene");
            Check(g.Enemies.All(e=>new Vector2(e.transform.position.x,e.transform.position.z).magnitude>13),"Sanctuary starts free of enemies");
            Check(Vector3.Distance(hub.Ruins.position,hub.Channel.position)>20&&Vector3.Distance(hub.Channel.position,hub.Embers.position)>20,"Three region entrances surround central hub");
            Check(PixelWorldInput.Instance&&g.View.targetTexture&&g.View.targetTexture.filterMode==FilterMode.Point,"Saved pixel presentation and pointer mapping are linked");
            g.Player.Teleport(new Vector3(0,1,10));yield return Walk(g.Player,new Vector3(0,1,17),2);
            Check(g.Player.transform.position.z>15,"Actual controller walks from sanctuary into ruins");
            g.Player.Teleport(hub.Channel.TransformPoint(new Vector3(0,1,-4)));yield return Walk(g.Player,hub.Channel.TransformPoint(new Vector3(0,1,1)),1.4f);
            Check(hub.Channel.InverseTransformPoint(g.Player.transform.position).z< -2.4f,"Frost seal blocks channel entrance before upgrade");
            g.Player.Teleport(hub.Embers.TransformPoint(new Vector3(0,1,-4)));yield return Walk(g.Player,hub.Embers.TransformPoint(new Vector3(0,1,1)),1.4f);
            Check(hub.Embers.InverseTransformPoint(g.Player.transform.position).z< -2.4f,"Vines block ember entrance before fire");
            foreach(var r in g.Relics.Where(r=>r.Kind==RelicKind.Soul&&r.transform.IsChildOf(hub.Ruins)).ToArray())Use(g,r);
            var runes=g.Relics.Where(r=>r.Kind==RelicKind.Rune).OrderBy(r=>r.Index).ToArray();
            yield return Ring(g,(runes[0].transform.position+runes[1].transform.position)*.5f);Use(g,runes[0]);Use(g,runes[1]);
            Check(g.RuneSolved&&g.State.Keys==1&&g.State.Souls==3,"Ruins provide guaranteed first upgrade resources");
            Use(g,g.Relics.First(r=>r.Kind==RelicKind.Upgrade));yield return null;
            Check(g.State.FrostUnlocked&&!g.Gate.gameObject.activeSelf,"Sanctuary altar unlocks channel gate");
            g.Player.Teleport(hub.Channel.TransformPoint(new Vector3(0,1,-4)));yield return Walk(g.Player,hub.Channel.TransformPoint(new Vector3(0,1,2)),2);
            Check(hub.Channel.InverseTransformPoint(g.Player.transform.position).z>1,"Actual controller passes opened channel entrance");
            yield return Select(Key.Digit2);
            yield return Ring(g,hub.Channel.TransformPoint(new Vector3(0,1,6)));
            Check(g.IsRiver(hub.Channel.TransformPoint(new Vector3(0,1,10)))&&g.IsIceSafe(hub.Channel.TransformPoint(new Vector3(0,1,10))),"Rotated water and ice detection match crossing");
            yield return Walk(g.Player,hub.Channel.TransformPoint(new Vector3(0,1,15)),3);
            Check(hub.Channel.InverseTransformPoint(g.Player.transform.position).z>14,"Actual controller crosses rotated ice bridge");
            Use(g,g.Relics.First(r=>r.Kind==RelicKind.Key));
            foreach(var r in g.Relics.Where(r=>r.Kind==RelicKind.Soul&&!r.Used).ToArray())Use(g,r);
            Use(g,g.Relics.First(r=>r.Kind==RelicKind.FireUpgrade));
            Check(g.State.FireUnlocked&&g.State.Keys==2,"Far-bank rewards unlock fire at sanctuary");
            yield return Select(Key.Digit3);yield return Ring(g,hub.Embers.TransformPoint(new Vector3(0,1,-4)));
            yield return Walk(g.Player,hub.Embers.TransformPoint(new Vector3(0,1,2)),2);
            Check(g.FirePuzzle.Burned&&hub.Embers.InverseTransformPoint(g.Player.transform.position).z>1,"Fire burns rotated vines and controller enters ember region");
            foreach(var b in g.FirePuzzle.Braziers)yield return Ring(g,b.position+Vector3.back);
            Use(g,g.Relics.First(r=>r.Kind==RelicKind.FinalKey));
            Check(g.FirePuzzle.Solved&&g.State.Keys==3,"Both braziers unlock final regional shard");
            Use(g,g.Relics.First(r=>r.Kind==RelicKind.Portal));g.Player.Teleport(g.Portal.position);yield return null;yield return null;
            Check(g.State.Won,"Three regional shards enable sanctuary escape");
            g.Restart();yield return new WaitForSecondsRealtime(.5f);g=HelheimGame.Instance;
            Check(g.Hub&&!g.Started&&g.State.Keys==0&&!g.FirePuzzle.Burned,"Restart reloads new ring scene with clean progression");
            Directory.CreateDirectory("../Artifacts");File.WriteAllLines("../Artifacts/ring-world-checks.txt",results);
            if(failures>0)Debug.LogError("Ring world checks: "+failures+" failures");else Debug.Log("Ring world checks: "+results.Count+" passed");Destroy(gameObject);
        }
        void OnDestroy(){if(keyboard!=null&&keyboard.added)InputSystem.RemoveDevice(keyboard);if(original!=null&&original.added)InputSystem.EnableDevice(original);}
    }
}
#endif
