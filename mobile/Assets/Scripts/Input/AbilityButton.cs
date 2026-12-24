using Starfall.Mobile.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Starfall.Mobile.Input
{
    public sealed class AbilityButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
        IDragHandler, ICancelHandler, IInitializePotentialDragHandler, ICanvasRaycastFilter
    {
        public Ability Slot;
        public MobileInputRouter Router;
        public void OnInitializePotentialDrag(PointerEventData e) => e.useDragThreshold = false;
        public void OnPointerDown(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left) Router.Begin(Slot, e.pointerId, e.position);
        }
        public void OnDrag(PointerEventData e) => Router.Aim(e.pointerId, e.position);
        public void OnPointerUp(PointerEventData e) => Router.Release(e.pointerId, e.position);
        public bool IsRaycastLocationValid(Vector2 point, Camera camera)
        {
            var rect = (RectTransform)transform;
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, point, camera, out var local)
                && local.sqrMagnitude <= rect.rect.width * rect.rect.width * .25f;
        }
        public void OnCancel(BaseEventData e) => Router.Cancel(Slot);
        void OnDisable() { if (Router) Router.Cancel(Slot); }
    }
}
