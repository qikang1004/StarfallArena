using System;
using Starfall.Mobile.Core;

static void Check(bool condition, string message)
{
    if (!condition) throw new Exception(message);
}

static void Controls()
{
    var m = new MatchSimulation();
    m.Step(5, default);
    Check(m.Time == 0 && !m.Attack(), "before start");
    m.Start();
    var p = m.Player;
    var start = p.Position;
    m.Step(.5f, new Vec2(1, 0));
    Check(p.Position.X > start.X, "movement");
    float mp = p.Mp;
    Check(m.Cast(Ability.W, default) && p.Mp < mp && p.Shield > 0, "shield resources");
    p.TakeDamage(100);
    Check(p.Hp == 1200, "shield absorption");
    Check(m.Cast(Ability.Q, m.Bot.Position) && m.Bot.Hp < 1200, "Q damage");
    Check(!m.Cast(Ability.Q, m.Bot.Position), "cooldown");
    float before = m.Time;
    m.Paused = true;
    m.Step(1, new Vec2(1, 0));
    Check(m.Time == before && !m.Recall() && !m.Cast(Ability.E, default), "pause");
    var attacker = new MobileHero(Team.Blue, default);
    var victim = new MobileHero(Team.Red, new Vec2(1, 0));
    Check(attacker.Attack(victim) && victim.Hp < 1200, "basic attack");

    m = NewMatch();
    Unit tower = Find(m, UnitKind.Tower, Team.Red);
    Check(!m.Attack(m.Player) && !m.Attack(Find(m, UnitKind.Base, Team.Red)), "invalid orders");
    Check(m.Attack(tower), "attack order");
    m.Step(.3f, default);
    float chase = m.Player.Position.X;
    Check(chase > start.X, "autowalk");
    m.Step(.2f, new Vec2(-1, 0));
    float manual = m.Player.Position.X;
    m.Step(.2f, default);
    Check(manual < chase && m.Player.Position.X == manual, "manual input cancels chase");
    m.Attack(tower);
    m.StopAttack();
    m.Step(.1f, default);
    Check(m.Player.Position.X == manual, "stop attack");
    m.Player.Move(new Vec2(-1, 1), 100);
    Check(m.Player.Position.X == -28 && m.Player.Position.Y == 20 && m.BestTarget() == null, "map bounds");
    Check(m.Recall(), "recall start");
    m.Step(.5f, default);
    Check(!m.Recall() && m.Player.RecallTime < 3, "repeat recall");
    m.Player.TakeDamage(1);
    Check(m.Player.RecallTime == 0 && m.Recall(), "damage interrupted recall");
    m.Step(.1f, new Vec2(1, 0));
    Check(m.Player.RecallTime == 0 && m.Recall(), "steering interrupted recall");
    m.Step(3, default);
    Check(m.Player.RecallTime == 0 && Vec2.Distance(m.Player.Position, new Vec2(-25, 0)) == 0, "recall home");
}

static void Spells()
{
    var m = NewMatch();
    var p = m.Player;
    // Put a later roster entry between the caster and the bot, away from both lanes.
    p.Position = new Vec2(-5, 5);
    m.Bot.Position = new Vec2(0, 5);
    Unit camp = Find(m, UnitKind.Monster, Team.Neutral, 7);
    camp.Position = new Vec2(-3, 5);
    Vec2 origin = default, destination = default;
    int hits = 0;
    m.Spell += (caster, ability, end) =>
    {
        if (ability == Ability.E) { origin = caster.Position; destination = end; }
    };
    m.Hit += (source, victim, damage) => { if (source == p && damage > 0) hits++; };
    Check(m.Cast(Ability.Q, new Vec2(10, 5)), "line cast");
    Check(camp.Hp < camp.MaxHp && m.Bot.Hp == 1200 && hits == 1, "only first along ray");
    m.Cast(Ability.E, new Vec2(10, 5));
    Check(origin.X == -5 && Math.Abs(destination.X - 0.8f) < .001f && p.Position.X == destination.X,
        "dash FX before clamped movement");
    Check(hits == 3 && m.Bot.Hp < 1200 && p.Energy == 2, "both dash targets once");
    m.Cast(Ability.W, default);
    Check(hits == 4 && p.Energy == 0, "passive third spell");
    p.Move(new Vec2(-1, 1), 30);
    m.Step(3, default);
    Check(p.Shield == 0, "shield expires");

    m = NewMatch();
    Unit tower = Find(m, UnitKind.Tower, Team.Red, 14);
    m.Player.Position = new Vec2(6, 14);
    int pulses = 0;
    m.Hit += (source, victim, damage) => { if (victim == tower) pulses++; };
    Check(m.Cast(Ability.R, tower.Position), "storm");
    m.Step(.5f, default);
    Check(pulses == 0, "delayed R");
    m.Step(.25f, default);
    Check(pulses == 1, "first R pulse");
    m.Step(2, default);
    Check(pulses == 3, "three R pulses");
}

