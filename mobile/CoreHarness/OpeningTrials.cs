using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Starfall.Mobile.Core;

internal static class OpeningTrials
{
    private static readonly (string Name, Item[] Items)[] Openings =
    {
        ("Book", new[] { Item.Book }),
        ("Sword", new[] { Item.Sword }),
        ("Gem", new[] { Item.Gem }),
        ("Boots+Charm", new[] { Item.Boots, Item.Charm })
    };

    private static readonly Item[] FollowUp = { Item.Sword, Item.Book, Item.Sword, Item.Book, Item.Gem };
    private enum Strategy { Original, EmberNoW, GaleWithE, TideLateBuy, TideProtectAlly }

    internal static void Run()
    {
        var lines = Collect();
        if (!lines.SequenceEqual(Collect()))
            throw new InvalidOperationException("Opening trials diverged on the second run");
        foreach (string line in lines) Console.WriteLine(line);
        Console.WriteLine("Opening trials PASS: 24 baseline combinations, four variants and isolated checks matched on both runs");
    }

    private static List<string> Collect()
    {
        var lines = new List<string>
        {
            "Opponent=Starbud (red); fixed 0.25s decisions; ticks at 30Hz; '-' means did not occur.",
            "midObservedTick uses decision-end sampling. Hit, death, and tower-loss ticks use combat events.",
            "firstWaveClearedTick covers the full initial red wave across all lanes. Kills/deaths are the blue hero's.",
            "hero,opening,startGold,firstWaveClearedTick,firstFollowUpTick,redMidObservedTick,redFirstTowerTick,blueFirstTowerTick,firstBlueKillTick,firstBlueDeathTick,redCrystalHitTick,blueCrystalHitTick,finishTick,winner,kills,deaths"
        };
        var rows = new Dictionary<(HeroId, string), Trial>();
        foreach (HeroId hero in Enum.GetValues(typeof(HeroId)))
        {
            foreach (var opening in Openings)
            {
                var trial = Play(hero, opening, Strategy.Original);
                rows.Add((hero, opening.Name), trial);
                lines.Add(trial.Summary());
            }
        }

        lines.Add("Focus: survivalFromBreach is the first alive stretch after breaching, capped at the end of the match.");
        lines.Add("Focus: tower shares=actual HP lost by player attack/other player damage/blue minions/other.");
        lines.Add(rows[(HeroId.Ember, "Sword")].Focus());
        lines.Add(Play(HeroId.Ember, Openings[1], Strategy.EmberNoW).Focus());
        lines.Add(EmberIsolated(Ability.Q));
        lines.Add(EmberIsolated(Ability.R));
        lines.Add(rows[(HeroId.Gale, "Sword")].Focus());
        lines.Add(rows[(HeroId.Gale, "Gem")].Focus());
        lines.Add(Play(HeroId.Gale, Openings[1], Strategy.GaleWithE).Focus());
        lines.Add(GaleParry());
        lines.Add(rows[(HeroId.Tide, "Book")].Focus());
        lines.Add(rows[(HeroId.Tide, "Boots+Charm")].Focus());
        lines.Add(Play(HeroId.Tide, Openings[3], Strategy.TideLateBuy).Focus());
        lines.Add(Play(HeroId.Tide, Openings[3], Strategy.TideProtectAlly).Focus());
        lines.Add("Tide Heal cues count positive healing applications. Effective and overflow amounts have no event.");
        lines.Add("Gale Shot cues count extra-arrow resolution attempts. Invalidated extra arrows lack an outcome event. No parry coverage against Starbud.");
        return lines;
    }

