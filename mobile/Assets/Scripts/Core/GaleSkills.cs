using System;

namespace Starfall.Mobile.Core
{
    public sealed partial class MobileHero
    {
        public const float RollDuration = .3f;
        public const int VolleyCount = 5;
        public const float FirstVolley = .36f, VolleyInterval = .34f;
        public bool Rolling => rollRemaining > 0;
        public float RollProgress => Rolling ? 1 - rollRemaining / RollDuration : 0;
        public Vec2 RollOrigin { get; private set; }
        private float rollRemaining;

        // Both the preview and each volley check the mark against the original lock area.
        internal Vec2 VolleyFocus(Vec2 center) => Marked != null && Marked.IsAlive && Marked.Near(center, Skill(Ability.R).Radius)
            ? Marked.Position : center;

        private sealed class Gale : Executor
        {
            private float decay, secondArrow, haste;
            private Vec2 landing, lastPosition;
            public Gale(MobileHero hero) : base(hero) { }
            public override int Cap => 4;
            public override void Tick(float dt)
            {
                if (hero.Rolling) Roll(dt);
                if (hero.Energy == 0 || hero.CombatTime > 0) { decay = 0; return; }
                decay += dt;
                if (decay >= .8f) { hero.Energy--; decay = 0; }
            }

            // Recheck the sweep each tick so a newly raised wall can stop the roll.
            // Displacement and hard control interrupt it without granting a double shot.
            private void Roll(float dt)
            {
                if (hero.IsRooted || hero.IsPulled || !hero.Near(lastPosition, .001f))
                {
                    hero.rollRemaining = 0;
                    return;
                }
                hero.rollRemaining = Countdown(hero.rollRemaining, dt);
                var next = hero.Rolling ? hero.RollOrigin + (landing - hero.RollOrigin) * hero.RollProgress : landing;
                lastPosition = hero.Position = Game.Constrain(hero, next);
                if (hero.Rolling && hero.Near(next, .001f)) return;
                hero.rollRemaining = hero.AttackTimer = 0;
                hero.DoubleShotTime = 4;
                Cue(EffectKind.Roll, hero.RollOrigin, Here, hero.Skill(Ability.E).Radius);
            }

            public override void Reset() => hero.rollRemaining = decay = secondArrow = haste = 0;
            public override void OnDeath(Unit victim)
            {
                if (victim != hero.Marked) return;
                hero.ClearMark();
                hero.cooldowns[Ability.W] *= .5f;
            }
            public override void Attack(Unit target)
            {
                if (target == hero.Marked) hero.AttackTimer *= 1 - haste;
                bool strong = Spend();
                Cue(strong ? EffectKind.Gust : EffectKind.WindShot, Here, target.Position, strong ? .85f : .42f, target);
                bool landed = Hit(target, hero.AttackDamage * (strong ? 1.75f : 1), DamageSource.Attack);
                if (!hero.IsAlive) return;
                if (landed && !strong) Gain();
                if (hero.DoubleShotTime <= 0) return;
                hero.DoubleShotTime = 0;
                Effect(EffectKind.Shot, Here, target.Position, .14f, .48f, secondArrow, target);
            }
            public override void Execute(Ability slot, Vec2 end, Unit target, float power)
            {
                float radius = hero.Skill(slot).Radius;
                switch (slot)
                {
                    case Ability.Q:
                        var arrow = Effect(EffectKind.Arrow, Here, end, 1, radius, power * (1 + .95f * hero.Charge));
                        arrow.Enhanced = hero.Charge >= 1;
                        break;
                    case Ability.W:
                        hero.Marked = target;
                        hero.MarkTime = hero.Skill(slot).MarkDuration;
                        haste = power;
                        break;
                    case Ability.E:
                        hero.RollOrigin = lastPosition = Here;
                        landing = end;
                        hero.rollRemaining = RollDuration;
                        secondArrow = power;
                        break;
                    case Ability.R:
                        var rain = Effect(EffectKind.Volley, end, end, FirstVolley + (VolleyCount-1) * VolleyInterval, radius, power);
                        rain.Next = FirstVolley;
                        rain.Focus = hero.VolleyFocus(end);
                        break;
                }
            }
            public override void Step(SkillEffect e, float dt)
            {
                switch (e.Kind)
                {
                    case EffectKind.Arrow:
                        var previous = e.Position;
                        e.Finished = e.Travel(26, dt);
                        for (int i = 0; i < Units.Count && hero.IsAlive; i++)
                        {
                            var u = Units[i];
                            if (hero.CanHit(u) && Along(u, previous, e.Position, e.Radius + u.Radius) && e.Hits.Add(u)) Hit(u, e.Power);
                        }
                        break;
                    case EffectKind.Shot:
                        if (!hero.CanHit(e.Target) || !Game.Contains(e.Target) || !hero.Near(e.Target.Position, hero.Range + e.Target.Radius + .75f)) { e.Finished = true; break; }
                        e.End = e.Target.Position;
                        e.Position = e.Start + (e.End - e.Start) * Math.Min(1, e.Age / e.Duration);
                        if (e.Expired)
                        {
                            Cue(EffectKind.Shot, e.Start, e.End, .55f, e.Target);
                            Hit(e.Target, e.Power, DamageSource.Attack);
                        }
                        break;
                    case EffectKind.Volley:
                        e.Focus = hero.VolleyFocus(e.End);
                        if (!e.Due) break;
                        bool final = ++e.Count == VolleyCount;
                        Cue(final ? EffectKind.Windstorm : EffectKind.Volley, e.Focus, e.Focus, VolleyRadius);
                        Burst(e.Focus, VolleyRadius, e.Power);
                        e.Next += VolleyInterval;
                        if (final) e.Finished = true;
                        break;
                }
            }
        }
    }
}