static void SkillUpgrades()
{
    var m = NewMatch();
    var p = m.Player;
    Check(p.SkillPoints == 0 && !m.Upgrade(Ability.Q), "no free upgrade");
    p.Reward(0, 180 + 240 + 300 + 360);
    Check(p.Level == 5 && p.SkillPoints == 4, "one point per level including multi-level rewards");
    m.Paused = true;
    Check(!m.Upgrade(Ability.Q), "no paused upgrade");
    m.Paused = false;
    Check(!m.Upgrade((Ability)(-1)) && p.SkillPoints == 4, "invalid upgrade preserves points");
    for (int rank = 2; rank <= 4; rank++)
        Check(m.Upgrade(Ability.Q) && p.Rank(Ability.Q) == rank, "Q rank");
    Check(!m.Upgrade(Ability.Q) && p.SkillPoints == 1 && p.Rank(Ability.W) == 1, "independent rank cap");
    Check(m.Upgrade(Ability.W) && !m.Upgrade(Ability.E) && p.SkillPoints == 0, "point spending");
    m.Bot.Reward(0, 180 + 240);
    m.Step(0.1f, default);
    Check(m.Bot.SkillPoints == 0 && m.Bot.Rank(Ability.Q) == 2 && m.Bot.Rank(Ability.W) == 2, "bot upgrades");

    // Hold level, power and target constant to isolate the effect of the upgrade.
    static float Effect(Ability ability, bool upgrade)
    {
        var game = NewMatch();
        var hero = game.Player;
        var camp = Find(game, UnitKind.Monster, Team.Neutral, 7);
        hero.Position = new Vec2(-12, 7);
        hero.Reward(0, 180);
        Check(hero.Rank(ability) == 1 && (!upgrade || game.Upgrade(ability)), "starting rank");
        float mp = hero.Mp;
        Check(game.Cast(ability, camp.Position), "ranked cast");
        Check(mp - hero.Mp == MobileHero.CostFor(ability) && hero.Cooldowns[ability] == MobileHero.CooldownFor(ability),
            "cast matches UI values");
        if (ability == Ability.R) game.Step(0.6f, default);
        return ability == Ability.W ? hero.Shield : camp.MaxHp - camp.Hp;
    }

    foreach (var (ability, range, cost, cooldown, bonus) in new[]
    {
        (Ability.Q, 10f, 34, 3.2f, 40), (Ability.W, 0f, 52, 9f, 36),
        (Ability.E, 5.8f, 42, 6f, 35), (Ability.R, 10.5f, 92, 23f, 32)
    })
    {
        Check(MobileHero.RangeFor(ability) == range && MobileHero.CostFor(ability) == cost &&
            MobileHero.CooldownFor(ability) == cooldown, $"{ability} UI values");
        Check(Math.Abs(Effect(ability, true) - Effect(ability, false) - bonus) < 0.001f, $"{ability} rank bonus");
    }
}

