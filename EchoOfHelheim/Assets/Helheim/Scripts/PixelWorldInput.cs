using UnityEngine;

namespace Helheim
{
    public sealed class PixelWorldInput : MonoBehaviour
    {
        public Camera Camera;
        public RectTransform Rect;
        public static PixelWorldInput Instance { get; private set; }
        void Awake() { Instance=this; }
        public Ray PointerRay(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(Rect,screen,null,out var local);
            var bounds=Rect.rect;
            return Camera.ViewportPointToRay(new Vector3((local.x-bounds.xMin)/bounds.width,(local.y-bounds.yMin)/bounds.height,0));
        }
        void OnDestroy() { if(Instance==this) Instance=null; }
    }
}
