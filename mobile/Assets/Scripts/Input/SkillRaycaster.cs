using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Starfall.Mobile.Input
{
    // Under load, down, movement and up can reach the UI in a single input update.
    // Capture a skill by the touch origin, leaving the actual position available for aiming.
    public sealed class SkillRaycaster : GraphicRaycaster
    {
        internal static TouchControl Finger(PointerEventData data) =>
            data is ExtendedPointerEventData e && e.control?.parent is TouchControl touch &&
            e.touchId == touch.touchId.ReadValue() ? touch : null;

        public override void Raycast(PointerEventData data, List<RaycastResult> results)
        {
            var finger = Finger(data);
            var current = data.position;
            if (finger != null && !data.pointerPress && !data.pointerDrag && current != finger.startPosition.ReadValue())
            {
                int first = results.Count;
                data.position = finger.startPosition.ReadValue();
                try { base.Raycast(data,results); }
                finally { data.position = current; }
                if (results.Count > first && results[first].gameObject.TryGetComponent<AbilityButton>(out _)) return;
                results.RemoveRange(first,results.Count-first);
            }
            base.Raycast(data,results);
        }
    }
}
