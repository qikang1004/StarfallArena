using System;

namespace Starfall.Mobile.Core
{
    public sealed partial class MobileHero
    {
        private sealed class Tide : Executor
        {
            public Tide(MobileHero hero) : base(hero) { }
            public override void OnSkillHit(Unit target, DamageSource source) => Gain();
            public override void Execute(Ability slot, Vec2 end, Unit target, float power)
            {
                bool enhanced = Spend();
                if (enhanced) power *= 1.38f;
                float radius = hero.Skill(slot).Radius;
                switch (slot)
                {
                    case Ability.Q: Effect(EffectKind.Orb, Here, end, 2, radius, power, target); break;
                    case Ability.W: Effect(EffectKind.Spring, end, end, 3.1f, radius, power); break;
                    case Ability.E: Effect(EffectKind.Current, Here, end, .95f, radius, power); break;
                    case Ability.R: Effect(EffectKind.Whirlpool, end, end, 2.2f, radius, power).Next = .45f; break;
                }
            }
            public override void Step(SkillEffect e, float dt)
            {
                if (e.Kind == EffectKind.Orb)
                {
                    if (!hero.CanHit(e.Target)) { e.Finished = true; return; }
                    e.End = e.Target.Position;
                    if (!e.Travel(17, dt)) return;
                    if (Hit(e.Target, e.Power) && hero.IsAlive)
                    {
                        if (e.Target.IsAlive && e.Target.Movable) e.Target.Slow = Math.Max(e.Target.Slow, 1.5f);
                        Effect(EffectKind.Water, e.End, e.End, 2.6f, e.Radius, 0);
                    }
                    e.Finished = true;
                    return;
                }
                if (e.Kind == EffectKind.Spring || e.Kind == EffectKind.Water)
                {
                    for (int i = 0; i < Units.Count; i++)
                    {
                        Unit u = Units[i];
                        if (!u.IsAlive || !u.Movable || !u.Near(e.End, e.Radius)) continue;
                        if (hero.CanHit(u)) u.Slow = Math.Max(u.Slow, .28f);
                        else if (e.Due && e.Power > 0 && u.Team == hero.Team) Heal(u, e.Power);
                    }
                    if (e.Due) { e.Count++; e.Next += .5f; }
                    return;
                }
                bool line = e.Kind == EffectKind.Current;
                for (int i = 0; i < Units.Count && hero.IsAlive; i++)
                {
                    Unit u = Units[i];
                    if (!hero.CanHit(u) || !u.Movable || !(line ? Along(u, e.Start, e.End, e.Radius) : u.Near(e.End, e.Radius))) continue;
                    // A successful parry also resists the rest of this current.
                    if (line && e.Hits.Add(u) && !Hit(u, e.Power)) e.ParriedBy = u;
                    if (u == e.ParriedBy || !hero.IsAlive || !u.IsAlive || u.IsRooted || u.ControlImmunity > 0) continue;
                    bool wet = false;
                    for (int j = 0; j < Game.Effects.Count; j++)
                    {
                        var zone = Game.Effects[j];
                        if (zone.Owner == hero && (zone.Kind == EffectKind.Water || zone.Kind == EffectKind.Spring) &&
                            u.Near(zone.End, zone.Radius)) { wet = true; break; }
                    }
                    var delta = e.End - u.Position;
                    float distance = (line ? 5.7f : 2.6f) * (wet ? 1.3f : 1) * dt;
                    u.Position = Game.Constrain(u, u.Position + delta.Normalized * Math.Min(distance, delta.Length));
                    u.PullTime = dt * 1.5f;
                    u.PullOwner = hero;
                    if (u is MobileHero pulled) pulled.RecallTime = 0;
                    if (e.Expired) u.ControlImmunity = .65f;
                }
                if (line || !hero.IsAlive) return;
                if (e.Expired)
                {
                    Cue(EffectKind.Detonate, e.End, e.End, e.Radius);
                    Burst(e.End, e.Radius, e.Power);
                }
                else if (e.Due)
                {
                    Burst(e.End, e.Radius, e.Power * .19f);
                    e.Next += .45f;
                    e.Count++;
                }
            }
        }
    }
}
