using System;

namespace Starfall.Mobile.Core
{
    public sealed partial class MobileHero
    {
        private sealed class Starbud : Executor
        {
            public Starbud(MobileHero hero) : base(hero) { }
            public override void OnSkillHit(Unit target, DamageSource source) => Gain();
            public override void Execute(Ability slot, Vec2 end, Unit target, float power)
            {
                float radius = hero.Skill(slot).Radius;
                switch (slot)
                {
                    case Ability.Q:
                        var point = hero.BoltEnd(end, out Unit first);
                        var bolt = Effect(EffectKind.Bounce, Here, point, 1.5f, radius, power, first);
                        bolt.Enhanced = Spend();
                        Jump(bolt);
                        break;
                    case Ability.W:
                        var mark = Game.Summon(hero, UnitKind.Anchor, end, 115 + 25 * hero.Rank(slot), 5);
                        mark.Payload = power;
                        break;
                    case Ability.E:
                        if (hero.CanReturn)
                        {
                            hero.ReturnTime = 0;
                            Blink(hero.ReturnPoint, EffectKind.Blink);
                        }
                        else
                        {
                            hero.ReturnPoint = Here;
                            hero.ReturnTime = power;
                            Blink(end, EffectKind.Blink);
                        }
                        break;
                    case Ability.R:
                        var sky = Effect(EffectKind.Starfall, Here, end, 1.9f, radius, power);
                        sky.Next = .46f;
                        sky.Focus = StarPoint(sky);
                        break;
                }
            }
            private static Vec2 StarPoint(SkillEffect sky)
            {
                if (sky.Count >= 3) return sky.End;
                double angle = sky.Count * Math.PI * 2 / 3;
                return (sky.End + new Vec2((float)Math.Cos(angle), (float)Math.Sin(angle)) * 1.38f).OnMap;
            }
            private void Jump(SkillEffect e)
            {
                var victim = e.Target;
                if (e.Count > 0 && !hero.CanHit(victim)) { e.Finished = true; return; }
                if (e.Count > 0) e.End = victim.Position;
                Cue(EffectKind.Bounce, e.Start, e.End, e.Radius, victim);
                for (int i = 0; i < Units.Count && hero.IsAlive; i++)
                {
                    if (!(Units[i] is SummonedUnit anchor) || anchor.Owner != hero || !anchor.IsAlive ||
                        anchor.Kind != UnitKind.Anchor || !Along(anchor, e.Start, e.End, 1)) continue;
                    anchor.Hp = 0;
                    float radius = hero.Skill(Ability.W).Radius;
                    Cue(EffectKind.Detonate, anchor.Position, anchor.Position, radius);
                    Burst(anchor.Position, radius, anchor.Payload);
                }
                if (victim == null || !hero.IsAlive) { e.Finished = true; return; }
                e.Hits.Add(victim);
                Hit(victim, e.Count == 0 ? e.Power : e.Power * .66f);
                if (++e.Count >= (e.Enhanced ? 5 : 4)) { e.Finished = true; return; }
                e.Start = e.End;
                e.Target = null;
                float best = 4.6f * 4.6f;
                for (int i = 0; i < Units.Count; i++)
                {
                    var u = Units[i];
                    if (!hero.CanHit(u) || e.Hits.Contains(u)) continue;
                    float d = (u.Position - e.Start).LengthSquared;
                    if (d > best) continue;
                    best = d;
                    e.Target = u;
                }
                if (e.Target == null) e.Finished = true;
                else { e.End = e.Target.Position; e.Next += .13f; }
            }
            public override void Step(SkillEffect e, float dt)
            {
                if (!e.Due) return;
                if (e.Kind == EffectKind.Bounce) { Jump(e); return; }
                bool final = e.Count == 3;
                int anchors = 0;
                if (final)
                    for (int i = 0; i < Units.Count; i++)
                        if (Units[i] is SummonedUnit u && u.Kind == UnitKind.Anchor && u.Owner == hero && u.IsAlive && u.Near(e.End,e.Radius)) anchors++;
                float radius = final ? e.Radius : StarImpactRadius;
                Cue(EffectKind.Detonate, e.Focus, e.Focus, radius);
                Burst(e.Focus, radius, e.Power * (final ? 1.45f + .7f * anchors : 1));
                e.Count++;
                e.Next += .44f;
                e.Focus = StarPoint(e);
                e.Finished = final;
            }
        }
    }
}
