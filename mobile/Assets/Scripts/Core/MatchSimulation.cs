using System;
using System.Collections.Generic;

namespace Starfall.Mobile.Core
{
    public enum DamageSource { Attack, Passive, Bolt, Dash, Storm, Guard }

    public readonly struct CombatHit
    {
        public readonly Unit Attacker, Victim;
        public readonly DamageSource Source;
        public readonly float Damage, Absorbed;

        internal CombatHit(Unit attacker, Unit victim, DamageSource source, float damage, float absorbed)
        {
            Attacker = attacker;
            Victim = victim;
            Source = source;
            Damage = damage;
            Absorbed = absorbed;
        }
    }

    public sealed partial class MatchSimulation
    {
        private const int Hz = 30;
        private const float Delta = 1f / Hz;
        private const int WaveTicks = 15 * Hz;
        public const float RecallDuration = 3;
        private readonly List<Unit> units = new List<Unit>(80);
        private readonly Unit blueBase, redBase, blueMid;
        private double remainder;
        private int ticks;

        public MobileHero Player { get; }
        public MobileHero Bot { get; }
        public IReadOnlyList<Unit> Units => units;
        public float Time => (float)ticks / Hz;
        public bool Started { get; private set; }
        private bool paused;
        public bool Paused
        {
            get => paused;
            set { paused = value; if (value) Player.CancelCharge(); }
        }
        public Team? Winner { get; private set; }
        public int PlayerKills => Bot.Deaths;
        public int BotKills => Player.Deaths;
        public event Action<CombatHit> Hit;
        public event Action<Unit, Ability, Vec2> Spell;
        internal bool Running => Started && !Paused && !Winner.HasValue;

        public MatchSimulation(HeroId id = HeroId.Starbud, HeroId opponent = HeroId.Starbud)
        {
            units.Add(Player = new MobileHero(Team.Blue, new Vec2(-3.6f, 3.15f), this, id));
            units.Add(Bot = new MobileHero(Team.Red, new Vec2(2.85f, -2.45f), this, opponent));
            Bot.AttackTimer = 1.5f;
            if (opponent == HeroId.Starbud) Bot.AttackPeriod = 1.1f;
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

        public PurchaseStatus GetPurchaseStatus(Item item, out int missingGold) =>
            Player.GetPurchaseStatus(item, out missingGold);

        public bool Buy(Item item) => Buy(item, out _, out _);
        public bool Buy(Item item, out PurchaseStatus status, out int missingGold) =>
            Player.Buy(item, out status, out missingGold);

        public bool Upgrade(Ability ability) => Running && Player.Upgrade(ability);
        public bool Cast(Ability ability, Vec2 aim, Unit target = null) => Running && Player.Cast(ability, aim, target);
        internal void NotifySpell(Unit caster, Ability ability, Vec2 end) => Spell?.Invoke(caster, ability, end);

        public bool Recall()
        {
            if (!Running || !Player.IsAlive || Player.Rolling || Player.RecallTime > 0) return false;
            StopAttack();
            Player.CancelCharge();
            Player.RecallTime = RecallDuration;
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
            if (!Running || !Player.IsAlive || Player.Rolling || !Player.CanHit(target) || !units.Contains(target)) return false;
            Player.RecallTime = 0;
            Player.Target = target;
            return true;
        }

        public void StopAttack() => Player.Target = null;

        // Presentation only. Extrapolate the unfinished fraction of one simulation tick
        // without changing combat, cooldowns or deterministic fixed-step outcomes.
        public Vec2 PredictPlayerPosition(Vec2 axis)
        {
            if (!Running || !Player.IsAlive || Player.Rolling || Player.IsRooted || Player.IsPulled || axis.LengthSquared < .000001f) return Player.Position;
            if (axis.LengthSquared > 1) axis = axis.Normalized;
            float dt = Math.Clamp((float)remainder, 0, 1) / Hz;
            return Constrain(Player, Player.Position + axis * (Player.MoveSpeed * dt));
        }

        public void Step(float dt, Vec2 axis) => Step(dt, axis, false, null, false);

        internal bool Step(float dt, Vec2 axis, bool attackHeld, Unit selected, bool attackPressed)
        {
            if (!Running || !(dt > 0) || float.IsInfinity(dt)) return false;
            bool moving = axis.LengthSquared >= 0.000001f;
            if (moving)
            {
                StopAttack();
                Player.RecallTime = 0;
            }
            // Accumulate fractional ticks, not rounded frame durations or a clamped frame budget.
            remainder += (double)dt * Hz;
            // A multi-second float (e.g. 6f + 1f / 30) may be just below a whole tick.
            // Keep that tiny deficit in the accumulator rather than dropping the last tick.
            bool advanced = false;
            while (remainder >= 1 - 1e-5 && Running)
            {
                remainder -= 1;
                advanced = true;
                // Sample at the start of each tick, including ticks crossed by a long frame.
                // A short tap gets one chance if joystick movement cleared its chase.
                bool tryTap = attackPressed && Player.Target == null;
                attackPressed = false;
                if (!Player.IsAlive) attackHeld = false;
                else if ((attackHeld || tryTap) && (!moving || Player.AttackTimer == 0))
                {
                    var target = Player.CanHit(selected) ? selected : BestTarget();
                    if (target != null && Player.Near(target.Position, Player.Range + target.Radius))
                        Fire(Player, target);
                    else if (attackHeld && !moving && Player.Target == null && target != null)
                        Attack(target);
                    if (!Running) break;
                }
                Tick(axis);
            }
            return advanced;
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
                unit.RootTime = Unit.Countdown(unit.RootTime, Delta);
                unit.PullTime = Unit.Countdown(unit.PullTime, Delta);
                unit.BurnTime = Unit.Countdown(unit.BurnTime, Delta);
                unit.ControlImmunity = Unit.Countdown(unit.ControlImmunity, Delta);
            }
            bool playerRolling = Player.Rolling, botRolling = Bot.Rolling;
            if (axis.LengthSquared >= .000001f && Player.IsAlive && !playerRolling) Player.LastDirection = axis.Normalized;
            Player.Tick(Delta);
            if (Winner.HasValue) return;
            Bot.Tick(Delta);
            TickEffects();
            if (Winner.HasValue) return;
            if (Player.IsAlive && !playerRolling && Player.RecallTime == 0)
            {
                if (axis.LengthSquared >= 0.000001f) Player.Move(axis, Delta);
                else if (Player.CanHit(Player.Target)) Follow(Player, Player.Target);
                else StopAttack();
            }
            if (Bot.IsAlive && !botRolling && !Winner.HasValue) BotTurn();
            for (int i = 2; i < units.Count && !Winner.HasValue; i++)
            {
                Unit unit = units[i];
                if (unit.Team == Team.Neutral) CampTurn(unit);
                else if (unit.IsAlive)
                {
                    if (unit is SummonedUnit summon) TickSummon(summon);
                    else if (unit.Structure) TowerTurn(unit);
                    else MinionTurn(unit);
                }
            }
            // Never remove targets during damage iteration (including AoE and FX callbacks).
            CleanupUnits();
        }