static void HeroCredit()
{
    var m = NewMatch();
    m.Bot.TakeDamage(1150);
    Check(m.Cast(Ability.Q, m.Bot.Position) && m.Player.Kills == 1 && m.Player.Assists == 0 &&
        m.PlayerKills == 1 && m.Bot.Deaths == 1, "direct kill only");
    var duel = new MobileHero(Team.Red, m.Player.Position);
    Check(!duel.Attack(m.Player) && !duel.Cast(Ability.Q, m.Player.Position, m.Player), "reject cross-match hits");
    var opponent = new MobileHero(Team.Blue, duel.Position);
    opponent.TakeDamage(1199);
    Check(duel.Attack(opponent) && duel.Kills == 1 && opponent.Deaths == 1, "standalone last hit");

    m = NewMatch();
    m.Player.Position = new Vec2(16, 14);
    m.Bot.Position = new Vec2(12, 14);
    m.Player.TakeDamage(900);
    Check(m.Bot.Cast(Ability.Q, m.Player.Position, m.Player) && m.Player.IsAlive, "bot tagged player");
    m.Step(1f / 30, default); // The red tower finishes the player.
    Check(m.Bot.Assists == 1 && m.Bot.Kills == 0 && m.BotKills == 1, "allied tower assist");

    static MatchSimulation Finish(float delay, bool shielded = false, bool neutral = false)
    {
        var game = NewMatch();
        if (shielded) game.Bot.Cast(Ability.W, default, game.Player);
        game.Cast(Ability.Q, game.Bot.Position);
        game.Player.Position = new Vec2(-28, 20); // No proximity credit or further combat.
        game.Step(delay, default);
        Unit killer = neutral ? Find(game, UnitKind.Boss, Team.Neutral, 9) : Find(game, UnitKind.Tower, Team.Blue);
        game.Damage(killer, game.Bot, 9999, false);
        Check(game.PlayerKills == 1 && game.Player.Kills == 0, "team score distinct from last hits");
        return game;
    }

    Check(Finish(6).Player.Assists == 1, "assist through the sixth second");
    Check(Finish(6 + 1f / 30).Player.Assists == 0, "assist expired next tick");
    Check(Finish(0, shielded: true).Player.Assists == 0, "absorbed damage does not tag");
    Check(Finish(0, neutral: true).Player.Assists == 0, "neutral is not an ally");
}

static void Progression()
{
    var m = NewMatch();
    var p = m.Player;
    Check(m.Buy(Item.Book) && p.Power == 110 && p.Gold == 80 && !m.Buy(Item.Sword), "price and budget");
    p.Reward(3000, 100);
    p.Reward(0, 90);
    Check(p.Level == 2 && p.Xp == 10 && p.XpToLevel == 240, "cumulative XP");
    float attack = p.AttackDamage;
    Check(m.Buy(Item.Sword) && p.AttackDamage == attack + 36, "sword");
    Check(m.Buy(Item.Boots) && !m.Buy(Item.Boots) && Math.Abs(p.Speed - 6.7f) < .01f, "boots");
    Check(m.Buy(Item.Charm) && p.MaxMp == 896, "charm");
    p.TakeDamage(9999);
    Check(m.Buy(Item.Gem) && p.MaxHp == 1658 && !p.IsAlive, "gem cannot revive");
    Check(m.Buy(Item.Book) && !m.Buy(Item.Book) && p.Items.Count == 6, "inventory cap");
    m.Step(6, default);
    Check(!p.IsAlive && p.Deaths == 1 && m.BotKills == 1 && p.Respawn > 0 && !m.Winner.HasValue, "death");
    m.Step(1, default);
    Check(p.Hp == p.MaxHp && p.Respawn == 0 && p.Position.X == -25, "respawn");
    p.Reward(0, 50000);
    Check(p.Level == 12 && p.Xp == 0 && p.SkillPoints == 11, "level cap");

    m = NewMatch();
    Unit camp = Find(m, UnitKind.Monster, Team.Neutral, 7);
    float actual = 0;
    m.Hit += (source, victim, damage) => { if (victim == camp) actual = damage; };
    Check(m.Attack(camp), "camp order");
    m.Player.Position = new Vec2(-10, 7);
    m.Cast(Ability.Q, camp.Position);
    m.Cast(Ability.E, camp.Position);
    m.Cast(Ability.W, default);
    Check(!camp.IsAlive && actual > 0 && actual < 130 && m.Player.Xp == 124, "actual overkill and bounty");
    m.Player.Move(new Vec2(-1, 1), 20);
    m.Step(23, default);
    Check(!camp.IsAlive, "camp stays dead");
    m.Step(1.1f, default);
    Check(camp.Hp == camp.MaxHp && camp.Position.X == -9, "camp respawn");
}

static void ClockAndWaves()
{
    var a = NewMatch();
    var b = NewMatch();
    int count = 0;
    foreach (Unit u in a.Units) if (u.Kind == UnitKind.Minion) count++;
    Check(count == 18, "three minions per lane per team");
    a.Step(16, default);
    for (int i = 0; i < 960; i++) b.Step(1f / 60, default);
    Check(a.Time == b.Time && a.Units.Count == b.Units.Count, "fixed clock");
    int wave = 0;
    for (int i = 0; i < a.Units.Count; i++)
    {
        Unit u = a.Units[i], v = b.Units[i];
        Check(u.Hp == v.Hp && Vec2.Distance(u.Position, v.Position) == 0, "frame-independent outcome");
        if (u.Kind == UnitKind.Minion && Math.Abs(u.Position.X) > 18) wave++;
    }
    Check(wave >= 18, "second wave");

    // Creation of a new wave is intentionally outside the steady-state measurement.
    long before = GC.GetAllocatedBytesForCurrentThread();
    for (int i = 0; i < 300; i++) a.Step(1f / 60, default);
    Check(GC.GetAllocatedBytesForCurrentThread() == before, "steady-state steps allocate");
}

