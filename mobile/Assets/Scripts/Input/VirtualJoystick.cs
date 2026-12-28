using UnityEngine;
using UnityEngine.EventSystems;

namespace Starfall.Mobile.Input
{
    public sealed class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler,
        IPointerUpHandler, ICancelHandler, IInitializePotentialDragHandler
    {
        public RectTransform Base, Handle;
        public MatchDriver Driver;
        public float Radius = 54;
        public Vector2 Value { get; private set; }
        public Vector2 LastDirection { get; private set; } = Vector2.right;
        int? owner;
        Vector2 origin, rest;
        bool remembered;

        public void OnInitializePotentialDrag(PointerEventData e) => e.useDragThreshold = false;
        public void OnPointerDown(PointerEventData e)
        {
            if (owner.HasValue || e.button != PointerEventData.InputButton.Left || Driver && !Driver.Ready) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                (RectTransform)transform, e.position, e.pressEventCamera, out origin)) return;
            RememberRest();
            owner = e.pointerId;
            Value = Vector2.zero;
            if (Base) Base.anchoredPosition = origin;
            if (Handle) Handle.anchoredPosition = Vector2.zero;
        }
        public void OnDrag(PointerEventData e)
        {
            if (owner != e.pointerId || !RectTransformUtility.ScreenPointToLocalPointInRectangle(
                (RectTransform)transform, e.position, e.pressEventCamera, out var local)) return;
            Vector2 delta = Vector2.ClampMagnitude((local-origin) / Mathf.Max(1, Radius), 1);
            Value = delta.normalized * Mathf.InverseLerp(.04f, 1, delta.magnitude);
            if (Value != Vector2.zero) LastDirection = Value.normalized;
            if (Handle) Handle.anchoredPosition = delta * Radius;
        }
        public void OnPointerUp(PointerEventData e) { if (e.pointerId == owner) Clear(); }
        public void OnCancel(BaseEventData e) => Clear();
        internal void ResetFacing() => LastDirection = Vector2.right;
        void OnDisable() => Clear();
        void RememberRest()
        {
            if (remembered || !Base) return;
            rest = Base.anchoredPosition;
            remembered = true;
        }
        public void Clear()
        {
            RememberRest();
            owner = null;
            Value = Vector2.zero;
            if (Base) Base.anchoredPosition = rest;
            if (Handle) Handle.anchoredPosition = Vector2.zero;
        }
    }
}
