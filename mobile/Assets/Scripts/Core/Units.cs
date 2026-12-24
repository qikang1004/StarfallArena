using System;
using System.Collections.Generic;

namespace Starfall.Mobile.Core
{
    public enum Team { Blue, Red, Neutral }
    public enum UnitKind { Hero, Minion, Tower, Base, Monster, Boss }
    public enum Ability { Q, W, E, R }
    public enum Item { Sword, Book, Gem, Boots, Charm }

    public readonly struct Vec2
    {
        public float X { get; }
        public float Y { get; }
        public Vec2(float x, float y) { X = x; Y = y; }
        public float LengthSquared => X * X + Y * Y;
        public float Length => (float)Math.Sqrt(LengthSquared);
        public Vec2 Normalized => LengthSquared < 0.000001f ? default : this * (1 / Length);
        public static Vec2 operator +(Vec2 a, Vec2 b) => new Vec2(a.X + b.X, a.Y + b.Y);
        public static Vec2 operator -(Vec2 a, Vec2 b) => new Vec2(a.X - b.X, a.Y - b.Y);
        public static Vec2 operator *(Vec2 a, float b) => new Vec2(a.X * b, a.Y * b);
        public static float Distance(Vec2 a, Vec2 b) => (a - b).Length;
        internal static float Dot(Vec2 a, Vec2 b) => a.X * b.X + a.Y * b.Y;
        internal Vec2 OnMap => new Vec2(Math.Clamp(X, -28, 28), Math.Clamp(Y, -20, 20));
    }

    public class Unit
    {
        public UnitKind Kind { get; }
        public Team Team { get; }
        public Vec2 Position { get; internal set; }
        public float Hp { get; internal set; }
        public float MaxHp { get; internal set; }
        public bool IsAlive => Hp > 0;
        public float Respawn { get; internal set; }
        public float Speed { get; internal set; }
        public float AttackDamage { get; internal set; }

        internal Vec2 Home;
        internal Unit Target;
        internal float Range, AttackPeriod, AttackTimer, Slow;
        internal float LaneY;
        internal int Waypoint;
        internal bool Protected;
        internal bool Structure => Kind == UnitKind.Tower || Kind == UnitKind.Base;
        internal float Radius => Structure ? 1.25f : Kind == UnitKind.Minion ? 0.4f : 0.68f;
        internal float MoveSpeed => Speed * (Slow > 0 ? 0.56f : 1);

        internal Unit(UnitKind kind, Team team, Vec2 position, float hp, float damage, float range,
            float period, float speed = 0)
        {
            Kind = kind;
            Team = team;
            Position = Home = position;
            Hp = MaxHp = hp;
            AttackDamage = damage;
            Range = range;
            AttackPeriod = period;
            Speed = speed;
        }

        internal bool CanHit(Unit other) => other != null && other.IsAlive && other.Team != Team && !other.Protected;
        internal bool Near(Vec2 point, float radius) => (Position - point).LengthSquared <= radius * radius;

        internal void WalkTo(Vec2 point, float dt)
        {
            Vec2 delta = point - Position;
            float step = MoveSpeed * dt;
            Position = delta.LengthSquared <= step * step ? point : Position + delta.Normalized * step;
        }

        // Keep timers on their intended tick despite float subtraction rounding.
        internal static float Countdown(float left, float dt) => left <= dt + 0.0001f ? 0 : left - dt;

        internal virtual void Hurt(float amount) => Hp = Math.Max(0, Hp - amount);
    }

    public sealed partial class MobileHero : Unit
    {
        private readonly Dictionary<Ability, float> cooldowns = new Dictionary<Ability, float>(4)
        {
            [Ability.Q] = 0,
            [Ability.W] = 0,
            [Ability.E] = 0,
            [Ability.R] = 0
        };
        private readonly List<Item> items = new List<Item>(6);
        private readonly MatchSimulation match;
        private float shieldTime;
        // In a one-hero-per-side match only the opposing hero can tag this life.
        internal int AssistUntilTick = -1;

