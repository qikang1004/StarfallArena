using Starfall.Mobile.Core;
using UnityEngine;

namespace Starfall.Mobile.Input
{
    // The stick owns its own pointer. Only the pointer that started this aim may end it.
    public sealed class MobileInputRouter : MonoBehaviour
    {
        public const float AimRadius = 72;
        const float AimDeadZone = 18, DashDeadZone = 24;
        public MatchDriver Driver { get; set; }
        public Ability? Pending { get; private set; }
        public bool Cancelling { get; private set; }
        public bool WaitingForPick => Pending.HasValue && !owner.HasValue;
        internal bool AimingOnMap { get; private set; }
        public Unit AimTarget { get { Resolve(out Unit target); return target; } }
        bool returning, charging;
        SummonedUnit swap;
        Unit picked;
        int? owner;
        Vec2 ground;
        Vector2 origin, current;

        public void Begin(Ability ability, int pointer, Vector2 screen)
        {
            if (WaitingForPick)
            {
                bool same = ability == Pending;
                Cancel();
                if (same) return;
            }
            if (Pending.HasValue || !Driver.CanCast(ability)) return;
            var match = Driver.Simulation;
            var player = match.Player;
            charging = player.Id == HeroId.Gale && ability == Ability.Q;
            if (charging)
            {
                match.Start();
                player.BeginCharge();
                if (!player.Charging) { charging = false; return; }
            }
            // Latch the second cast. Expiry during the gesture must never cause a new dash.
            returning = player.IsRecast(ability);
            swap = ability == Ability.E && player.Id == HeroId.Dusk && player.Clone?.IsAlive == true
                ? player.Clone : null;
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
            if (AimingOnMap && Pending == Ability.R && screen != current) ground = GroundAt(screen);
            current = screen;
            // A long swipe is still an aim. Re-evaluate on release so sliding back out always works.
            Cancelling = Driver.Hud.OverCancel(screen);
            Driver.Hud.SetAim(true, Cancelling);
            if (!AimingOnMap) Driver.Hud.AimStick(origin, current-origin);
        }

        // Freeze each sampled world point. The camera zooms with the preview, which
        // must not itself move an arrow-rain target under a stationary finger.
        Vec2 GroundAt(Vector2 screen)
        {
            var ray = Driver.FollowCamera.ScreenPointToRay(screen);
            var at = ray.GetPoint(-ray.origin.y / ray.direction.y);
            return new Vec2(at.x,at.z);
        }

        internal bool BeginPick(int pointer, Vector2 screen)
        {
            if (!WaitingForPick) return false;
            AimingOnMap = true;
            owner = pointer;
            // Lock the unit at contact, then revalidate it on release. A dying target
            // must not silently redirect a mark to the minion that walks under it.
            if (Pending == Ability.W) picked = Driver.Pick(screen);
            else ground = GroundAt(screen);
            current = screen;
            Aim(pointer,screen);
            return true;
        }

        internal void PickTarget(Unit unit)
        {
            if (!Pending.HasValue || AimingOnMap || Driver.Simulation.Player.Skill(Pending.Value).Aim != AimMode.Target) return;
            if (WaitingForPick)
            {
                if (unit != null) Driver.Cast(Pending.Value,unit.Position,unit);
                else Driver.Hud.Toast("请点选射程内的敌人");
                Cancel();
                return;
            }
            // Resolve validates the explicit pick. Discarding it here would re-enable auto-aim.
            if (unit != null) picked = unit;
        }

        public Vec2 Destination() => Resolve(out _);

        Vec2 Resolve(out Unit target)
        {
            var p = Driver.Simulation.Player;
            target = null;
            if (!Pending.HasValue) return p.Position;
            var slot = Pending.Value;
            var spec = p.Skill(slot);
            if (AimingOnMap)
            {
                if (slot == Ability.R) return p.CastLimit(slot,ground);
                if (picked != null) target = p.FindTarget(slot,picked.Position,picked);
                return target?.Position ?? p.Position;
            }
            if (swap != null) return swap.Position;
            if (returning) return p.ReturnPoint;
            if (spec.Aim == AimMode.Self) return p.Position;
            if (spec.Aim == AimMode.Homing)
            {
                target = p.FindTarget(slot,p.Position);
                return target?.Position ?? p.Position;
            }
            float range = p.SkillRange(slot);
            var drag = (current-origin) / Driver.Hud.Scale;
            bool dash = spec.Mobility && spec.Aim == AimMode.Direction;
            float deadZone = dash ? DashDeadZone : AimDeadZone;
            if (drag.sqrMagnitude < deadZone*deadZone || dash && p.Id == HeroId.Gale && Driver.Stick.Value != Vector2.zero)
            {
                if (dash)
                {
                    // Quick movement never snaps onto a target behind the player.
                    var facing = Driver.Facing;
                    if (p.Id == HeroId.Gale && Driver.Stick.Value == Vector2.zero) facing *= -1;
                    return p.CastLimit(slot,p.Position + facing*range);
                }
                if (p.Id == HeroId.Tide && slot == Ability.W) return p.Position;
                target = picked == null ? Driver.AbilityTarget(slot) : p.FindTarget(slot,picked.Position,picked);
                if (target == null || spec.Aim == AimMode.Direction && (target.Position-p.Position).LengthSquared < .000001f)
                    return p.CastLimit(slot,p.Position + Driver.Facing*range);
                var offset = target.Position-p.Position;
                return (p.Position + offset.Normalized*Mathf.Min(offset.Length,range)).OnMap;
            }
            var direction = MatchDriver.GroundDirection(drag);
            float length = spec.Aim == AimMode.Direction ? 1 : Mathf.InverseLerp(deadZone,AimRadius,drag.magnitude);
            var point = p.CastLimit(slot,p.Position + direction*(range*length));
            if (spec.Aim == AimMode.Target) target = p.FindTarget(slot,point);
            return target?.Position ?? point;
        }

        internal void CheckInterrupted()
        {
            if (!Pending.HasValue) return;
            var p = Driver.Simulation.Player;
            if (charging && !p.Charging || returning && !p.IsRecast(Pending.Value) ||
                swap != null && (p.Clone != swap || !swap.IsAlive)) Cancel();
        }

        public void Release(int pointer, Vector2 screen)
        {
            if (pointer != owner || !Pending.HasValue) return;
            CheckInterrupted();
            if (!Pending.HasValue) return;
            Aim(pointer, screen);
            if (!Cancelling)
            {
                var slot = Pending.Value;
                if (Driver.Simulation.Player.Id == HeroId.Gale && (slot == Ability.W || slot == Ability.R)
                    && !AimingOnMap && picked == null && (current-origin).magnitude < AimDeadZone*Driver.Hud.Scale)
                {
                    owner = null;
                    Driver.Hud.SetAim(true,false);
                    return;
                }
                var destination = Resolve(out Unit target);
                if (Driver.Simulation.Player.Skill(slot).Aim == AimMode.Target && target == null)
                    Driver.Hud.Toast("没有可锁定的目标");
                else Driver.Cast(slot,destination,target);
            }
            Cancel();
        }

        internal void CancelPointer(int pointer)
        {
            if (owner == pointer) Cancel();
        }

        public void Cancel(Ability? only = null)
        {
            if (!Pending.HasValue || only.HasValue && only != Pending) return;
            if (charging && Driver) Driver.Simulation.Player.CancelCharge();
            Pending = null;
            owner = null;
            Cancelling = charging = returning = AimingOnMap = false;
            swap = null;
            picked = null;
            if (Driver && Driver.Hud) Driver.Hud.SetAim(false, false);
        }
    }
}
