using UnityEngine;
using UnityEngine.EventSystems;

namespace Starfall.Mobile.Input
{
    public sealed class BattleTap : MonoBehaviour, IPointerClickHandler, IPointerDownHandler,
        IPointerUpHandler, IDragHandler, IInitializePotentialDragHandler
    {
        public MatchDriver Driver;
        public void OnInitializePotentialDrag(PointerEventData e) => e.useDragThreshold = false;
        public void OnPointerDown(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left || !Driver.Ready) return;
            // Releasing a map skill must never double as an attack order.
            if (Driver.Router.BeginPick(e.pointerId,e.position)) e.eligibleForClick = false;
        }
        public void OnDrag(PointerEventData e)
        {
            if (Driver.Router.AimingOnMap) Driver.Router.Aim(e.pointerId,e.position);
        }
        public void OnPointerUp(PointerEventData e)
        {
            if (!Driver.Router.AimingOnMap) return;
            if (Cancelled(e)) Driver.Router.CancelPointer(e.pointerId);
            else Driver.Router.Release(e.pointerId,e.position);
        }
        static bool Cancelled(PointerEventData e) =>
            SkillRaycaster.Finger(e)?.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Canceled;

        public void OnPointerClick(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left || Cancelled(e)) return;
            if ((e.position - e.pressPosition).magnitude < 24 * Driver.Hud.Scale)
                Driver.SelectAt(e.position);
        }
    }
}