    private static Trial Play(HeroId hero, (string Name, Item[] Items) opening, Strategy strategy)
    {
        var match = new MatchSimulation(hero);
        var p = match.Player;
        match.Start();
        foreach (Item item in opening.Items)
            if (!match.Buy(item)) throw new InvalidOperationException($"Invalid opening {hero}/{opening.Name}");
        var trial = new Trial(match, opening.Name, strategy);
        int nextPurchase = 0;
        for (int i = 0; i < 1200 && !match.Winner.HasValue; i++)
        {
            if (p.IsAlive)
            {
                float purchaseStart = strategy == Strategy.TideLateBuy ? 45 : 0;
                if (i > 0 && match.Time >= purchaseStart && p.Items.Count < 6 && nextPurchase < FollowUp.Length)
                {
                    Item item = FollowUp[nextPurchase];
                    if (match.Buy(item))
                    {
                        trial.Purchases.Add($"{Tick(match)}:{item}({p.Items.Count}/6)");
                        trial.FirstPurchase ??= Tick(match);
                        nextPurchase++;
                    }
                }

                Unit target = match.Bot.IsAlive && Vec2.Distance(p.Position, match.Bot.Position) < 8
                    ? match.Bot : match.BestTarget();
                if (target == null || target.Team == Team.Neutral)
                    target = trial.RedMid.IsAlive ? trial.RedMid : trial.RedCrystal;
                if (!trial.RedMid.IsAlive && p.Near(trial.RedCrystal.Position, 9))
                    target = trial.RedCrystal;
                match.Attack(target);
                if (Vec2.Distance(p.Position, target.Position) < 9)
                {
                    match.Cast(Ability.Q, target.Position);
                    match.Cast(Ability.R, target.Position);
                    if (strategy != Strategy.EmberNoW)
                    {
                        Unit ally = strategy == Strategy.TideProtectAlly ? MostWoundedAlly(match) : p;
                        if (match.Cast(Ability.W, ally.Position) && ally != p) trial.WAimedAtAlly++;
                    }
                    if (strategy == Strategy.GaleWithE && !p.Near(target.Position, p.Range + target.Radius))
                    {
                        var delta = target.Position - p.Position;
                        var end = p.Position + delta.Normalized * Math.Min(p.SkillRange(Ability.E), delta.Length - 1);
                        if (match.Cast(Ability.E, end)) trial.ERolls++;
                    }
                }
            }
            match.Step(.25f, default);
            trial.Sample();
        }
        return trial;
    }

    private static Unit MostWoundedAlly(MatchSimulation match)
    {
        var p = match.Player;
        return match.Units.Where(u => u.Team == p.Team && u.IsAlive && u.Movable &&
                (u == p || p.Near(u.Position, p.SkillRange(Ability.W))))
            .OrderByDescending(u => (u.MaxHp - u.Hp) / u.MaxHp).First();
    }

    private static string EmberIsolated(Ability ability)
    {
        var match = new MatchSimulation(HeroId.Ember);
        Unit tower = MidTower(match, Team.Red);
        match.Player.Position = new Vec2(ability == Ability.Q ? 13 : 6, 0);
        match.Bot.Position = new Vec2(28, 20);
        int? detonation = null;
        int slashes = 0, explosions = 0, trailHits = 0;
        var towerHits = new List<string>();
        match.Cue += cue =>
        {
            if (cue.Owner == match.Player && cue.Kind == EffectKind.Detonate) detonation = Tick(match);
        };
        match.Hit += hit =>
        {
            if (hit.Attacker != match.Player || hit.Victim != tower) return;
            int tick = Tick(match);
            string label;
            if (ability == Ability.Q) { slashes++; label = "slash"; }
            else if (detonation == tick && explosions == 0) { explosions++; label = "explosion"; }
            else { trailHits++; label = "trail"; }
            towerHits.Add($"{tick}:{label}/{N(hit.Damage)}");
        };
        match.Start();
        if (!match.Cast(ability, tower.Position)) throw new InvalidOperationException($"Ember {ability} fixture rejected");
        match.Step(3.5f, default);
        if (ability == Ability.Q ? slashes != 3 : explosions != 1 || trailHits == 0)
            throw new InvalidOperationException($"Ember {ability} fixture missed an expected damage phase");
        return $"Ember isolated {ability} red mid tower hits={string.Join(" ", towerHits)}";
    }

    private static string GaleParry()
    {
        var match = new MatchSimulation(HeroId.Gale, HeroId.Ember);
        match.Player.Position = new Vec2(0, 3);
        match.Bot.Position = new Vec2(1, 3);
        int shots = 0, landed = 0, counters = 0;
        match.Cue += cue =>
        {
            if (cue.Owner == match.Player && cue.Kind == EffectKind.WindShot) shots++;
            if (cue.Owner == match.Bot && cue.Kind == EffectKind.Counter) counters++;
        };
        match.Hit += hit =>
        {
            if (hit.Attacker == match.Player && hit.Source == DamageSource.Attack) landed++;
        };
        match.Start();
        if (!match.Bot.Cast(Ability.W, default) || !match.Fire(match.Player, match.Bot) ||
            shots != 1 || landed != 0 || counters != 1)
            throw new InvalidOperationException("Gale parry fixture did not distinguish the blocked shot");
        return $"Gale isolated Ember parry mainShots={shots} attackHits={landed} counters={counters}";
    }

