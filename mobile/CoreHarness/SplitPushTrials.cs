using System;
using System.Linq;
using Starfall.Mobile.Core;

internal static class SplitPushTrials
{
    private const int SampleTicks = 300 * 30;
    private static readonly Item[] Build = { Item.Book, Item.Sword, Item.Book, Item.Sword, Item.Book, Item.Gem };

    internal static void Run()
    {
        Console.WriteLine("lane,player,opponent,arrived,allyWaveAtTower,redTowerLane,redTowerTick,blueTowerLane,blueTowerTick," +
            "botSideTargetTicks,botSideHits,botDefenceTicks,sideCoverTicks,botChanges,finish,winner,peakUnits,peakEffects," +
            "firstSideHitLane,firstSideHitTick,extendedFinish,extendedWinner");
        foreach (int lane in new[] { 14, -14, 0 })
        foreach (HeroId hero in Enum.GetValues(typeof(HeroId)))
        foreach (HeroId bot in Enum.GetValues(typeof(HeroId)))
        {
            string row = Trial(lane, hero, bot);
            if (row != Trial(lane, hero, bot)) throw new InvalidOperationException($"Split push diverged: {row}");
            Console.WriteLine(row);
        }
    }

    private static string Trial(int lane, HeroId hero, HeroId bot)
    {
        var game = new MatchSimulation(hero, bot);
        var player = game.Player;
        var tower = game.Units.Single(u => u.Kind == UnitKind.Tower && u.Team == Team.Red && u.Position.Y == lane);
        var crystal = game.Units.Single(u => u.Kind == UnitKind.Base && u.Team == Team.Red);
        var sides = game.Units.Where(u => u.Kind == UnitKind.Tower && u.Team == Team.Blue && u.Position.Y != 0).ToArray();
        Unit previous = null;
        int redTick = 0, blueTick = 0, tick = 0, changes = 0, sideTargets = 0, sideHits = 0, firstHit = 0;
        int defence = 0, arrived = 0, wave = 0, sideCover = 0, peakUnits = 0, peakEffects = 0;
        float? redLane = null, blueLane = null, hitLane = null;
        game.Hit += hit =>
        {
            Unit v = hit.Victim;
            if (v.Kind != UnitKind.Tower) return;
            if (v.Team == Team.Blue && v.Position.Y != 0 && hit.Attacker == game.Bot && hit.Damage > 0)
            {
                if (sideHits == 0) { hitLane = v.Position.Y; firstHit = tick; }
                sideHits++;
            }
            if (v.IsAlive) return;
            if (v.Team == Team.Red && redLane == null) { redLane = v.Position.Y; redTick = tick; }
            if (v.Team == Team.Blue && blueLane == null) { blueLane = v.Position.Y; blueTick = tick; }
        };
        game.Start();
        Vec2 axis = default;
        void Advance()
        {
            tick++;
            if ((tick - 1) % 6 == 0) axis = Decide(game, lane, tower, crystal);
            game.Step(1f / 30, axis);
        }
        while (!game.Winner.HasValue && tick < SampleTicks)
        {
            Advance();
            peakUnits = Math.Max(peakUnits, game.Units.Count);
            peakEffects = Math.Max(peakEffects, game.Effects.Count);
            if (arrived == 0 && player.IsAlive && Math.Abs(player.Position.Y - lane) <= 1) arrived = tick;
            if (tower.IsAlive)
            {
                if (wave == 0 && Covered(game, tower)) wave = tick;
                if (game.Bot.IsAlive && game.Bot.Near(tower.Position, tower.Range)) defence++;
            }
            if (blueTick == 0 && (Covered(game, sides[0]) || Covered(game, sides[1]))) sideCover++;
            var target = game.Bot.Target;
            if (!game.Bot.IsAlive || target?.Kind != UnitKind.Tower) continue;
            if (target.Position.Y != 0) sideTargets++;
            if (previous != null && previous != target) changes++;
            previous = target;
        }
        if (peakUnits >= 160 || peakEffects >= 32) throw new InvalidOperationException("Resource limits exceeded");
        // Keep the five-minute result intact when following up on a slow match.
        string sample = string.Join(",", lane, hero, bot, arrived, wave, redLane, redTick, blueLane, blueTick, sideTargets,
            sideHits, defence, sideCover, changes, tick, game.Winner?.ToString() ?? "Timeout", peakUnits, peakEffects,
            hitLane, firstHit);
        while (!game.Winner.HasValue && tick < 3 * SampleTicks) Advance();
        if (game.Winner.HasValue)
        {
            int breach = game.Winner == Team.Blue ? redTick : blueTick;
            if (breach == 0 || breach >= tick) throw new InvalidOperationException("Crystal fell before the first tower");
        }
        return sample + $",{tick},{game.Winner?.ToString() ?? "Timeout"}";
    }

    private static bool Covered(MatchSimulation game, Unit tower)
    {
        for (int i = 0; i < game.Units.Count; i++)
        {
            Unit u = game.Units[i];
            if (u.Kind == UnitKind.Minion && u.Team != tower.Team && u.IsAlive && u.Near(tower.Position, tower.Range))
                return true;
        }
        return false;
    }

    private static Vec2 Decide(MatchSimulation game, int lane, Unit tower, Unit crystal)
    {
        var p = game.Player;
        if (!p.IsAlive) return default;
        if (p.Items.Count < Build.Length) game.Buy(Build[p.Items.Count]);
        // Rejoin the lane after respawning. Leave both waves and all spawn positions intact.
        if (tower.IsAlive && Math.Abs(lane - p.Position.Y) > 1 && p.Position.X < 8)
            return new Vec2(Math.Max(-4 - p.Position.X, 0), lane - p.Position.Y).Normalized;

        Unit target = tower.IsAlive ? tower : crystal;
        float best = 8;
        foreach (var u in game.Units)
        {
            if (u.Team != Team.Red || !u.IsAlive || (u.Kind != UnitKind.Minion && u != game.Bot)) continue;
            if (tower.IsAlive && Math.Abs(u.Position.Y - lane) > 4) continue;
            float d = Vec2.Distance(p.Position, u.Position);
            if (d < best) { best = d; target = u; }
        }
        if (!tower.IsAlive && p.Near(crystal.Position, 9)) target = crystal;
        game.Attack(target);
        if (p.Near(target.Position, 9))
        {
            game.Cast(Ability.Q, target.Position);
            game.Cast(Ability.R, target.Position);
            game.Cast(Ability.W, p.Position);
        }
        return default;
    }
}
