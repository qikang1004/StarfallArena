using Starfall.Mobile.Core;
using UnityEngine;

namespace Starfall.Mobile.Input
{
    // The stick owns its own pointer. Only the pointer that started this aim may end it.
    public sealed class MobileInputRouter : MonoBehaviour
    {
        public const float AimRadius = 72;
        public const float AimDeadZone = 8;
        public const float CancelRadius = 150;
        public MatchDriver Driver { get; set; }
        public Ability? Pending { get; private set; }
        public bool Cancelling { get; private set; }
        int owner;
        Vector2 origin, current;

        public void Begin(Ability ability, int pointer, Vector2 screen)
        {
            if (Pending.HasValue || !Driver.CanCast(ability)) return;
            if (ability == Ability.W)
            {
                Driver.Cast(ability, default);
                return;
            }
            Pending = ability;
            Cancelling = false;
            owner = pointer;
            origin = current = screen;
            Driver.Hud.SetAim(true, false);
            Driver.Hud.AimStick(origin, Vector2.zero);
        }

        public void Aim(int pointer, Vector2 screen)
        {
            if (!Pending.HasValue || pointer != owner) return;
            current = screen;
            Cancelling = Driver.Hud.OverCancel(screen) || (current-origin).magnitude / Driver.Hud.Scale > CancelRadius;
            Driver.Hud.SetAim(true, Cancelling);
            Driver.Hud.AimStick(origin, current-origin);
        }

        public Vec2 Destination()
        {
            var match = Driver.Simulation;
            var player = match.Player;
            if (!Pending.HasValue) return player.Position;
            var slot = Pending.Value;
            float range = MobileHero.RangeFor(slot);
            var drag = (current - origin) / Driver.Hud.Scale;
            if (drag.sqrMagnitude < AimDeadZone * AimDeadZone)
            {
                // A quick dash must never turn toward an enemy behind the player.
                var target = slot == Ability.E ? null : Driver.AbilityTarget(slot);
                if (target == null) return (player.Position + Driver.Facing * range).OnMap;
                var offset = target.Position-player.Position;
                return (player.Position + offset.Normalized * Mathf.Min(offset.Length, range)).OnMap;
            }
            // Correct the ground-plane foreshortening without tying casts to button position.
            var direction = MatchDriver.GroundDirection(drag);
            float length = slot == Ability.R ? Mathf.Clamp01(drag.magnitude / AimRadius) : 1;
            return (player.Position + direction * (range * length)).OnMap;
        }

        public void Release(int pointer, Vector2 screen)
        {
            if (pointer != owner || !Pending.HasValue) return;
            Aim(pointer, screen);
            var slot = Pending.Value;
            if (!Cancelling) Driver.Cast(slot, Destination());
            Cancel();
        }

        public void Cancel(Ability? only = null)
        {
            if (!Pending.HasValue || only.HasValue && only != Pending) return;
            Pending = null;
            Cancelling = false;
            if (Driver && Driver.Hud) Driver.Hud.SetAim(false, false);
        }
    }
}
