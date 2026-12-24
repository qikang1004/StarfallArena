using System;
using System.Collections.Generic;

namespace Starfall.Mobile.Core
{
    public sealed partial class MobileHero
    {
        private readonly IReadOnlyList<Unit> targets;
        private readonly int[] ranks = { 1, 1, 1, 1 };
        private Vec2 stormCenter;
        private float stormTimer, stormPower;
        private int pulses;

        private static (float Range, float Cost, float Cooldown) SpellInfo(Ability ability) => ability switch
        {
            Ability.Q => (10f, 34f, 3.2f),
            Ability.W => (0f, 52f, 9f),
            Ability.E => (5.8f, 42f, 6f),
            Ability.R => (10.5f, 92f, 23f),
            _ => default
        };

        public static float RangeFor(Ability ability) => SpellInfo(ability).Range;
        public static float CostFor(Ability ability) => SpellInfo(ability).Cost;
        public static float CooldownFor(Ability ability) => SpellInfo(ability).Cooldown;

        public int Rank(Ability ability) => (uint)ability < ranks.Length ? ranks[(int)ability] : 0;

        internal bool Upgrade(Ability ability)
        {
            int rank = Rank(ability);
            if (SkillPoints == 0 || rank == 0 || rank >= 4) return false;
            SkillPoints--;
            ranks[(int)ability]++;
            return true;
        }

        private float Strength(Ability ability) => ability switch
        {
            Ability.Q => 150 + Rank(ability) * 40 + Power * 1.05f,
            Ability.W => 182 + Rank(ability) * 36 + Power * 0.96f,
            Ability.E => 98 + Rank(ability) * 35 + Power * 0.78f,
            Ability.R => 117 + Rank(ability) * 32 + Power * 0.61f,
            _ => 0
        };

        public bool Attack(MobileHero target)
        {
            if (!IsAlive || !CanHit(target) || target.match != match ||
                !Near(target.Position, Range + target.Radius)) return false;
            if (match != null) return match.Fire(this, target);
            DuelHit(target, AttackDamage);
            return true;
        }

        private void DuelHit(Unit target, float amount)
        {
            target.Hurt(amount);
            if (!target.IsAlive) Kills++;
        }

        // The original standalone hero API uses a one-target duel. In a match, resolve
        // the same spell against the live roster, never just the selected opponent.
        public bool Cast(Ability ability, Vec2 aim, MobileHero target)
        {
            if (!IsAlive || (match != null && !match.Running) || (target != null && target.match != match) ||
                !cooldowns.TryGetValue(ability, out float cd) || cd > 0) return false;
            float cost = CostFor(ability);
            if (cost <= 0 || Mp < cost) return false;
            if (match == null) ((Unit[])targets)[0] = target;
            // Snapshot once: a kill during the passive or dash can itself level the caster.
            float strength = Strength(ability);
            float range = RangeFor(ability);
            Mp -= cost;
            cooldowns[ability] = CooldownFor(ability);
            RecallTime = 0;
            Energy = (Energy + 1) % 3;
            if (Energy == 0)
            {
                Unit nearest = null;
                float best = 100;
                for (int i = 0; i < targets.Count; i++)
                {
                    Unit unit = targets[i];
                    if (!CanHit(unit)) continue;
                    float distance = (unit.Position - Position).LengthSquared;
                    if (distance > best) continue;
                    nearest = unit;
                    best = distance;
                }
                if (nearest != null) Magic(nearest, 96 + Power * 0.85f);
            }

            Vec2 offset = aim - Position;
            float length = offset.Length;
            Vec2 direction = length < 0.001f ? new Vec2(Team == Team.Blue ? 1 : -1, 0) : offset.Normalized;
            switch (ability)
            {
                case Ability.Q:
                    Bolt(direction, range, strength);
                    break;
                case Ability.W:
                    Shield = strength;
                    shieldTime = 3;
                    match?.NotifySpell(this, ability, Position);
                    break;
                case Ability.E:
                    Dash((Position + direction * (length < 0.001f ? range : Math.Min(range, length))).OnMap, strength);
                    break;
                case Ability.R:
                    stormCenter = (Position + direction * Math.Min(range, length)).OnMap;
                    stormPower = strength;
                    pulses = 3;
                    stormTimer = 0.58f;
                    match?.NotifySpell(this, ability, stormCenter);
                    break;
            }
            return true;
        }

        private void Magic(Unit unit, float amount)
        {
            if (match != null) match.Damage(this, unit, amount, true);
            else DuelHit(unit, amount);
        }

        private void Bolt(Vec2 direction, float distance, float damage)
        {
            Unit first = null;
            for (int i = 0; i < targets.Count; i++)
            {
                Unit unit = targets[i];
                if (!CanHit(unit)) continue;
                Vec2 delta = unit.Position - Position;
                float along = Vec2.Dot(delta, direction);
                if (along < 0 || along > distance) continue;
                float width = unit.Radius + 0.48f;
                if ((delta - direction * along).LengthSquared > width * width) continue;
                first = unit;
                distance = along;
            }
            match?.NotifySpell(this, Ability.Q, (Position + direction * distance).OnMap);
            if (first != null) Magic(first, damage);
        }

        private void Dash(Vec2 end, float damage)
        {
            Target = null;
            Vec2 start = Position;
            Vec2 path = end - start;
            match?.NotifySpell(this, Ability.E, end);
            Position = end;
            for (int i = 0; i < targets.Count; i++)
            {
                Unit unit = targets[i];
                if (!CanHit(unit) || unit.Structure) continue;
                float fraction = Vec2.Dot(unit.Position - start, path) / Math.Max(0.000001f, path.LengthSquared);
                if (unit.Near(start + path * Math.Clamp(fraction, 0, 1), 1.48f))
                    Magic(unit, damage);
            }
        }

        private void TickStorm(float dt)
        {
            if (pulses == 0) return;
            stormTimer -= dt;
            while (pulses > 0 && stormTimer <= 0.0001f)
            {
                pulses--;
                stormTimer += 0.55f;
                for (int i = 0; i < targets.Count; i++)
                {
                    Unit unit = targets[i];
                    if (!CanHit(unit) || !unit.Near(stormCenter, 3.25f + unit.Radius * 0.4f)) continue;
                    Magic(unit, stormPower);
                    if (unit.IsAlive) unit.Slow = 1.3f;
                }
            }
        }
    }
}
