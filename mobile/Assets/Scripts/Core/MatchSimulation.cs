using System;
using System.Collections.Generic;

namespace Starfall.Mobile.Core
{
    public sealed partial class MatchSimulation
    {
        private const int Hz = 30;
        private const float Delta = 1f / Hz;
        private const int WaveTicks = 15 * Hz;
        private readonly List<Unit> units = new List<Unit>(80);
        private readonly Unit blueBase, redBase, blueMid;
        private double remainder;
        private int ticks;

        public MobileHero Player { get; }
        public MobileHero Bot { get; }
        public IReadOnlyList<Unit> Units => units;
        public float Time => (float)ticks / Hz;
        public bool Started { get; private set; }
        public bool Paused { get; set; }
        public Team? Winner { get; private set; }
        public int PlayerKills => Bot.Deaths;
        public int BotKills => Player.Deaths;
        public event Action<Unit, Unit, float> Hit;
        public event Action<Unit, Ability, Vec2> Spell;
        internal bool Running => Started && !Paused && !Winner.HasValue;

        public MatchSimulation()
        {
            units.Add(Player = new MobileHero(Team.Blue, new Vec2(-3.6f, 3.15f), this));
            units.Add(Bot = new MobileHero(Team.Red, new Vec2(2.85f, -2.45f), this));
            Bot.AttackTimer = 1.5f;
            Bot.AttackPeriod = 1.1f;
            units.Add(blueBase = Fortress(Player));
            units.Add(redBase = Fortress(Bot));
            for (int y = -14; y <= 14; y += 14)
            {
                var tower = new Unit(UnitKind.Tower, Team.Blue, new Vec2(-16, y), 1660, 156, 7.45f, 1.1f);
                if (y == 0) blueMid = tower;
                units.Add(tower);
                units.Add(new Unit(UnitKind.Tower, Team.Red, new Vec2(16, y), 1660, 156, 7.45f, 1.1f));
            }
            for (int sign = -1; sign <= 1; sign += 2)
            {
                units.Add(new Unit(UnitKind.Monster, Team.Neutral, new Vec2(-9, sign * 7), 510, 51, 1.6f, 1, 3.2f));
                units.Add(new Unit(UnitKind.Monster, Team.Neutral, new Vec2(9, sign * 7), 510, 51, 1.6f, 1, 3.2f));
                units.Add(new Unit(UnitKind.Boss, Team.Neutral, new Vec2(0, sign * 9), 1850, 112, 3.9f, 1, 2.45f));
            }
            Wave();
        }

        // Breaking any one lane exposes that side's base. Backdooring an intact team is not a win.
        private static Unit Fortress(MobileHero hero) =>
            new Unit(UnitKind.Base, hero.Team, hero.Home, 2800, 108, 6.2f, 1.15f) { Protected = true };

        public void Start() => Started = true;

        public static int Price(Item item) => item switch
        {
            Item.Sword => 350,
            Item.Book => 420,
            Item.Gem => 310,
            Item.Boots => 260,
            Item.Charm => 220,
            _ => 0
        };

        public bool Buy(Item item) => !Winner.HasValue && Player.Buy(item);
        public bool Upgrade(Ability ability) => Running && Player.Upgrade(ability);
        public bool Cast(Ability ability, Vec2 aim) => Running && Player.Cast(ability, aim, Bot);
        internal void NotifySpell(Unit caster, Ability ability, Vec2 end) => Spell?.Invoke(caster, ability, end);

        public bool Recall()
        {
            if (!Running || !Player.IsAlive || Player.RecallTime > 0) return false;
            StopAttack();
            Player.RecallTime = 3;
            return true;
        }

        public Unit BestTarget()
        {
            if (!Player.IsAlive || Winner.HasValue) return null;
            return Nearest(Player, 10) ?? Nearest(Player, 6, includeCamps: true);
        }

        public bool Attack() => Attack(BestTarget());
        public bool Attack(Unit target)
        {
            if (!Running || !Player.IsAlive || !Player.CanHit(target) || !units.Contains(target)) return false;
            Player.RecallTime = 0;
            Player.Target = target;
            return true;
        }

        public void StopAttack() => Player.Target = null;

        // Presentation only. Extrapolate the unfinished fraction of one simulation tick
        // without changing combat, cooldowns or deterministic fixed-step outcomes.
        public Vec2 PredictPlayerPosition(Vec2 axis)
        {
            if (!Running || !Player.IsAlive || axis.LengthSquared < .000001f) return Player.Position;
            if (axis.LengthSquared > 1) axis = axis.Normalized;
            float dt = Math.Clamp((float)remainder, 0, 1) / Hz;
            return (Player.Position + axis * (Player.MoveSpeed * dt)).OnMap;
        }

