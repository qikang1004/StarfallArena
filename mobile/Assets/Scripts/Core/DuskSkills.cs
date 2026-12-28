using System;

namespace Starfall.Mobile.Core
{
    public sealed partial class MobileHero
    {
        private sealed class Dusk : Executor
        {
            public Dusk(MobileHero hero) : base(hero) { }
            public override void Tick(float dt)
            {
                if (hero.Marked == null) hero.Energy = 0;
            }
            public override void OnSkillHit(Unit target, DamageSource source)
            {
                if (!(target is MobileHero) || !target.IsAlive || source == DamageSource.Passive) return;
                hero.Marked = target;
                hero.MarkTime = 6;
                Gain();
            }
            public override void OnDeath(Unit victim)
            {
                if (hero.Marked != victim) return;
                hero.Marked = null;
                hero.MarkTime = hero.Energy = 0;
            }
            public override void Attack(Unit target)
            {
                if (!Hit(target, hero.AttackDamage, DamageSource.Attack) || hero.Marked != target || !Spend()) return;
                hero.Marked = null;
                hero.MarkTime = 0;
                if (target.IsAlive && hero.IsAlive) Hit(target, 92 + .76f * hero.AttackDamage, DamageSource.Passive);
            }
            private void Decoy(float power, bool afterDash)
            {
                if (hero.Clone != null) hero.Clone.Hp = 0;
                hero.Clone = Game.Summon(hero, UnitKind.Clone, Here, power, afterDash ? 2.4f : 4.5f);
                hero.shadowRecast = afterDash;
            }
            public override void Execute(Ability slot, Vec2 end, Unit target, float power)
            {
                float radius = hero.Skill(slot).Radius;
                switch (slot)
                {
                    case Ability.Q:
                        Effect(EffectKind.Blades, Here, end, 2.1f, radius, power);
                        break;
                    case Ability.W:
                        Decoy(power, false);
                        break;
                    case Ability.E:
                        if (hero.Clone != null && hero.Clone.IsAlive)
                        {
                            hero.Clone.Position = Here;
                            hero.Clone.Hp = 0;
                            hero.Clone = null;
                            hero.shadowRecast = false;
                            Blink(end, EffectKind.Swap);
                        }
                        else
                        {
                            Decoy(power, true);
                            Blink(end, EffectKind.Blink);
                        }
                        break;
                    case Ability.R:
                        Effect(EffectKind.Hunt, Here, end, .45f, radius, power, target).Next = .45f;
                        break;
                }
            }
            public override void Step(SkillEffect e, float dt)
            {
                if (e.Kind == EffectKind.Hunt)
                {
                    if (!hero.CanHit(e.Target) || !hero.Near(e.Target.Position, 12) || hero.IsRooted) { e.Finished = true; return; }
                    e.Focus = e.End = e.Target.Position;
                    if (!e.Due) return;
                    var landing = (e.End + (Here - e.End).Normalized * .85f).OnMap;
                    if (!Game.ClearLanding(hero, landing)) return;
                    Blink(landing, EffectKind.Swap);
                    float multiplier = 1 + .19f * hero.Energy + (e.Target.Hp <= .32f * e.Target.MaxHp ? .52f : 0);
                    Cue(EffectKind.Detonate, Here, e.End, 1.42f, e.Target);
                    Hit(e.Target, e.Power * multiplier, DamageSource.Dash);
                    return;
                }
                if (e.Count == 1) e.End = Here;
                var previous = e.Position;
                bool arrived = e.Travel(18, dt);
                for (int i = 0; i < Units.Count && hero.IsAlive; i++)
                {
                    var u = Units[i];
                    if (hero.CanHit(u) && Along(u, previous, e.Position, e.Radius + u.Radius) && e.Hits.Add(u)) Hit(u, e.Power);
                }
                if (!arrived) return;
                if (e.Count == 1) { e.Finished = true; return; }
                e.Count = 1;
                e.Hits.Clear();
                e.Start = e.Position;
                e.End = Here;
            }
        }
    }
}
