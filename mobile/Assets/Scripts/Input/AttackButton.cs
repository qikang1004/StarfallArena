using UnityEngine;
using UnityEngine.EventSystems;

namespace Starfall.Mobile.Input
{
    public sealed class AttackButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, ICancelHandler
    {
        public MatchDriver Driver;
        int? owner;
        internal bool Pressed { get; private set; }
        public bool Held => owner.HasValue;
        public void OnPointerDown(PointerEventData e)
        {
            if (Held || !Driver.Ready) return;
            owner = e.pointerId;
            Pressed |= Driver.StartAttack();
        }
        public void OnPointerUp(PointerEventData e) { if (owner == e.pointerId) owner = null; }
        internal void ConsumePress() => Pressed = false;
        public void Clear()
        {
            owner = null;
            ConsumePress();
        }
        public void OnCancel(BaseEventData e) => Clear();
        void OnDisable() => Clear();
    }
}