        internal bool Fire(Unit attacker, Unit victim)
        {
            if (!Running || attacker.AttackTimer > 0 || !attacker.CanHit(victim)) return false;
            if (attacker is MobileHero archer && (archer.Rolling || archer.Charging)) return false;
            attacker.AttackTimer = attacker.AttackPeriod;
            if (attacker is MobileHero hero) hero.BasicAttack(victim);
            else Damage(attacker, victim, attacker.AttackDamage, DamageSource.Attack);
            return true;
        }

        // Only a landed hit may apply its attached debuffs or displacement.
        internal bool Damage(Unit attacker, Unit victim, float amount, DamageSource source)
        {
            if (!Running || !attacker.IsAlive || !attacker.CanHit(victim)) return false;
            if (victim is MobileHero guard && attacker is MobileHero enemy && guard.Kit.Parry(enemy, source)) return false;
            bool magic = source != DamageSource.Attack;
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
            var defender = victim as MobileHero;
            float shield = defender?.Shield ?? 0;
            victim.Hurt(amount);
            if (attacker is MobileHero && victim is MobileHero opponent && victim.Hp < before)
                opponent.AssistUntilTick = ticks + 6 * Hz;
            if (attacker is MobileHero dealer)
            {
                dealer.CombatTime = 4;
                if (source != DamageSource.Attack) dealer.Kit.OnSkillHit(victim, source);
                if (victim is MobileHero receiver && receiver.IsAlive) receiver.Kit.OnHeroHit(source);
            }
            if (!victim.IsAlive) Killed(attacker, victim);
            Hit?.Invoke(new CombatHit(attacker, victim, source, before - victim.Hp, shield - (defender?.Shield ?? 0)));
            return true;
        }

        private void Killed(Unit attacker, Unit victim)
        {
            victim.Target = null;
            Player.Kit.OnDeath(victim);
            Bot.Kit.OnDeath(victim);
            if (victim is SummonedUnit) return;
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