static Unit Find(MatchSimulation m, UnitKind kind, Team team, int y = 0)
{
    foreach (Unit u in m.Units)
        if (u.Team == team && u.Kind == kind && u.Position.Y == y) return u;
    throw new Exception($"Missing {team} {kind} at y={y}");
}

static MatchSimulation NewMatch()
{
    var game = new MatchSimulation();
    game.Start();
    return game;
}

static void FullMatch(bool push)
{
    var game = NewMatch();
    var p = game.Player;
    var enemy = push ? Team.Red : Team.Blue;
    var tower = Find(game, UnitKind.Tower, enemy);
    var crystal = Find(game, UnitKind.Base, enemy);
    var build = new[] { Item.Book, Item.Sword, Item.Book, Item.Sword, Item.Book, Item.Gem };
    float breach = 0;
    for (int i = 0; i < 1200 && !game.Winner.HasValue; i++)
    {
        if (push && p.IsAlive)
        {
            if (p.Items.Count < build.Length) game.Buy(build[p.Items.Count]);
            Unit target = game.Bot.IsAlive && Vec2.Distance(p.Position, game.Bot.Position) < 8
                ? game.Bot : game.BestTarget();
            if (target == null || target.Team == Team.Neutral) target = tower.IsAlive ? tower : crystal;
            if (!tower.IsAlive && Vec2.Distance(p.Position, crystal.Position) <= 9) target = crystal;
            game.Attack(target);
            if (Vec2.Distance(p.Position, target.Position) < 9)
            {
                game.Cast(Ability.Q, target.Position);
                game.Cast(Ability.R, target.Position);
                game.Cast(Ability.W, p.Position);
            }
        }
        game.Step(0.25f, default);
        if (!tower.IsAlive && breach == 0) breach = game.Time;
    }
    Check(game.Winner == (push ? Team.Blue : Team.Red) && !crystal.IsAlive && breach > 0 && breach < game.Time,
        "tower before base victory");
    Check(push ? game.PlayerKills > 0 && p.Level > 1 && p.Items.Count > 1 : game.BotKills > 0 && game.Time > 45,
        "match progress and pacing");
    float time = game.Time;
    game.Step(3, default);
    Check(game.Time == time && !game.Cast(Ability.Q, default) && !game.Attack() && !game.Upgrade(Ability.Q), "end locks game");
    Console.WriteLine($"push={push}: {game.Winner} in {game.Time:F1}s, breach {breach:F1}s, kills {game.PlayerKills}:{game.BotKills}");
}

