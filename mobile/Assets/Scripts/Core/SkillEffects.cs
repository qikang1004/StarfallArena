using System;
using System.Collections.Generic;

namespace Starfall.Mobile.Core
{
    public enum EffectKind
    {
        Bounce, Detonate, Portal, Blink, Starfall, Slash, Counter, Pursuit, Fox, Fire,
        Orb, Water, Spring, Current, Whirlpool, Arrow, Volley, Rock, Root, Quake,
        Blades, Swap, Hunt, Heal, Parry, Shot, WindShot, Gust, Windstorm, FullDraw, Roll
    }

    // One-shot visual events have no influence over simulation lifetime or damage.
    public readonly struct SkillCue
    {
        public readonly EffectKind Kind;
        public readonly MobileHero Owner;
        public readonly Vec2 Start, End;
        public readonly float Radius;
        public readonly Unit Target;
        internal SkillCue(EffectKind kind, MobileHero owner, Vec2 start, Vec2 end, float radius, Unit target)
        {
            Kind = kind; Owner = owner; Start = start; End = end; Radius = radius; Target = target;
        }
    }

    public sealed class SkillEffect
    {
        public EffectKind Kind { get; internal set; }
        public MobileHero Owner { get; internal set; }
        public Unit Target { get; internal set; }
        public Vec2 Start { get; internal set; }
        public Vec2 End { get; internal set; }
        public Vec2 Position { get; internal set; }
        public Vec2 Focus { get; internal set; }
        public float Radius { get; internal set; }
        public float Age { get; internal set; }
        public float Duration { get; internal set; }
        public float Next { get; internal set; }
        public int Count { get; internal set; }
        internal float Power;
        internal bool Finished, Enhanced;
        internal Unit ParriedBy;
        internal readonly HashSet<Unit> Hits = new HashSet<Unit>();
        internal bool Due => Age + .0001f >= Next;
        internal bool Expired => Age + .0001f >= Duration;
        internal bool Travel(float speed, float dt)
        {
            Vec2 delta = End - Position;
            bool arrived = delta.Length <= dt * speed + .0001f;
            Position = arrived ? End : Position + delta.Normalized * (dt * speed);
            return arrived;
        }
    }

    public sealed partial class MatchSimulation
    {
        private readonly List<SkillEffect> effects = new List<SkillEffect>(24);
        private readonly Stack<SkillEffect> freeEffects = new Stack<SkillEffect>(24);
        public IReadOnlyList<SkillEffect> Effects => effects;
        public event Action<SkillCue> Cue;
        internal void Emit(EffectKind kind, MobileHero owner, Vec2 from, Vec2 to, float radius, Unit target = null) =>
            Cue?.Invoke(new SkillCue(kind, owner, from, to, radius, target));

        internal SkillEffect SpawnEffect(MobileHero owner, EffectKind kind, Vec2 from, Vec2 to,
            float duration, float radius, float power, Unit target = null)
        {
            var e = freeEffects.Count == 0 ? new SkillEffect() : freeEffects.Pop();
            e.Owner = owner;
            e.Kind = kind;
            e.Position = e.Start = from;
            e.Focus = e.End = to;
            e.Duration = duration;
            e.Radius = radius;
            e.Power = power;
            e.Target = target;
            e.Age = e.Next = e.Count = 0;
            e.Finished = e.Enhanced = false;
            effects.Add(e);
            return e;
        }

        internal void CancelOwned(MobileHero hero)
        {
            for (int i = 0; i < effects.Count; i++)
                if (effects[i].Owner == hero) effects[i].Finished = true;
            for (int i = 0; i < units.Count; i++)
                if (units[i] is SummonedUnit summoned && summoned.Owner == hero) summoned.Hp = 0;
        }

        private void TickEffects()
        {
            // Effects created by a hit start on the next step. Never remove during a hit callback.
            int count = effects.Count;
            for (int i = 0; i < count && Running; i++)
            {
                var effect = effects[i];
                if (effect.Finished || !effect.Owner.IsAlive) continue;
                effect.Age += Delta;
                effect.Owner.Kit.Step(effect, Delta);
                if (effect.Expired) effect.Finished = true;
            }
            for (int i = effects.Count - 1; i >= 0; i--)
            {
                var effect = effects[i];
                if (!effect.Finished) continue;
                effects.RemoveAt(i);
                effect.Target = null;
                effect.ParriedBy = null;
                effect.Owner = null;
                effect.Hits.Clear();
                if (freeEffects.Count < 32) freeEffects.Push(effect);
            }
        }
    }
}