        public float Mp { get; private set; } = 600;
        public float MaxMp { get; private set; } = 600;
        public float Power { get; private set; } = 40;
        public int Level { get; private set; } = 1;
        public int Gold { get; private set; } = 500;
        public float Shield { get; private set; }
        public int Xp { get; private set; }
        public int XpToLevel => 120 + Level * 60;
        public int SkillPoints { get; private set; }
        public int Kills { get; internal set; }
        public int Deaths { get; private set; }
        public int Assists { get; internal set; }
        public int Energy { get; private set; }
        public float RecallTime { get; internal set; }
        public IReadOnlyList<Item> Items => items;
        public IDictionary<Ability, float> Cooldowns => cooldowns;

        public MobileHero(Team team, Vec2 start) : this(team, start, null) { }

        internal MobileHero(Team team, Vec2 start, MatchSimulation match)
            : base(UnitKind.Hero, team, start, 1200, 84, 5.7f, 0.8f, 5.6f)
        {
            this.match = match;
            if (match != null) Home = new Vec2(team == Team.Blue ? -25 : 25, 0);
            targets = match == null ? new Unit[1] : match.Units;
        }

        public void Move(Vec2 axis, float dt)
        {
            if (!IsAlive || dt <= 0 || axis.LengthSquared < 0.000001f) return;
            Target = null;
            RecallTime = 0;
            if (axis.LengthSquared > 1) axis = axis.Normalized;
            Position = (Position + axis * (MoveSpeed * dt)).OnMap;
        }

        public void Tick(float dt)
        {
            if (dt <= 0) return;
            for (Ability key = Ability.Q; key <= Ability.R; key++)
                cooldowns[key] = Countdown(cooldowns[key], dt);
            shieldTime = Countdown(shieldTime, dt);
            if (shieldTime == 0) Shield = 0;
            TickStorm(dt);
            if (!IsAlive)
            {
                Respawn = Countdown(Respawn, dt);
                if (Respawn == 0)
                {
                    AssistUntilTick = -1;
                    Position = Home;
                    Hp = MaxHp;
                    Mp = MaxMp;
                }
                return;
            }
            bool home = match != null && Near(Home, 4);
            Hp = Math.Min(MaxHp, Hp + (home ? MaxHp * 0.21f : 2.8f) * dt);
            Mp = Math.Min(MaxMp, Mp + (home ? MaxMp * 0.27f : 6) * dt);
            if (RecallTime > 0)
            {
                RecallTime = Countdown(RecallTime, dt);
                if (RecallTime == 0) Position = Home;
            }
        }

        public void TakeDamage(float amount)
        {
            if (IsAlive && amount > 0) Hurt(amount);
        }

        internal override void Hurt(float amount)
        {
            RecallTime = 0;
            float absorbed = Math.Min(Shield, amount);
            Shield -= absorbed;
            base.Hurt(amount - absorbed);
            if (IsAlive) return;
            Deaths++;
            Respawn = 7;
            Energy = 0;
            AttackTimer = Slow = shieldTime = 0;
            Target = null;
        }

        public void Reward(int gold, int xp)
        {
            Gold += gold;
            Xp += xp;
            while (Level < 12 && Xp >= XpToLevel)
            {
                Xp -= XpToLevel;
                Level++;
                SkillPoints++;
                MaxHp += 98;
                MaxMp += 36;
                if (IsAlive) Hp += 98;
                Mp += 36;
                AttackDamage += 7;
                Power += 14;
                AttackPeriod *= 0.975f;
            }
            if (Level == 12) Xp = 0;
        }

        internal bool Buy(Item item)
        {
            int cost = MatchSimulation.Price(item);
            if (cost <= 0 || Gold < cost || items.Count >= 6 || (item == Item.Boots && items.Contains(item)))
                return false;
            Gold -= cost;
            items.Add(item);
            switch (item)
            {
                case Item.Sword: AttackDamage += 36; break;
                case Item.Book: Power += 70; break;
                case Item.Gem: MaxHp += 360; if (IsAlive) Hp += 360; break;
                case Item.Boots: Speed += 1.1f; break;
                case Item.Charm: MaxMp += 260; Mp += 260; break;
            }
            return true;
        }
    }
}
