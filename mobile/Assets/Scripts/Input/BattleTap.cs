using UnityEngine;
using UnityEngine.EventSystems;

namespace Starfall.Mobile.Input
{
    public sealed class BattleTap : MonoBehaviour, IPointerClickHandler
    {
        public MatchDriver Driver;
        public void OnPointerClick(PointerEventData e)
        {
            if ((e.position - e.pressPosition).magnitude < 24 * Driver.Hud.Scale)
                Driver.SelectAt(e.position);
        }
    }
}
