using System;

namespace Starfall.Mobile.Core
{
    public sealed partial class MobileHero
    {
        private sealed class Ember : Executor
        {
            private float counterPower;
            private static readonly float Edge = (float)Math.Cos(SlashHalfAngle * Math.PI / 180);
            public Ember(MobileHero hero) : base(hero) { }
            public override int Cap => 100;
            public override void OnHeroHit(DamageSource source) => Gain(12);
            public override void Attack(Unit target)
            {
                bool marked = target.Burning && target.BurnOwner == hero;
                if (!Hit(target, hero.AttackDamage, DamageSource.Attack) || !hero.IsAlive) return;
                Gain(18);
                if (marked && target.IsAlive) Hit(target, 36 + hero.AttackDamage * .42f, DamageSource.Passive);
            }
            public override bool Parry(MobileHero attacker, DamageSource source)
            {
                if (hero.ParryTime <= 0 || source == DamageSource.Guard) return false;
                hero.ParryTime = 0;
                hero.RecallTime = 0;
                Gain(35);
                Cue(EffectKind.Counter, Here, attacker.Position, 1.4f, attacker);
                Hit(attacker, counterPower, DamageSource.Guard);
                return true;
            }
            public override void Execute(Ability slot, Vec2 end, Unit target, float power)
            {
                bool enhanced = Spend();
                if (enhanced) power *= 1.4f;
                float radius = hero.Skill(slot).Radius;
                switch (slot)
                {
                    case Ability.Q:
                        hero.LastDirection = (end - Here).Normalized;
                        Slash(Effect(EffectKind.Slash, Here, end, .85f, radius, power));
                        break;
                    case Ability.W:
                        hero.ParryTime = enhanced ? 1.15f : .8f;
                        counterPower = power;
                        Cue(EffectKind.Parry, Here, Here, 1.25f);
                        break;
                    case Ability.E:
                        var from = Here;
                        Blink(end, EffectKind.Pursuit);
                        for (int i = 0; i < Units.Count && hero.IsAlive; i++)
                        {
                            var u = Units[i];
                            if (!hero.CanHit(u) || !u.Movable || !Along(u, from, end, radius)) continue;
                            if (!Hit(u, power, DamageSource.Dash) || !u.IsAlive || !hero.IsAlive) continue;
                            u.BurnOwner = hero;
                            u.BurnTime = enhanced ? 6 : 4;
                        }
                        break;
                    case Ability.R:
                        Effect(EffectKind.Fox, Here, end, 1, radius, power);
                        break;
                }
            }
            private void Slash(SkillEffect e)
            {
                e.Start = Here;
                var dir = hero.LastDirection;
                e.End = Here + dir * e.Radius;
                Cue(EffectKind.Slash, Here, e.End, e.Radius);
                for (int i = 0; i < Units.Count && hero.IsAlive; i++)
                {
                    var u = Units[i];
                    if (!hero.CanHit(u) || !u.Near(Here, e.Radius + u.Radius * .4f)) continue;
                    var delta = u.Position - Here;
                    if (delta.Length > .05f && Vec2.Dot(delta.Normalized, dir) < Edge) continue;
                    if (Hit(u, e.Power) && e.Count == 2 && hero.IsAlive) Push(u, Here, 1.85f);
                }
                e.Count++;
                e.Next += .34f;
                if (e.Count == 3) e.Finished = true;
            }
            public override void Step(SkillEffect e, float dt)
            {
                if (e.Kind == EffectKind.Slash) { if (e.Due) Slash(e); return; }
                if (e.Kind == EffectKind.Fox)
                {
                    bool arrived = e.Travel(16, dt);
                    if (e.Count == 0)
                    {
                        var trail = Effect(EffectKind.Fire, e.Start, e.Position, 3, FireRadius, e.Power * .18f);
                        trail.Focus = e.End;
                        e.Count++;
                    }
                    if (!arrived) return;
                    Cue(EffectKind.Detonate, e.Start, e.End, e.Radius);
                    Burst(e.End, e.Radius, e.Power);
                    e.Finished = true;
                    return;
                }
                e.Position = e.End;
                e.End = e.Focus;
                e.Travel(16, dt);
                e.End = e.Position;
                if (!e.Due) return;
                for (int i = 0; i < Units.Count && hero.IsAlive; i++)
                    if (hero.CanHit(Units[i]) && Along(Units[i], e.Start, e.End, e.Radius)) Hit(Units[i], e.Power, DamageSource.Storm);
                e.Next += .5f;
                if (++e.Count == 6) e.Next = 4;
            }
        }
    }
}
