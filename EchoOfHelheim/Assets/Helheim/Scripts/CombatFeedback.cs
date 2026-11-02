using UnityEngine;
using TMPro;

namespace Helheim
{
    // All renderers and labels are authored in the scene/prefab, never spawned here.
    public sealed class CombatFeedback : MonoBehaviour
    {
        public Wraith Enemy;
        public Wanderer Player;
        public LineRenderer Range, Charge;
        public TextMeshPro Caption;
        int maximumHealth;
        void Start() { maximumHealth = Enemy ? Enemy.Health : 5; }
        void LateUpdate()
        {
            var g = HelheimGame.Instance;
            if (!g || !Caption || !Range || !Charge) return;
            Caption.transform.rotation = g.View.transform.rotation;
            bool active = !g.State.Finished;
            if (Enemy)
            {
                Caption.text = $"HP {Mathf.Max(0, Enemy.Health)} / {maximumHealth}";
                bool attack = active && Enemy.Winding;
                Range.enabled = Charge.enabled = attack;
                SetCircle(Range, Enemy.AttackRadius);
                SetCircle(Charge, Enemy.AttackRadius * Mathf.Lerp(.08f, 1, Enemy.WindupProgress));
            }
            else if (Player)
            {
                bool hurt = active && Player.Invulnerable;
                Range.enabled = hurt; Charge.enabled = false;
                Range.sharedMaterial = Player.HurtRemaining > 1.05f ? g.Red : g.Cyan;
                SetCircle(Range, .65f + .08f * Mathf.Sin(Time.time * 12));
                Caption.text = hurt ? (Player.HurtRemaining > 1.05f ? "HIT" : $"GUARD {Player.HurtRemaining:0.0}s") : "";
            }
        }
        void SetCircle(LineRenderer line, float radius)
        {
            // Height is world-space so the marker remains on the ground as the controller settles.
            line.transform.position = new Vector3(transform.position.x, .24f, transform.position.z);
            line.transform.localScale = new Vector3(radius, 1, radius);
        }
    }
}
