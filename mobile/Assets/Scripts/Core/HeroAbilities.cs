using System;
using System.Collections.Generic;

namespace Starfall.Mobile.Core
{
    public sealed partial class MobileHero
    {
        private readonly IReadOnlyList<Unit> targets;
        private readonly int[] ranks = { 1, 1, 1, 1 };
        internal readonly Executor Kit;
        public Vec2 LastDirection { get; internal set; }
        public Vec2 ReturnPoint { get; private set; }
        public float ReturnTime { get; private set; }
        public bool CanReturn => ReturnTime > 0;
        public float ParryTime { get; private set; }
        public Unit Marked { get; private set; }
        public float MarkTime { get; private set; }
        public SummonedUnit Clone { get; private set; }
        public float DoubleShotTime { get; private set; }
        public int MaxEnergy => Kit.Cap;
        public float Charge { get; private set; }
        public bool Charging { get; private set; }
        internal float CombatTime;
        private bool shadowRecast;

        private Executor CreateKit() => Id switch
        {
            HeroId.Starbud => new Starbud(this), HeroId.Ember => new Ember(this),
            HeroId.Tide => new Tide(this), HeroId.Gale => new Gale(this),
            HeroId.Moss => new Moss(this), HeroId.Dusk => new Dusk(this),
            _ => throw new ArgumentOutOfRangeException(nameof(Id))
        };

        public int Rank(Ability slot) => (uint)slot < ranks.Length ? ranks[(int)slot] : 0;
        internal bool Upgrade(Ability slot)
        {
            if (SkillPoints == 0 || Rank(slot) == 0 || Rank(slot) >= 4) return false;
            SkillPoints--;
            ranks[(int)slot]++;
            return true;
        }

        public bool BeginCharge()
        {
            if (Id != HeroId.Gale || Charging || !CanPay(Ability.Q) || match == null || !match.Running) return false;
            Charging = true;
            Charge = RecallTime = 0;
            return true;
        }
        public void CancelCharge() { Charge = 0; Charging = false; }
        public bool IsRecast(Ability slot) => slot == Ability.E && (CanReturn || shadowRecast && Clone != null && Clone.IsAlive);
        public bool RequiresMovement(Ability slot) => Skill(slot).Mobility;
        public bool CanPay(Ability slot) => IsAlive && !Rolling && Rank(slot) > 0 && (!IsRooted || !RequiresMovement(slot)) &&
            (IsRecast(slot) || cooldowns[slot] <= 0 && Mp >= SkillCost(slot));

        public bool Attack(MobileHero target)
        {
            if (!IsAlive || !CanHit(target) || target.match != match || !Near(target.Position, Range + target.Radius)) return false;
            if (match != null) return match.Fire(this, target);
            target.Hurt(AttackDamage);
            if (!target.IsAlive) Kills++;
            return true;
        }

        internal void BasicAttack(Unit victim)
        {
            RecallTime = 0;
            Kit.Attack(victim);
        }

        public Unit FindTarget(Ability slot, Vec2 aim, Unit preferred = null)
        {
            bool homing = Skill(slot).Aim == AimMode.Homing;
            bool heroOnly = Id == HeroId.Dusk && slot == Ability.R;
            Unit best = null;
            float bestScore = float.MaxValue;
            for (int i = 0; i < targets.Count; i++)
            {
                var u = targets[i];
                // An explicit lock must fail if lost, even when another unit is nearby.
                if (!homing && preferred != null && u != preferred) continue;
                if (!CanHit(u) || heroOnly && u.Kind != UnitKind.Hero || !Near(u.Position, SkillRange(slot))) continue;
                if (!homing && preferred == u) return u;
                float d = (u.Position - (homing ? Position : aim)).LengthSquared;
                if (!homing && d > 6.25f) continue;
                if (homing && u.Kind != UnitKind.Hero) d += u.Team == Team.Neutral ? 2000 : 1000;
                if (d < bestScore) { bestScore = d; best = u; }
            }
            return best;
        }

