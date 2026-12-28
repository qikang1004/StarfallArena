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
            if (e.button != PointerEventData.InputButton.Left) return;
            var touch = SkillRaycaster.Finger(e);
            if (touch?.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Canceled) return;
            var start = touch?.startPosition.ReadValue() ?? e.position;
            // A coalesced flick ending here may have begun outside every skill button.
            if (start != e.position && !IsRaycastLocationValid(start,e.pressEventCamera)) return;
            Router.Begin(Slot,e.pointerId,start);
            if (start != e.position) Router.Aim(e.pointerId,e.position);
        }
        public void OnDrag(PointerEventData e) => Router.Aim(e.pointerId, e.position);
        public void OnPointerUp(PointerEventData e)
        {
            if (SkillRaycaster.Finger(e)?.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Canceled)
                Router.CancelPointer(e.pointerId);
            else Router.Release(e.pointerId,e.position);
        }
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
