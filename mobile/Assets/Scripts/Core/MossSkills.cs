using System;

namespace Starfall.Mobile.Core
{
    public sealed partial class MobileHero
    {
        private sealed class Moss : Executor
        {
            private float rest;
            public Moss(MobileHero hero) : base(hero) { }
            public override int Cap => 100;
            public override void Reset() => rest = 0;
            public override void Tick(float dt)
            {
                if (hero.CombatTime > 0) { rest = 0; return; }
                rest += dt;
                if (rest + .0001f < .2f) return;
                rest = 0;
                Gain(4);
                if (Spend()) Heal(hero, hero.MaxHp * .12f);
            }
            public override void Execute(Ability slot, Vec2 end, Unit target, float power)
            {
                float radius = hero.Skill(slot).Radius;
                switch (slot)
                {
                    case Ability.Q:
                        var landing = hero.BoltEnd(end, out _);
                        Effect(EffectKind.Rock, Here, landing, 1, radius, power);
                        break;
                    case Ability.W:
                        Game.Summon(hero, UnitKind.Wall, end, power, 4, SummonedUnit.WallAxis(Here, end), SummonedUnit.WallHalfLength);
                        break;
                    case Ability.E:
                        Effect(EffectKind.Root, end, end, .28f, radius, power).Next = .28f;
                        break;
                    case Ability.R:
                        Effect(EffectKind.Quake, Here, end, .42f, radius, power).Next = .42f;
                        break;
                }
            }
            public override void Step(SkillEffect e, float dt)
            {
                if (e.Kind == EffectKind.Rock)
                {
                    if (!e.Travel(15, dt)) return;
                    Cue(EffectKind.Detonate, e.Start, e.End, e.Radius);
                    Burst(e.End, e.Radius, e.Power, 1.55f);
                    e.Finished = true;
                    return;
                }
                if (!e.Due) return;
                if (e.Kind == EffectKind.Root)
                {
                    Cue(EffectKind.Root, e.Start, e.End, e.Radius);
                    Burst(e.End, e.Radius, e.Power, root:1.4f);
                    return;
                }
                if (hero.IsRooted || !Game.ClearLanding(hero, e.End)) return;
                Blink(e.End, EffectKind.Quake);
                Cue(EffectKind.Detonate, Here, Here, e.Radius);
                Burst(Here, e.Radius, e.Power);
                if (!hero.IsAlive) return;
                const int sides = 10;
                float half = e.Radius * (float)Math.Tan(Math.PI / sides);
                for (int i = 0; i < sides; i++)
                {
                    double angle = Math.PI * 2 * i / sides;
                    var normal = new Vec2((float)Math.Cos(angle), (float)Math.Sin(angle));
                    var point = Here + normal * e.Radius;
                    if ((point.OnMap - point).LengthSquared > .001f) continue;
                    Game.Summon(hero, UnitKind.Wall, point, 145 + hero.MaxHp * .06f, 3.2f,
                        new Vec2(-normal.Y, normal.X), half);
                }
            }
        }
    }
}