static void MinionBalance()
{
    foreach (Team team in new[] { Team.Blue, Team.Red })
    {
        var game=NewMatch();
        MobileHero hero=team==Team.Red?game.Player:game.Bot;
        Unit melee=null,ranged=null;
        foreach (Unit unit in game.Units)
            if (unit.Team==team && unit.Kind==UnitKind.Minion)
            {
                if (unit.Range>2) ranged=unit;
                else melee=unit;
            }
        foreach (Unit minion in new[] {melee,ranged})
        {
            float hp=hero.Hp;
            float reported=-1;
            game.Hit+=(source,victim,damage)=>{if(source==minion && victim==hero) reported=damage;};
            Check(game.Fire(minion,hero),"minion attacks hero");
            float expected=minion.AttackDamage*.5f/1.22f;
            Check(Math.Abs(hp-hero.Hp-expected)<.001f && Math.Abs(reported-expected)<.001f,"minion hero damage and event use half damage after armor");
            Check(!game.Fire(minion,hero),"minion cooldown prevents repeat hit");
        }
        Unit friend=Find(game,UnitKind.Minion,hero.Team,-14);
        melee.AttackTimer=0;
        float minionHp=friend.Hp;
        Check(game.Fire(melee,friend) && minionHp-friend.Hp==melee.AttackDamage,"minion versus minion damage unchanged");
        Unit tower=Find(game,UnitKind.Tower,hero.Team);
        melee.AttackTimer=0;
        float towerHp=tower.Hp;
        Check(game.Fire(melee,tower) && Math.Abs(towerHp-tower.Hp-melee.AttackDamage*.8f)<.001f,"minion versus tower damage unchanged");
        melee.AttackTimer=0;
        hero.Cast(Ability.W,default,team==Team.Red?game.Bot:game.Player);
        float shield=hero.Shield,hpBefore=hero.Hp;
        Check(game.Fire(melee,hero) && hero.Hp==hpBefore && Math.Abs(shield-hero.Shield-melee.AttackDamage*.5f/1.22f)<.001f,"minion damage respects shield");
    }

    var m=NewMatch();
    Unit red=null,blue=null;
    foreach (Unit unit in m.Units)
    {
        if (unit.Kind==UnitKind.Minion && unit.Team==Team.Red && red==null) red=unit;
        else if (unit.Kind==UnitKind.Minion && unit.Team==Team.Blue && blue==null) blue=unit;
        else if (unit!=m.Player) {unit.Hp=0;unit.Respawn=1000;}
    }
    m.Player.Position=default;
    red.Position=new Vec2(.5f,0);
    blue.Position=new Vec2(1.3f,0);
    m.Step(1f/30,default);
    Check(red.Target==blue && m.Player.Hp==m.Player.MaxHp,"minions prefer opposing wave over a closer hero");
    blue.Position=new Vec2(20,20);
    m.Player.Position=new Vec2(-20,-20);
    m.Step(1f/30,default);
    Check(red.Target==null,"minion gives up targets outside acquisition range");

    m=NewMatch();
    var wave=new System.Collections.Generic.List<Unit>();
    foreach (Unit unit in m.Units)
        if (unit.Kind==UnitKind.Minion && unit.Team==Team.Red && Math.Abs(unit.LaneY)<1) wave.Add(unit);
        else if (unit!=m.Player) {unit.Hp=0;unit.Respawn=1000;}
    m.Player.Position=default;
    foreach(Unit unit in wave) unit.Position=new Vec2(.7f,0);
    float damageTotal=0;
    int hits=0;
    m.Hit+=(source,victim,damage)=>{if(source.Kind==UnitKind.Minion && victim==m.Player){damageTotal+=damage;hits++;}};
    m.Step(5,default);
    Check(hits==15 && Math.Abs(damageTotal-5*(27+27+38)*.5f/1.22f)<.01f,"one isolated wave has bounded five second hero damage");
    Console.WriteLine($"minion wave in 5s: {hits} hits, {damageTotal:F1} damage");
}

static void MovementPrediction()
{
    var game=NewMatch();
    var start=game.Player.Position;
    game.Step(1f/120, new Vec2(1,0));
    Vec2 predicted=game.PredictPlayerPosition(new Vec2(1,0));
    Check(game.Player.Position.X==start.X && game.Time==0,"prediction leaves authoritative simulation untouched");
    Check(Math.Abs(predicted.X-start.X-game.Player.Speed/120)<.0001f,"fractional tick is presented immediately");
    Check(Vec2.Distance(game.PredictPlayerPosition(default),start)==0,"release discards pending visual motion");
    Check(Math.Abs(Vec2.Distance(game.PredictPlayerPosition(new Vec2(5,5)),start)-game.Player.Speed/120)<.0001f,"diagonal prediction is bounded");
    game.Paused=true;
    Check(Vec2.Distance(game.PredictPlayerPosition(new Vec2(1,0)),start)==0,"no paused prediction");
    game.Paused=false;
    game.Player.Slow=1;
    Check(Math.Abs(game.PredictPlayerPosition(new Vec2(1,0)).X-start.X-game.Player.Speed*.56f/120)<.0001f,"prediction includes slows");
    game.Player.Position=new Vec2(28,20);
    Check(Vec2.Distance(game.PredictPlayerPosition(new Vec2(1,1)),game.Player.Position)==0,"prediction respects map bounds");
    game.Player.TakeDamage(9999);
    Check(Vec2.Distance(game.PredictPlayerPosition(new Vec2(1,0)),game.Player.Position)==0,"no dead prediction");
}

MovementPrediction();
MinionBalance();
Controls();
Spells();
SkillUpgrades();
HeroCredit();
Progression();
ClockAndWaves();
FullMatch(false);
FullMatch(true);
Console.WriteLine("CoreHarness PASS: controls, spells, upgrades, kills/assists, progression, camps, fixed steps, waves, idle loss, push win");