    private static Unit MidTower(MatchSimulation match, Team team) =>
        match.Units.Single(u => u.Kind == UnitKind.Tower && u.Team == team && u.Position.Y == 0);
    private static int Tick(MatchSimulation match) => (int)MathF.Round(match.Time * 30);
    private static string N(float n) => n.ToString("F1", CultureInfo.InvariantCulture);
    private static string T(int? n) => n?.ToString(CultureInfo.InvariantCulture) ?? "-";

    private sealed class Trial
    {
        private readonly MatchSimulation match;
        private readonly string opening;
        private readonly Strategy strategy;
        private readonly int startGold;
        private readonly Unit blueCrystal;
        private readonly Unit[] firstRedWave;
        private readonly HashSet<Unit> blueMinionsAtMid = new HashSet<Unit>();
        private readonly HashSet<Unit> blueMinionsHittingMid = new HashSet<Unit>();
        private readonly float[] midDamage = new float[4];
        private readonly List<int> deathTicks = new List<int>();
        private readonly Dictionary<DamageSource, float> blueHeroCrystalDamage = new Dictionary<DamageSource, float>();
        private int? waveClear, firstKill, redMidObserved, redMidLost, redFirstTower, blueFirstTower,
            redCrystalHit, blueCrystalHit, playerNearCrystal, playerCrystalHit;
        private int mainShots, mainHits, extraAttempts, extraHits, heals;
        private EffectKind attackCue;
        private int attackCueTick;
        private Unit attackCueTarget;
        private bool playerAliveAtBreach;
        private float playerDamage, playerAbsorption, redCrystalDamage, blueCrystalDamage;
        internal readonly Unit RedMid, RedCrystal;
        internal readonly List<string> Purchases = new List<string>();
        internal int? FirstPurchase;
        internal int WAimedAtAlly, ERolls;

        internal Trial(MatchSimulation match, string opening, Strategy strategy)
        {
            this.match = match;
            this.opening = opening;
            this.strategy = strategy;
            startGold = match.Player.Gold;
            RedMid = MidTower(match, Team.Red);
            RedCrystal = match.Units.Single(u => u.Kind == UnitKind.Base && u.Team == Team.Red);
            blueCrystal = match.Units.Single(u => u.Kind == UnitKind.Base && u.Team == Team.Blue);
            firstRedWave = match.Units.Where(u => u.Kind == UnitKind.Minion && u.Team == Team.Red).ToArray();
            match.Hit += OnHit;
            match.Cue += OnCue;
        }

        private void OnCue(SkillCue cue)
        {
            if (cue.Owner != match.Player) return;
            switch (cue.Kind)
            {
                case EffectKind.WindShot:
                case EffectKind.Gust: mainShots++; break;
                case EffectKind.Shot: extraAttempts++; break;
                case EffectKind.Heal: heals++; return;
                default: return;
            }
            // The two Gale attack paths emit their cue synchronously just before damage.
            attackCue = cue.Kind;
            attackCueTick = Tick(match);
            attackCueTarget = cue.Target;
        }

