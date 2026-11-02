using UnityEngine;
using TMPro;

namespace Helheim
{
    public sealed class Wraith : MonoBehaviour
    {
        public bool Hunter;
        public Renderer Body;
        public TextMeshPro Label;
        public int Health = 3;
        public float MinZ, MaxZ;
        [Tooltip("Optional scene patrol boundary. Takes precedence over MinZ / MaxZ.")]
        public BoxCollider PatrolArea;
        Vector3 home, heard;
        float investigateUntil, frozenUntil, slowUntil, stunUntil, windupUntil, attackReadyAt, patrolSeed, lastSeen;
        bool winding, chasing;
        public float FireDuration = 8, BlastRadius = 2.5f;
        float fireUntil;
        public bool FireMarked => Time.time < fireUntil;
        [Min(.1f)] public float AttackRadius = 1.85f;
        [Min(.1f)] public float WindupDuration = .85f;
        public bool Winding => winding;
        public float WindupProgress => winding ? Mathf.Clamp01(1 - (windupUntil - Time.time) / WindupDuration) : 0;
        HelheimGame G => HelheimGame.Instance;
        void Start() { home = transform.position; patrolSeed = home.x * 1.7f; G.Enemies.Add(this); }
        public void Hear(Vector3 p, float duration)
        {
            heard = p; investigateUntil = Time.time + duration;
            G.Pulse(transform.position, G.Red, .8f, .3f);
        }
        public void ReceiveBell(bool frost)
            => ReceiveBell(frost ? BellElement.Frost : BellElement.Resonance);
        public void ReceiveBell(BellElement element)
        {
            if (element == BellElement.Fire)
            { fireUntil = Time.time + FireDuration; frozenUntil = slowUntil = 0; }
            else if (element == BellElement.Frost)
            {
                fireUntil = 0;
                slowUntil = Time.time + 5;
                if (G.IsWet(transform.position)) { frozenUntil = Time.time + 3.5f; winding = false; }
            }
            else { stunUntil = Time.time + (Hunter ? .45f : 1.2f); winding = false; }
        }
        public void Hit()
        {
            if (Health <= 0) return;
            if (FireMarked)
            {
                fireUntil = 0;
                G.Pulse(transform.position, G.Red, BlastRadius, .4f); G.Tone(165);
                G.Say("EMBER BURST / Mark consumed. Nearby spirits take damage.", 2);
                foreach (var other in G.Enemies.ToArray())
                    if (other && other != this && Vector3.Distance(transform.position, other.transform.position) <= BlastRadius && WorldObstacles.Clear(transform.position, other.transform.position))
                        other.TakeDamage(1);
                TakeDamage(2);
                return;
            }
            bool shatter = Time.time < frozenUntil;
            Health -= shatter ? 3 : 1;
            frozenUntil = 0; stunUntil = Time.time + .25f; winding = false;
            G.Pulse(transform.position, shatter ? G.Cyan : G.White, shatter ? 2 : .7f, .3f);
            if (shatter) { G.Say("SHATTER  /  Frozen spirits break under your blade.", 2); G.Tone(990); }
            TakeDamage(0);
        }
        void TakeDamage(int damage)
        {
            Health -= damage; stunUntil = Time.time + .25f; winding = false;
            if (Health <= 0)
            {
                G.State.CollectSoul(); G.Tone(770); G.Enemies.Remove(this); Destroy(gameObject);
            }
        }
        void Update()
        {
            if (!G.Running) return;
            float now = Time.time;
            bool frozen = now < frozenUntil, stunned = now < stunUntil, slowed = now < slowUntil;
            Vector3 player = G.Player.transform.position;
            Vector3 delta = player - transform.position; delta.y = 0;
            bool sameBank = G.SameBank(transform.position, player);
            bool unobstructed = WorldObstacles.Clear(transform.position, player);
            bool sight = delta.magnitude < (Hunter ? 6.5f : 5) && sameBank && unobstructed;
            if (sight) { chasing = true; lastSeen = now; heard = player; }
            else if (now - lastSeen > 2.5f) chasing = false;
            Body.sharedMaterial = frozen ? G.Cyan : winding || FireMarked ? G.Red : Hunter ? G.Gold : G.White;
            Label.text = frozen ? "FROZEN" : winding ? "! STRIKE !" : FireMarked ? "* FIRE *" : stunned ? "STAGGER" : slowed ? "FROST" : G.IsWet(transform.position) ? "WET" : chasing ? "HUNT" : now < investigateUntil ? "? ECHO" : "";
            Label.transform.rotation = G.View.transform.rotation;
            if (frozen || stunned) return;
            if (winding)
            {
                if (now >= windupUntil)
                { winding = false; attackReadyAt = now + 1.4f; if (sameBank && unobstructed && delta.magnitude < AttackRadius) G.Player.Hurt(); G.Pulse(transform.position, G.Red, AttackRadius, .22f); }
                return;
            }
            if (sight && delta.magnitude < 1.6f)
            { if (now > attackReadyAt) { winding = true; windupUntil = now + WindupDuration; } return; }
            Vector3 target = chasing || now < investigateUntil ? heard : home + new Vector3(Mathf.Sin(now * .3f + patrolSeed) * 2, 0, Mathf.Cos(now * .25f + patrolSeed) * 1.5f);
            if (PatrolArea)
            {
                var local = PatrolArea.transform.InverseTransformPoint(target) - PatrolArea.center;
                local.x = Mathf.Clamp(local.x, -PatrolArea.size.x * .5f, PatrolArea.size.x * .5f);
                local.z = Mathf.Clamp(local.z, -PatrolArea.size.z * .5f, PatrolArea.size.z * .5f);
                target = PatrolArea.transform.TransformPoint(local + PatrolArea.center);
            }
            else { target.x = Mathf.Clamp(target.x, -7.8f, 7.8f); target.z = Mathf.Clamp(target.z, MinZ, MaxZ); }
            target.y = transform.position.y;
            float speed = (Hunter ? 2.9f : 2.1f) * (slowed ? .4f : 1);
            transform.position = WorldObstacles.Move(transform.position, Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime), .35f);
        }
        void OnDestroy() { if (HelheimGame.Instance) HelheimGame.Instance.Enemies.Remove(this); }
    }
}
