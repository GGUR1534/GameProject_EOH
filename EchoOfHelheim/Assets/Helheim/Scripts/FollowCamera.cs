using UnityEngine;

namespace Helheim
{
    public sealed class FollowCamera : MonoBehaviour
    {
        public Transform Target;
        public float FollowSpeed = 5;
        public bool FollowHorizontal;
        Vector3 offset, initialPosition;
        void Start()
        {
            initialPosition = transform.position;
            if (Target) offset = transform.position - Target.position;
        }
        void LateUpdate()
        {
            if (!Target) return;
            var desired = Target.position + offset;
            desired.y = initialPosition.y;
            if (!FollowHorizontal) desired.x = initialPosition.x;
            transform.position = Vector3.Lerp(transform.position, desired, 1 - Mathf.Exp(-FollowSpeed * Time.unscaledDeltaTime));
        }
    }
}
