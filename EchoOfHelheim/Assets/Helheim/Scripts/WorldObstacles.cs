using UnityEngine;

namespace Helheim
{
    public static class WorldObstacles
    {
        static bool Solid(Collider collider) => !collider.GetComponentInParent<Wanderer>() && !collider.GetComponentInParent<Wraith>();
        public static bool Clear(Vector3 from, Vector3 to)
        {
            Vector3 delta = to - from;
            foreach (var hit in Physics.RaycastAll(from, delta.normalized, delta.magnitude, ~0, QueryTriggerInteraction.Ignore))
                if (Solid(hit.collider)) return false;
            return true;
        }
        public static Vector3 Move(Vector3 from, Vector3 to, float radius)
        {
            Vector3 delta = to - from;
            float distance = delta.magnitude;
            if (distance < .0001f) return from;
            float allowed = distance;
            foreach (var hit in Physics.SphereCastAll(from, radius, delta / distance, distance + .02f, ~0, QueryTriggerInteraction.Ignore))
                if (Solid(hit.collider)) allowed = Mathf.Min(allowed, Mathf.Max(0, hit.distance - .02f));
            return from + delta / distance * allowed;
        }
    }
}
