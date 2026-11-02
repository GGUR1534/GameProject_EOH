#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Helheim
{
    public sealed class CombatChecks : MonoBehaviour
    {
        readonly List<string> results = new List<string>();
        int failures;
        void Check(bool ok, string message) { results.Add((ok ? "PASS " : "FAIL ") + message); if (!ok) failures++; }
        IEnumerator Start()
        {
            var g = HelheimGame.Instance; g.BeginRun();
            foreach (var other in g.Enemies) other.enabled = false;
            var e = g.Enemies[0]; var f = e.GetComponent<CombatFeedback>();
            var p = g.Player; var pf = p.GetComponent<CombatFeedback>(); p.enabled = false;
            p.Teleport(e.transform.position + Vector3.back);
            e.enabled = true; yield return new WaitForSeconds(.12f);
            Check(e.Winding && f.Range.enabled && f.Charge.enabled, "AI windup displays both authored rings");
            Check(Mathf.Abs(f.Range.transform.localScale.x - e.AttackRadius) < .01f && f.Charge.transform.localScale.x < e.AttackRadius, "Fixed boundary matches damage radius; charge starts inside");
            float charge = f.Charge.transform.localScale.x;
            yield return new WaitForSeconds(.2f);
            Check(f.Charge.transform.localScale.x > charge, "Charge advances with actual windup time");
            p.Teleport(e.transform.position + Vector3.back * 3);
            yield return new WaitForSeconds(.6f);
            Check(g.State.Health == 5 && !f.Range.enabled, "Leaving telegraphed radius avoids real AI strike");
            yield return new WaitForSeconds(1.5f);
            p.Teleport(e.transform.position + Vector3.back);
            yield return new WaitForSeconds(.12f);
            e.ReceiveBell(BellElement.Resonance); yield return null; yield return null;
            Check(!e.Winding && !f.Range.enabled, "Resonance cancels attack and telegraph");
            yield return new WaitForSeconds(1.3f);
            yield return new WaitForSeconds(.9f);
            e.enabled = false;
            Check(g.State.Health == 4 && p.Invulnerable && pf.Range.enabled && pf.Caption.text.Length > 0, "Real strike damages player and shows guard feedback");
            p.Hurt(); Check(g.State.Health == 4, "Guard prevents repeated damage");
            yield return new WaitForSeconds(1.4f);
            Check(!p.Invulnerable && !pf.Range.enabled && pf.Caption.text == "", "Guard marker expires with invulnerability");
            int health = e.Health; e.Hit(); yield return null; yield return null;
            Check(f.Caption.text.Contains((health - 1).ToString()), "Enemy health caption updates after hit");
            p.Hurt(); Check(g.State.Health == 3, "Damage resumes after guard ends");
            Directory.CreateDirectory("../Artifacts"); File.WriteAllLines("../Artifacts/combat-checks.txt", results);
            if (failures > 0) Debug.LogError("Combat checks: " + failures + " failed"); else Debug.Log("Combat checks: " + results.Count + " passed");
            g.Restart();
        }
    }
}
#endif
