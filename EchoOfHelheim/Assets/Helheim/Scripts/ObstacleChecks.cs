#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Helheim
{
    public sealed class ObstacleChecks : MonoBehaviour
    {
        readonly List<string> results = new List<string>();
        int failures;
        void Check(bool ok, string text) { results.Add((ok ? "PASS " : "FAIL ") + text); if (!ok) failures++; }
        IEnumerator Start()
        {
            var g = HelheimGame.Instance; g.BeginRun();
            foreach (var enemy in g.Enemies) enemy.enabled = false;
            var e = g.Enemies.First(x => x.MinZ == 40 && !x.Hunter);
            var other = g.Enemies.First(x => x != e);
            g.Player.enabled = false;
            e.transform.position = new Vector3(0, 1, 46.8f);
            g.Player.Teleport(new Vector3(0, 1, 45.2f));
            Physics.SyncTransforms();
            Check(!WorldObstacles.Clear(e.transform.position, g.Player.transform.position), "Saved vine barrier blocks sight and melee ray");
            int hp = e.Health; g.Player.Attack();
            Check(e.Health == hp, "Actual player melee cannot hit through vines");
            e.Hear(g.Player.transform.position, 10); e.enabled = true;
            yield return new WaitForSeconds(2);
            Check(e.transform.position.z > 46.6f && !e.Winding && g.State.Health == 5, "Noise investigation stops at vines without seeing or striking through them");
            e.enabled = false;
            other.transform.position = new Vector3(0, 1, 45.2f); Physics.SyncTransforms();
            hp = other.Health; e.ReceiveBell(BellElement.Fire); e.Hit();
            Check(other.Health == hp, "Fire blast cannot damage through vine barrier");
            g.FirePuzzle.ReceiveFire(new Vector3(8,1,45), g.BellRadius); Physics.SyncTransforms();
            Check(WorldObstacles.Clear(e.transform.position, g.Player.transform.position), "Burning saved vines immediately opens line of sight");
            e.enabled = true;
            yield return new WaitForSeconds(1.5f);
            Check(g.State.Health < 5, "Enemy resumes real attacks after vines burn");
            e.enabled = false;
            Check(!WorldObstacles.Clear(new Vector3(0,1,18), new Vector3(0,1,20)), "Frost seal also blocks combat ray");
            Vector3 stopped = WorldObstacles.Move(new Vector3(0,1,18), new Vector3(0,1,20), .35f);
            Check(stopped.z < 18.5f, "Swept movement prevents crossing thin seal in a large step");
            Check(WorldObstacles.Clear(new Vector3(-4,1,25), new Vector3(-4,1,27)), "Wet trigger areas do not block combat");
            Directory.CreateDirectory("../Artifacts"); File.WriteAllLines("../Artifacts/obstacle-checks.txt", results);
            if (failures > 0) Debug.LogError("Obstacle checks: " + failures + " failed"); else Debug.Log("Obstacle checks: " + results.Count + " passed");
            g.Restart();
        }
    }
}
#endif
