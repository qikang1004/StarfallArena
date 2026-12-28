namespace Starfall.Mobile.Core
{
    public sealed partial class MatchSimulation
    {
        private bool retreating;

        private void Wave()
        {
            int wave = ticks / WaveTicks;
            for (int y = -14; y <= 14; y += 14)
                for (int i = 0; i < 3; i++)
                    for (int dir = -1; dir <= 1; dir += 2)
                    {
                        Team team = dir == 1 ? Team.Blue : Team.Red;
                        bool ranged = i == 2;
                        float lane = y + (ranged ? 0 : i == 0 ? -0.55f : 0.55f);
                        Vec2 spawn = wave == 0 ? new Vec2(-dir * (5 + i * 1.15f), lane)
                            : new Vec2(-dir * (23 + i * 0.85f), lane * 0.14f);
                        units.Add(new Unit(UnitKind.Minion, team, spawn, (ranged ? 205 : 305) + wave * 9,
                            ranged ? 38 : 27, ranged ? 4.15f : 1, 1.06f, 3.1f)
                        { Waypoint = wave == 0 ? 1 : 0, LaneY = lane });
                    }
        }

        private Unit Nearest(Unit source, float range, bool preferMinions = false, bool includeCamps = false)
        {
            Unit result = null;
            float best = float.MaxValue;
            for (int i = 0; i < units.Count; i++)
            {
                Unit unit = units[i];
                if (!source.CanHit(unit) || (!includeCamps && unit.Team == Team.Neutral)) continue;
                float distance = (unit.Position - source.Position).LengthSquared;
                if (distance > range * range) continue;
                if (preferMinions && unit.Kind == UnitKind.Minion) distance -= range * range;
                if (distance >= best) continue;
                result = unit;
                best = distance;
            }
            return result;
        }

        private void Follow(Unit unit, Unit enemy)
        {
            if (unit.Near(enemy.Position, unit.Range + enemy.Radius)) Fire(unit, enemy);
            else unit.WalkTo(enemy.Position, Delta, this);
        }

        private void MinionTurn(Unit unit)
        {
            if (ticks % 8 == 1 || !unit.CanHit(unit.Target) || !unit.Near(unit.Target.Position, 5.75f))
                unit.Target = Nearest(unit, 5.75f, preferMinions: true);
            if (unit.Target != null)
            {
                Follow(unit, unit.Target);
                return;
            }
            int dir = unit.Team == Team.Blue ? 1 : -1;
            Vec2 point = unit.Waypoint == 2 ? new Vec2(dir * 25, 0)
                : new Vec2((unit.Waypoint == 0 ? -16 : 16) * dir, unit.LaneY);
            unit.WalkTo(point, Delta, this);
            if (unit.Waypoint < 2 && unit.Near(point, 0.15f)) unit.Waypoint++;
        }

        private void TowerTurn(Unit tower)
        {
            if (tower.AttackTimer > 0) return;
            Unit target = Nearest(tower, tower.Range, preferMinions: true);
            if (target != null) Fire(tower, target);
        }

        private void CampTurn(Unit camp)
        {
            if (!camp.IsAlive)
            {
                camp.Respawn = Unit.Countdown(camp.Respawn, Delta);
                if (camp.Respawn > 0) return;
                camp.Hp = camp.MaxHp;
                camp.Position = camp.Home;
            }
            if (!camp.CanHit(camp.Target) || !camp.Target.Near(camp.Home, 8.5f))
            {
                camp.Target = null;
                if (Player.IsAlive && Player.Near(camp.Home, 3.5f)) camp.Target = Player;
                else if (Bot.IsAlive && Bot.Near(camp.Home, 3.5f)) camp.Target = Bot;
            }
            if (camp.Target != null) Follow(camp, camp.Target);
            else if (!camp.Near(camp.Home, 0.1f)) camp.WalkTo(camp.Home, Delta, this);
            else camp.Hp = System.Math.Min(camp.MaxHp, camp.Hp + 4);
        }

        private void BotTurn()
        {
            if (Bot.SkillPoints > 0)
            {
                // Rotate Q/W/E/R, including when one reward grants several levels.
                int spent = Bot.Level - 1 - Bot.SkillPoints;
                Bot.Upgrade((Ability)(spent % 4));
            }
            if (Bot.Hp < Bot.MaxHp * 0.23f || Bot.Mp < 35) retreating = true;
            if (retreating)
            {
                Bot.CancelCharge();
                Bot.Target = null;
                if (Bot.Hp > Bot.MaxHp * 0.9f && Bot.Mp > 200) retreating = false;
                else
                {
                    if (!Bot.Near(Bot.Home, 3))
                    {
                        if (Bot.Id == HeroId.Ember && Bot.Near(Player.Position, 6) || Bot.Id == HeroId.Tide || Bot.Id == HeroId.Dusk)
                            Bot.Cast(Ability.W, Bot.Position);
                        if (Bot.CanReturn && Vec2.Distance(Bot.ReturnPoint, Bot.Home) < Vec2.Distance(Bot.Position, Bot.Home))
                            Bot.Cast(Ability.E, Bot.ReturnPoint);
                        Bot.WalkTo(Bot.Home, Delta, this);
                    }
                    return;
                }
            }
            Unit objective = blueMid.IsAlive ? blueMid : blueBase;
            if (ticks % 9 == 1 || !Bot.CanHit(Bot.Target))
            {
                bool hunt = Bot.Id == HeroId.Dusk && Player.Hp < Player.MaxHp * .44f && Bot.CanPay(Ability.R);
                bool duel = Player.IsAlive && Bot.Near(Player.Position, hunt ? Bot.SkillRange(Ability.R) : 8) && !Player.Near(blueBase.Position, 4);
                Bot.Target = duel ? Player : Nearest(Bot, 7.5f) ?? objective;
                if (!duel && Bot.Near(blueBase.Position, 7) && !blueMid.IsAlive) Bot.Target = blueBase;
                if (Bot.Id == HeroId.Gale && Bot.CanHit(Bot.Marked) && Bot.Near(Bot.Marked.Position, 9)) Bot.Target = Bot.Marked;
                if (Player.Clone != null && Player.Clone.IsAlive && Bot.Near(Player.Clone.Position, 4.5f)) Bot.Target = Player.Clone;
                if (Bot.Near(Bot.Target.Position, 11.5f)) DecideSkill(Bot.Target);
            }
            if (Bot.Id == HeroId.Gale && Bot.Target == Player && Bot.Near(Player.Position, 4.6f) && !Bot.IsRooted)
            {
                Fire(Bot, Player);
                Bot.WalkTo(Bot.Home, Delta, this);
                return;
            }
            if (!Bot.CanHit(Bot.Target)) return;
            // Stage outside turret range until the wave arrives rather than tanking every shot.
            if (Bot.Target == objective && Bot.Near(objective.Position, objective.Range + 1.2f) &&
                Nearest(objective, objective.Range, preferMinions: true)?.Kind != UnitKind.Minion)
            {
                Bot.WalkTo(objective.Position + new Vec2(objective.Range + 1, 0), Delta, this);
                return;
            }
            Follow(Bot, Bot.Target);
        }
    }
}