        private void OnHit(CombatHit hit)
        {
            int tick = Tick(match);
            if (!hit.Victim.IsAlive)
            {
                if (hit.Victim == match.Player) deathTicks.Add(tick);
                if (hit.Victim == match.Bot && hit.Attacker == match.Player) firstKill ??= tick;
                if (hit.Victim.Kind == UnitKind.Tower)
                {
                    if (hit.Victim.Team == Team.Red)
                    {
                        if (redFirstTower == null)
                        {
                            redFirstTower = tick;
                            playerAliveAtBreach = match.Player.IsAlive;
                        }
                    }
                    else blueFirstTower ??= tick;
                    if (hit.Victim == RedMid) redMidLost ??= tick;
                }
                if (waveClear == null && firstRedWave.All(unit => !unit.IsAlive)) waveClear = tick;
            }
            if (hit.Attacker == match.Player)
            {
                playerDamage += hit.Damage;
                playerAbsorption += hit.Absorbed;
                if (match.Player.Id == HeroId.Gale && hit.Source == DamageSource.Attack)
                {
                    if (attackCueTick != tick || attackCueTarget != hit.Victim)
                        throw new InvalidOperationException($"Unmatched Gale attack hit at tick {tick}");
                    if (attackCue == EffectKind.Shot) extraHits++;
                    else mainHits++;
                    attackCueTarget = null;
                }
            }
            if (hit.Damage <= 0) return;
            if (hit.Victim == RedMid)
            {
                int source = hit.Attacker == match.Player ? (hit.Source == DamageSource.Attack ? 0 : 1) :
                    (hit.Attacker.Team == Team.Blue && hit.Attacker.Kind == UnitKind.Minion ? 2 : 3);
                midDamage[source] += hit.Damage;
                if (source == 2) blueMinionsHittingMid.Add(hit.Attacker);
            }
            if (hit.Victim == RedCrystal)
            {
                redCrystalHit ??= tick;
                redCrystalDamage += hit.Damage;
                if (hit.Attacker == match.Player)
                {
                    playerCrystalHit ??= tick;
                    blueHeroCrystalDamage.TryGetValue(hit.Source, out float damage);
                    blueHeroCrystalDamage[hit.Source] = damage + hit.Damage;
                }
            }
            if (hit.Victim == blueCrystal)
            {
                blueCrystalHit ??= tick;
                blueCrystalDamage += hit.Damage;
            }
        }

        internal void Sample()
        {
            if (!RedMid.IsAlive) redMidObserved ??= Tick(match);
            if (redMidLost == null)
            {
                foreach (Unit u in match.Units)
                    if (u.Team == Team.Blue && u.Kind == UnitKind.Minion && u.IsAlive &&
                        u.Near(RedMid.Position, RedMid.Range))
                        blueMinionsAtMid.Add(u);
            }
            if (redFirstTower.HasValue && match.Player.IsAlive &&
                match.Player.Near(RedCrystal.Position, match.Player.Range + RedCrystal.Radius))
                playerNearCrystal ??= Tick(match);
        }

        internal string Summary() =>
            $"{match.Player.Id},{opening},{startGold},{T(waveClear)},{T(FirstPurchase)},{T(redMidObserved)}," +
            $"{T(redFirstTower)},{T(blueFirstTower)},{T(firstKill)},{T(deathTicks.Count == 0 ? (int?)null : deathTicks[0])}," +
            $"{T(redCrystalHit)},{T(blueCrystalHit)},{Tick(match)},{match.Winner?.ToString() ?? "Timeout"}," +
            $"{match.Player.Kills},{match.Player.Deaths}";

        internal string Focus()
        {
            int? survival = playerAliveAtBreach && redFirstTower is int breach
                ? deathTicks.FirstOrDefault(tick => tick >= breach, Tick(match)) - breach : null;
            return $"{match.Player.Id}/{opening}/{strategy}: redMid={T(redMidLost)} redTower={T(redFirstTower)} blueTower={T(blueFirstTower)} " +
                $"firstKill={T(firstKill)} deaths={(deathTicks.Count == 0 ? "-" : string.Join("/", deathTicks))} " +
                $"survivalFromBreach={T(survival)} " +
                $"midDamage={string.Join("/", midDamage.Select(N))} minionsInTowerRangeSampled={blueMinionsAtMid.Count} " +
                $"minionsDamagingMid={blueMinionsHittingMid.Count} redCrystalFirstHit={T(redCrystalHit)} " +
                $"playerInCrystalRangeSampled={T(playerNearCrystal)} playerFirstCrystalHit={T(playerCrystalHit)} " +
                $"redCrystalDamage={N(redCrystalDamage)} blueCrystalFirstHit={T(blueCrystalHit)} blueCrystalDamage={N(blueCrystalDamage)} " +
                $"playerCrystalDamageBySource={string.Join("/", blueHeroCrystalDamage.OrderBy(x => x.Key).Select(x => $"{x.Key}:{N(x.Value)}"))} " +
                $"playerDamage={N(playerDamage)} shieldAbsorbed={N(playerAbsorption)} " +
                $"GaleMainShotHit={mainShots}/{mainHits} GaleExtraCueHit={extraAttempts}/{extraHits} " +
                $"E={ERolls} WAtAlly={WAimedAtAlly} healApplications={heals} purchases={string.Join("/", Purchases)} " +
                $"finish={Tick(match)} {match.Winner?.ToString() ?? "Timeout"}";
        }
    }
}
