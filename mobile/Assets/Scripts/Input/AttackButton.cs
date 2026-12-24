using UnityEngine;
using UnityEngine.EventSystems;

namespace Starfall.Mobile.Input
{
    public sealed class AttackButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, ICancelHandler
    {
        public MatchDriver Driver;
        int? owner;
        public bool Held => owner.HasValue;
        public void OnPointerDown(PointerEventData e)
        {
            if (Held || !Driver.Ready) return;
            owner = e.pointerId;
            Driver.Attack();
        }
        public void OnPointerUp(PointerEventData e) { if (owner == e.pointerId) Clear(); }
        public void Clear() => owner = null;
        public void OnCancel(BaseEventData e) => Clear();
        void OnDisable() => Clear();
    }
}