        internal Vec2 CastLimit(Ability slot, Vec2 aim)
        {
            if (slot == Ability.E && CanReturn) return ReturnPoint;
            if (slot == Ability.E && Clone != null && Clone.IsAlive) return Clone.Position;
            var spec = Skill(slot);
            if (spec.Aim == AimMode.Self) return Position;
            if (spec.Aim == AimMode.Homing) return FindTarget(slot, aim)?.Position ?? Position;
            Vec2 offset = aim - Position, direction = offset.Normalized;
            float range = SkillRange(slot);
            float length = spec.Aim == AimMode.Direction ? Position.RayLength(direction, range) : Math.Min(range, offset.Length);
            var end = (Position + direction * length).OnMap;
            return spec.Mobility && spec.Aim == AimMode.Direction && match != null ? match.Constrain(this, end) : end;
        }
        internal bool Blocked(Ability slot, Vec2 limit)
        {
            var spec = Skill(slot);
            if (spec.Mobility && IsRooted) return true;
            if (slot == Ability.E && (CanReturn || Clone != null && Clone.IsAlive)) return !match.ClearLanding(this, limit);
            if (spec.Mobility && spec.Aim == AimMode.Ground && !match.ClearLanding(this, limit)) return true;
            return (spec.Aim == AimMode.Direction || spec.Aim == AimMode.Wall) && (limit - Position).LengthSquared < .000001f;
        }

        internal Vec2 BoltEnd(Vec2 limit, out Unit first)
        {
            first = null;
            if (Id != HeroId.Starbud && Id != HeroId.Moss) return limit;
            Vec2 direction = (limit - Position).Normalized;
            float length = Vec2.Distance(limit, Position);
            for (int i = 0; i < targets.Count; i++)
            {
                Unit u = targets[i];
                if (!CanHit(u)) continue;
                var delta = u.Position - Position;
                float along = Vec2.Dot(delta, direction);
                float width = u.Radius + .48f;
                if (along < 0 || along > length + .00001f || (delta - direction * along).LengthSquared > width * width) continue;
                first = u;
                length = along;
            }
            return first == null ? limit : (Position + direction * length).OnMap;
        }

        public bool Cast(Ability slot, Vec2 aim, Unit target = null)
        {
            if (match == null || !match.Running || !CanPay(slot) || target != null && !match.Contains(target)) return false;
            var spec = Skill(slot);
            if (spec.Aim == AimMode.Target || spec.Aim == AimMode.Homing)
            {
                target = FindTarget(slot, aim, target);
                if (target == null) return false;
                aim = target.Position;
            }
            var end = CastLimit(slot, aim);
            if (Blocked(slot, end)) return false;
            bool free = IsRecast(slot);
            float power = Strength(slot);
            if (!free)
            {
                Mp -= spec.Cost;
                cooldowns[slot] = spec.Cooldown;
            }
            RecallTime = 0;
            if (spec.Mobility) Target = null;
            match.NotifySpell(this, slot, end);
            Kit.Execute(slot, end, target, power);
            CancelCharge();
            return true;
        }

        internal void ClearMark()
        {
            Marked = null;
            MarkTime = 0;
        }

        private void TickSkills(float dt)
        {
            ReturnTime = Countdown(ReturnTime, dt);
            ParryTime = Countdown(ParryTime, dt);
            DoubleShotTime = Countdown(DoubleShotTime, dt);
            MarkTime = Countdown(MarkTime, dt);
            CombatTime = Countdown(CombatTime, dt);
            if (Marked != null && (MarkTime == 0 || !Marked.IsAlive)) ClearMark();
            if (Clone != null && !Clone.IsAlive) { Clone = null; shadowRecast = false; }
            if (Charging && Charge < 1)
            {
                Charge = Math.Min(1, Charge + dt / ChargeDuration);
                if (Charge >= .99999f)
                {
                    Charge = 1;
                    match.Emit(EffectKind.FullDraw, this, Position, Position, 1);
                }
            }
            Kit.Tick(dt);
        }

        private void ClearSkills()
        {
            CancelCharge();
            ReturnTime = MarkTime = DoubleShotTime = ParryTime = RootTime = PullTime = BurnTime = ControlImmunity = CombatTime = 0;
            ReturnPoint = default;
            LastDirection = new Vec2(Team == Team.Blue ? 1 : -1, 0);
            Clone = null;
            shadowRecast = false;
            Marked = null;
            Kit.Reset();
            match?.CancelOwned(this);
            for (int i = 0; i < targets.Count; i++)
            {
                var u = targets[i];
                if (u == null) continue;
                if (u.BurnOwner == this) u.BurnTime = 0;
                if (u.RootOwner == this) u.RootTime = 0;
                if (u.PullOwner == this) u.PullTime = 0;
            }
        }
    }
}
