using UnityEngine;
using UnityEngine.InputSystem;

namespace Helheim
{
    public sealed class Wanderer : MonoBehaviour
    {
        public float Speed = 5f;
        public float AttackRange = 2.3f;
        public Transform Body, Blade;
        CharacterController controller;
        float attackAt, invulnerableUntil, swingUntil;
        public bool Invulnerable => Time.time < invulnerableUntil;
        public float HurtRemaining => Mathf.Max(0, invulnerableUntil - Time.time);
        Vector3 safe, facing = Vector3.forward;
        HelheimGame G => HelheimGame.Instance;
        void Awake() { controller = GetComponent<CharacterController>(); safe = transform.position; }
        void Update()
        {
            if (!G.Running) return;
            var kb = Keyboard.current; var mouse = Mouse.current;
            Vector3 move = Vector3.zero;
            if (kb != null)
            {
                move.x = (kb.dKey.isPressed ? 1 : 0) - (kb.aKey.isPressed ? 1 : 0);
                move.z = (kb.wKey.isPressed ? 1 : 0) - (kb.sKey.isPressed ? 1 : 0);
            }
            controller.Move((move.normalized * Speed + Vector3.down * 3) * Time.deltaTime);
            if (mouse != null)
            {
                var plane = new Plane(Vector3.up, Vector3.up);
                var ray = PixelWorldInput.Instance ? PixelWorldInput.Instance.PointerRay(mouse.position.ReadValue()) : G.View.ScreenPointToRay(mouse.position.ReadValue());
                if (plane.Raycast(ray, out float hit))
                { Vector3 direction = ray.GetPoint(hit) - transform.position; direction.y = 0; if (direction.sqrMagnitude > .1f) facing = direction.normalized; }
                if (mouse.leftButton.wasPressedThisFrame) Attack();
                if (mouse.rightButton.wasPressedThisFrame) G.Ring();
            }
            if (Body) Body.rotation = Quaternion.LookRotation(facing);
            if (Blade) Blade.localRotation = Quaternion.Euler(0, Time.time < swingUntil ? -65 + 150 * (1 - (swingUntil - Time.time) / .22f) : 30, 0);
            if (G.IsRiver(transform.position) && !G.IsIceSafe(transform.position))
            {
                Teleport(safe);
                Hurt(); G.Say("The channel returns you to the bank. Freeze the marked crossing first.");
            }
            else if (G.IsSafeBank(transform.position)) safe = transform.position;
            if (transform.position.y < -3) Teleport(safe);
        }
        public void Teleport(Vector3 p) { controller.enabled = false; transform.position = p; controller.enabled = true; }
        public void Attack()
        {
            if (!G.Running || Time.time < attackAt) return;
            attackAt = Time.time + .5f; swingUntil = Time.time + .22f;
            G.Tone(220);
            foreach (var enemy in G.Enemies.ToArray())
            {
                if (!enemy) continue;
                Vector3 d = enemy.transform.position - transform.position; d.y = 0;
                if (d.magnitude <= AttackRange && (d.magnitude < .7f || Vector3.Dot(facing, d.normalized) > .25f) && WorldObstacles.Clear(transform.position, enemy.transform.position)) enemy.Hit();
            }
        }
        public void Hurt()
        {
            if (!G.Running || Time.time < invulnerableUntil) return;
            invulnerableUntil = Time.time + 1.3f; G.State.Hurt(); G.Pulse(transform.position, G.Red, 1.4f, .3f); G.Tone(110);
        }
    }

}
