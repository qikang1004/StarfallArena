using System;

namespace Starfall.Mobile.Core
{
    public sealed partial class MatchSimulation
    {
        internal bool Contains(Unit u) => units.Contains(u);
    }

    public sealed partial class MobileHero
    {
        internal abstract class Executor
        {
            protected readonly MobileHero hero;
            protected MatchSimulation Game => hero.match;
            protected System.Collections.Generic.IReadOnlyList<Unit> Units => hero.targets;
            protected Vec2 Here => hero.Position;
            public virtual int Cap => 3;
            protected Executor(MobileHero hero) { this.hero = hero; }
            public abstract void Execute(Ability slot, Vec2 end, Unit target, float power);
            public abstract void Step(SkillEffect e, float dt);
            public virtual void Tick(float dt) { }
            public virtual void Reset() { }
            public virtual void OnSkillHit(Unit target, DamageSource source) { }
            public virtual void OnHeroHit(DamageSource source) { }
            public virtual void OnDeath(Unit victim) { }
            public virtual bool Parry(MobileHero attacker, DamageSource source) => false;
            public virtual void Attack(Unit target) => Hit(target, hero.AttackDamage, DamageSource.Attack);
            protected void Gain(int value = 1) => hero.Energy = Math.Min(Cap, hero.Energy + value);
            protected bool Spend()
            {
                if (hero.Energy < Cap) return false;
                hero.Energy = 0;
                return true;
            }
            protected bool Hit(Unit target, float power, DamageSource source = DamageSource.Bolt) => Game.Damage(hero, target, power, source);
            protected void Cue(EffectKind kind, Vec2 from, Vec2 to, float radius, Unit target = null) =>
                Game.Emit(kind, hero, from, to, radius, target);
            protected SkillEffect Effect(EffectKind kind, Vec2 from, Vec2 to, float life, float radius, float power, Unit target = null) =>
                Game.SpawnEffect(hero, kind, from, to, life, radius, power, target);
            protected static bool Along(Unit unit, Vec2 start, Vec2 end, float radius)
            {
                Vec2 path = end - start;
                float fraction = Vec2.Dot(unit.Position - start, path) / Math.Max(.000001f, path.LengthSquared);
                return unit.Near(start + path * Math.Clamp(fraction, 0, 1), radius);
            }
            protected void Burst(Vec2 at, float radius, float power, float push = 0, float root = 0)
            {
                for (int i = 0; i < Units.Count && hero.IsAlive; i++)
                {
                    Unit u = Units[i];
                    if (!hero.CanHit(u) || !u.Near(at, radius + u.Radius * .4f)) continue;
                    if (!Hit(u, power, DamageSource.Storm)) continue;
                    if (!u.Movable || !u.IsAlive || u.ControlImmunity > 0 || !hero.IsAlive) continue;
                    if (push > 0) Push(u, at, push);
                    if (root > 0)
                    {
                        u.RootOwner = hero;
                        u.RootTime = root;
                        u.ControlImmunity = root + .65f;
                        if (u is MobileHero h) h.RecallTime = 0;
                    }
                }
            }
            protected void Push(Unit u, Vec2 origin, float distance)
            {
                if (!u.IsAlive || !u.Movable || u.ControlImmunity > 0) return;
                var dir = (u.Position - origin).Normalized;
                if (dir.LengthSquared == 0) dir = (u.Position - Here).Normalized;
                u.Position = Game.Constrain(u, u.Position + dir * distance);
                u.ControlImmunity = .35f;
                if (u is MobileHero moved) { moved.CancelCharge(); moved.RecallTime = 0; }
            }
            protected void Heal(Unit unit, float amount)
            {
                if (!unit.IsAlive || unit.Hp >= unit.MaxHp) return;
                unit.Hp = Math.Min(unit.MaxHp, unit.Hp + amount);
                Cue(EffectKind.Heal, unit.Position, unit.Position, .86f, unit);
            }
            protected void Blink(Vec2 end, EffectKind kind)
            {
                Cue(kind, Here, end, .8f);
                hero.Position = end.OnMap;
                hero.Target = null;
            }
        }
    }
}