        public void Step(float dt, Vec2 axis)
        {
            if (!Running || !(dt > 0) || float.IsInfinity(dt)) return;
            if (axis.LengthSquared >= 0.000001f)
            {
                StopAttack();
                Player.RecallTime = 0;
            }
            // Accumulate fractional ticks, not rounded frame durations or a clamped frame budget.
            remainder += (double)dt * Hz;
            // A multi-second float (e.g. 6f + 1f / 30) may be just below a whole tick.
            // Keep that tiny deficit in the accumulator rather than dropping the last tick.
            while (remainder >= 1 - 1e-5 && Running)
            {
                remainder -= 1;
                Tick(axis);
            }
        }

        private void Tick(Vec2 axis)
        {
            ticks++;
            if (ticks % WaveTicks == 0) Wave();
            if (ticks % Hz == 0)
            {
                Player.Reward(3, 0);
                Bot.Reward(3, 0);
            }
            for (int i = 0; i < units.Count; i++)
            {
                Unit unit = units[i];
                unit.AttackTimer = Unit.Countdown(unit.AttackTimer, Delta);
                unit.Slow = Unit.Countdown(unit.Slow, Delta);
            }
            Player.Tick(Delta);
            if (Winner.HasValue) return;
            Bot.Tick(Delta);
            if (Winner.HasValue) return;
            if (Player.IsAlive && Player.RecallTime == 0)
            {
                if (axis.LengthSquared >= 0.000001f) Player.Move(axis, Delta);
                else if (Player.CanHit(Player.Target)) Follow(Player, Player.Target);
                else StopAttack();
            }
            if (Bot.IsAlive && !Winner.HasValue) BotTurn();
            for (int i = 2; i < units.Count && !Winner.HasValue; i++)
            {
                Unit unit = units[i];
                if (unit.Team == Team.Neutral) CampTurn(unit);
                else if (unit.IsAlive)
                {
                    if (unit.Structure) TowerTurn(unit);
                    else MinionTurn(unit);
                }
            }
            // Never remove targets during damage iteration (including AoE and FX callbacks).
            for (int i = units.Count - 1; i >= 0 && units[i].Kind == UnitKind.Minion; i--)
                if (!units[i].IsAlive) units.RemoveAt(i);
        }

        internal bool Fire(Unit attacker, Unit victim)
        {
            if (!Running || attacker.AttackTimer > 0 || !attacker.CanHit(victim)) return false;
            attacker.AttackTimer = attacker.AttackPeriod;
            Damage(attacker, victim, attacker.AttackDamage, false);
            return true;
        }

        internal void Damage(Unit attacker, Unit victim, float amount, bool magic)
        {
            if (!Running || !attacker.CanHit(victim)) return;
            if (attacker.Kind == UnitKind.Minion && victim.Kind == UnitKind.Hero) amount *= .5f;
            if (victim.Structure && magic) amount *= 0.52f;
            if (victim.Kind == UnitKind.Tower) amount *= 0.8f;
            if (victim is MobileHero hero)
            {
                float resistance = magic ? 18 + 2 * (hero.Level - 1) : 22 + 3 * (hero.Level - 1);
                amount *= 100 / (100 + resistance);
            }
            if (victim.Team == Team.Neutral) victim.Target = attacker;
            float before = victim.Hp;
            victim.Hurt(amount);
            if (attacker is MobileHero && victim is MobileHero opponent && victim.Hp < before)
                opponent.AssistUntilTick = ticks + 6 * Hz;
            if (!victim.IsAlive) Killed(attacker, victim);
            Hit?.Invoke(attacker, victim, before - victim.Hp);
        }

        private void Killed(Unit attacker, Unit victim)
        {
            victim.Target = null;
            if (victim.Kind == UnitKind.Tower)
                (victim.Team == Team.Blue ? blueBase : redBase).Protected = false;
            if (victim.Kind == UnitKind.Base) Winner = attacker.Team;
            if (victim.Team == Team.Neutral) victim.Respawn = victim.Kind == UnitKind.Boss ? 60 : 24;
            if (attacker.Team == Team.Neutral) return;
            MobileHero hero = attacker.Team == Team.Blue ? Player : Bot;
            bool assist = attacker != hero && victim is MobileHero opponent && ticks <= opponent.AssistUntilTick;
            if (victim.Kind == UnitKind.Hero && attacker == hero) hero.Kills++;
            if (assist) hero.Assists++;
            if (attacker != hero && !assist && !victim.Structure && !hero.Near(victim.Position, 9)) return;
            (int gold, int xp) = victim.Kind switch
            {
                UnitKind.Hero => (300, 260),
                UnitKind.Minion => (52, 66),
                UnitKind.Tower => (240, 230),
                UnitKind.Base => (500, 300),
                UnitKind.Monster => (112, 124),
                _ => (420, 425)
            };
            hero.Reward(attacker == hero || victim.Structure ? gold : (int)(gold * 0.55f + 0.5f), xp);
        }
    }
}
