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
    Check(m.Cast(Ability.W, m.Bot.Position) && p.Mp < mp && Count(m,UnitKind.Anchor,Team.Blue)==1, "anchor resources");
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

static void CastAtBounds()
{
    foreach (HeroId id in Enum.GetValues(typeof(HeroId)))
    {
        var m = NewMatch(id);
        var p = m.Player;
        p.Position = new Vec2(-28, 18);
        int casts = 0;
        m.Spell += (caster, ability, end) => casts++;
        foreach (Ability slot in new[] { Ability.Q, Ability.E })
        {
            if (p.Skill(slot).Aim != AimMode.Direction) continue;
            Check(!m.Cast(slot, new Vec2(-40, 18)) && !m.Cast(slot, p.Position), $"{id} reject outward or zero {slot}");
            Check(p.Mp == p.MaxMp && p.Energy == 0 && p.Cooldowns[slot] == 0 && casts == 0,
                $"{id} no cost or feedback on blocked {slot}");
        }
        p.Position = new Vec2(-27, 16);
        Vec2 endpoint = default;
        m.Spell += (caster, ability, end) => endpoint = end;
        if (p.Skill(Ability.Q).Aim == AimMode.Direction)
            Check(m.Cast(Ability.Q, new Vec2(-31, 20)) && Vec2.Distance(endpoint, new Vec2(-28, 17)) < .001f,
            $"{id} diagonal bolt keeps direction to the boundary");
        if (p.RequiresMovement(Ability.E))
        {
            Check(m.Cast(Ability.E, new Vec2(-38, 16)) && endpoint.X == -28, $"{id} preview clipped at boundary");
            if (id == HeroId.Gale) m.Step(.3f, default);
            Check(p.Position.X == -28, $"{id} shorter valid dash reaches the wall");
        }
    }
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
        if (shielded) game.Bot.GrantShield(600);
        game.Cast(Ability.Q, game.Bot.Position);
        game.Player.Position = new Vec2(-28, 20); // No proximity credit or further combat.
        game.Step(delay, default);
        Unit killer = neutral ? Find(game, UnitKind.Boss, Team.Neutral, 9) : Find(game, UnitKind.Tower, Team.Blue);
        game.Damage(killer, game.Bot, 9999, DamageSource.Attack);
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
    m.Hit += hit => { if (hit.Victim == camp) actual = hit.Damage; };
    Check(m.Attack(camp), "camp order");
    m.Player.Position = new Vec2(-10, 7);
    m.Cast(Ability.W, camp.Position);
    camp.Hp = 210;
    m.Cast(Ability.Q, camp.Position);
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

    // Measure walking and basic attacks separately from new wave / summoned unit creation.
    foreach (Ability slot in Enum.GetValues(typeof(Ability))) a.Bot.Cooldowns[slot] = 10;
    long before = GC.GetAllocatedBytesForCurrentThread();
    for (int i = 0; i < 300; i++) a.Step(1f / 60, default);
    Check(GC.GetAllocatedBytesForCurrentThread() == before, "steady-state steps allocate");
}

static Unit Find(MatchSimulation m, UnitKind kind, Team team, float y = 0)
{
    foreach (Unit u in m.Units)
        if (u.Team == team && u.Kind == kind && Math.Abs(u.Position.Y-y)<.0001f) return u;
    throw new Exception($"Missing {team} {kind} at y={y}");
}

static MatchSimulation NewMatch(HeroId id = HeroId.Starbud)
{
    var game = new MatchSimulation(id);
    game.Start();
    return game;
}

static void CrystalProtection()
{
    foreach (var defender in new[] { Team.Blue, Team.Red })
    foreach (int lane in new[] { -14, 0, 14 })
    {
        var game = NewMatch();
        var attacker = defender == Team.Blue ? game.Bot : game.Player;
        var crystal = Find(game, UnitKind.Base, defender);
        var tower = Find(game, UnitKind.Tower, defender, lane);
        bool Strike(Unit target) => game.Damage(attacker, target, 100000, DamageSource.Attack);
        Check(!Strike(crystal) && crystal.Hp == crystal.MaxHp, "protected crystal rejects damage");
        Check(Strike(tower) && !tower.IsAlive && !crystal.Protected && !game.Winner.HasValue,
            $"first tower at {lane} must expose the {defender} crystal");
        Check(Find(game, UnitKind.Base, attacker.Team).Protected, "other crystal stays protected");
        Check(Strike(crystal) && game.Winner == attacker.Team, "exposed crystal decides winner");
        game.Step(1, default);
        Check(game.Time == 0 && !game.Buy(Item.Sword), "result freezes time and shopping");
    }
    Console.WriteLine("Crystal protection PASS: both sides, all three first-tower lanes");
}

static void FullMatch(bool push, HeroId id = HeroId.Starbud)
{
    var game = NewMatch(id);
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
    Console.WriteLine($"{id} push={push}: {game.Winner} in {game.Time:F1}s, breach {breach:F1}s, kills {game.PlayerKills}:{game.BotKills}");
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
            game.Hit += hit => { if (hit.Attacker == minion && hit.Victim == hero) reported = hit.Damage; };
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
        hero.GrantShield(180);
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
    m.Hit += hit => { if (hit.Attacker.Kind == UnitKind.Minion && hit.Victim == m.Player) { damageTotal += hit.Damage; hits++; } };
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
static void FirstThree()
{
    var game = NewMatch();
    var p = game.Player;
    p.Position = new Vec2(-14, 6);
    game.Bot.Position = new Vec2(15, 0);
    Unit target = Find(game, UnitKind.Monster, Team.Neutral, 7);
    target.Position = new Vec2(-9, 6);
    Check(game.Cast(Ability.W, new Vec2(-11, 6)), "place anchor");
    var anchor = Find(game, UnitKind.Anchor, Team.Blue, 6);
    Check(game.Cast(Ability.Q, target.Position) && !anchor.IsAlive && target.Hp < 180, "anchor intersects bolt and explodes");
    Vec2 start = p.Position;
    Check(game.Cast(Ability.E, new Vec2(10, 6)) && p.CanReturn && p.Position.X > start.X + 5, "gate outward");
    float mp = p.Mp;
    Check(game.Cast(Ability.E, default) && !p.CanReturn && p.Mp == mp && p.Position.X == start.X && !game.Cast(Ability.E, default), "one free return");
    foreach (bool enhanced in new[] { false, true })
    {
        game = NewMatch(); p = game.Player; p.Position = new Vec2(-13, 6);
        game.Bot.Position = new Vec2(20, 0);
        if (enhanced) for (int j=0;j<3;j++) game.Damage(p, game.Bot, 1, DamageSource.Bolt);
        var set = new System.Collections.Generic.HashSet<Unit>();
        for (int j=0;j<6;j++) game.Summon(game.Bot, UnitKind.Anchor, new Vec2(-11+j,6), 900, 5);
        game.Hit += h => { if (h.Attacker == p) Check(set.Add(h.Victim), "unique bounces"); };
        game.Cast(Ability.Q, new Vec2(0,6));
        game.Step(.72f,default);
        Check(set.Count == (enhanced ? 5 : 4), "normal and empowered bounce caps");
    }
    static float Constellation(int count)
    {
        var g=NewMatch(); var h=g.Player; h.Position=new Vec2(-18,8); g.Bot.Position=new Vec2(20,0);
        var center=new Vec2(-13,8);
        var dummy=g.Summon(g.Bot,UnitKind.Anchor,center,2000,5);
        for(int i=0;i<count;i++) g.Summon(h,UnitKind.Anchor,center,200,5);
        g.Cast(Ability.R,center); g.Step(1.9f,default);
        return 2000-dummy.Hp;
    }
    Check(Constellation(2)>Constellation(1) && Constellation(1)>Constellation(0), "constellation scales with living anchors");
    game=NewMatch(HeroId.Ember); p=game.Player;
    game.Bot.Position=p.Position+new Vec2(2,0);
    float health=p.Hp;
    Check(game.Cast(Ability.W,default) && game.Fire(game.Bot,p)==false,"bot opening delay");
    game.Damage(game.Bot,p,200,DamageSource.Attack);
    Check(p.Hp==health && game.Bot.Hp<game.Bot.MaxHp && p.Energy==35 && p.ParryTime==0,"parry and counter once");
    game.Damage(game.Bot,p,20,DamageSource.Attack);
    Check(p.Hp<health && p.Energy==47,"second hit gets through");
    game.Cast(Ability.E,game.Bot.Position);
    Check(game.Bot.Burning,"dash brands");
    float before=game.Bot.Hp;
    game.Fire(p,game.Bot);
    Check(before-game.Bot.Hp>p.AttackDamage,"burn bonus");
    for (int j=0;j<4;j++) game.Damage(game.Bot,p,2,DamageSource.Attack);
    Check(p.Energy==100 && game.Cast(Ability.Q,game.Bot.Position) && p.Energy==0,"rage consumption");
    game=NewMatch(HeroId.Ember); p=game.Player;
    p.Position=new Vec2(-18, 9); game.Bot.Position=new Vec2(20, 0);
    game.Cast(Ability.W,default); game.Step(.9f,default);
    Check(p.ParryTime==0 && game.Bot.Hp==game.Bot.MaxHp,"missed parry");
    var enemy=Find(game,UnitKind.Monster,Team.Neutral,7);
    enemy.Position=p.Position+new Vec2(2,0); enemy.Speed=0; enemy.MaxHp=enemy.Hp=2500;
    int strikes=0;
    game.Cue+=c=> { if(c.Kind==EffectKind.Slash) strikes++; };
    game.Cast(Ability.Q, enemy.Position);
    game.Step(.36f,new Vec2(-1,0)); game.Step(.36f,new Vec2(1,0));
    Check(strikes==3 && enemy.Position.X>-15 && enemy.Hp>2150 && enemy.Hp<2350,"turn between cleaves, knockback");
    game.Cast(Ability.R,enemy.Position); before=enemy.Hp; game.Step(1.65f,default);
    Check(enemy.Hp<before-60,"burning path ticks");
    game=NewMatch(HeroId.Tide); p=game.Player;
    p.Position=new Vec2(-14, 8); game.Bot.Position=new Vec2(-10,8); game.Bot.Speed=0;
    var ally=Find(game,UnitKind.Minion,Team.Blue,0); ally.Position=p.Position; ally.Hp=25; ally.Speed=0;
    p.TakeDamage(400); health=p.Hp;
    game.Cast(Ability.Q,default); game.Bot.Position=new Vec2(-11.5f,9);
    game.Step(.32f,default);
    Check(game.Bot.Hp<game.Bot.MaxHp && game.Bot.Slow>0 && game.Effects[0].Kind==EffectKind.Water,"homing orb and water");
    game.Cast(Ability.W,p.Position); game.Step(.58f,default);
    Check(ally.Hp>100 && p.Hp>health+75,"spring heals allied units");
    float x=game.Bot.Position.X;
    game.Cast(Ability.E,p.Position+new Vec2(8,0)); game.Step(.3f,default);
    Check(game.Bot.IsPulled && game.Bot.Position.X>x+.6f && game.Bot.Position.X< -6,"gradual current");
    game.Step(1.45f,default);
    game.Bot.Position=new Vec2(-8,8); game.Bot.Hp=game.Bot.MaxHp; game.Bot.Speed=0;
    game.Cast(Ability.R,new Vec2(-11,8)); game.Step(.5f,default);
    Check(game.Bot.Position.X< -8.4f,"whirlpool moves enemies");
    before=game.Bot.Hp; game.Step(1.8f,default);
    Check(game.Bot.Hp<before-220,"final tide damage");
    Console.WriteLine("Phase 2 PASS: anchors, bounce, return, constellation, rage, parry, cleaves, pursuit, fire, water, healing, currents");
}

static void LastThree()
{
    var g=NewMatch(HeroId.Gale); var p=g.Player; var bot=g.Bot;
    p.Position=new Vec2(-18, 9); bot.Position=new Vec2(20,0);
    Find(g,UnitKind.Tower,Team.Blue,14).AttackTimer=40;
    Check(p.BeginCharge(),"begin charging"); g.Step(.7f,default);
    Check(p.Charge>.49f && p.SkillRange(Ability.Q)>10.9f,"charge extends range");
    g.Paused=true; g.Step(2,default); g.Paused=false;
    Check(!p.Charging && p.Mp==600 && p.Cooldowns[Ability.Q]==0,"pause cancels without consuming");
    p.BeginCharge();g.Step(1.5f,default);
    var dummy=g.Summon(bot,UnitKind.Anchor,new Vec2(-13,9),3000,20);
    var far=g.Summon(bot,UnitKind.Anchor,new Vec2(-5,9),3000,20);
    g.Cast(Ability.Q,far.Position);g.Step(.62f,default);
    Check(dummy.Hp==far.Hp && Math.Abs(3000-far.Hp-p.Strength(Ability.Q)*1.95f)<.01f,"full charge pierces once");
    Check(g.Cast(Ability.W,dummy.Position,dummy),"mark target");
    g.Fire(p,dummy); Check(p.AttackTimer<p.AttackPeriod*.7f,"marked haste");
    g.Cast(Ability.R,new Vec2(-15,9));
    int arrows=0; g.Hit+=h=> { if(h.Source==DamageSource.Attack && h.Attacker==p) arrows++; };
    g.Cast(Ability.E,dummy.Position);
    Check(p.DoubleShotTime==0 && !g.Fire(p,dummy), "roll must finish before double shot");
    g.Step(.3f,default);
    Check(g.Fire(p,dummy) && arrows==1, "first arrow lands at once");
    g.Step(.2f,default);
    Check(arrows==2 && p.DoubleShotTime==0,"double arrow");
    dummy.Position=new Vec2(-12,9); float hp=dummy.Hp;g.Step(.24f,default);
    Check(dummy.Hp<hp,"rain tracks marked target outside original impact radius");
    for(int i=0;i<2;i++) {p.AttackTimer=0;g.Fire(p,dummy);}
    hp=dummy.Hp;p.AttackTimer=0;g.Fire(p,dummy);
    Check(p.Energy==0 && hp-dummy.Hp>150,"wind empowered shot");
    float cd=p.Cooldowns[Ability.W]; g.Damage(p,dummy,9999,DamageSource.Attack);
    Check(p.Marked==null && p.Cooldowns[Ability.W]==cd*.5f,"refund on marked death");
    p.AttackTimer=0;g.Fire(p,far);g.Step(5.1f,default);Check(p.Energy==0,"wind decays");

    g=NewMatch(HeroId.Moss);p=g.Player;bot=g.Bot;p.Position=new Vec2(-18,9);bot.Position=new Vec2(21,0);
    p.TakeDamage(600);hp=p.Hp;g.Step(3.8f,default);Check(p.Energy==0,"rest lock");g.Step(5.35f,default);
    Check(p.Hp>hp+205,"earth regeneration");
    g=NewMatch(HeroId.Moss);p=g.Player;bot=g.Bot;p.Position=new Vec2(-18,9);bot.Position=new Vec2(21,0);
    g.Cast(Ability.W,new Vec2(-15,9));var wall=Find(g,UnitKind.Wall,Team.Blue,9);
    p.Move(new Vec2(1,0),1);Check(p.Position.X< -15.9f,"swept wall collision");
    var minion=Find(g,UnitKind.Minion,Team.Red,0);minion.Position=new Vec2(-12,9);
    minion.WalkTo(p.Position,1,g);Check(minion.Position.X> -14.5f,"wall blocks minions");
    int gold=bot.Gold;g.Damage(bot,wall,10000,DamageSource.Attack);p.Move(new Vec2(1,0),1);
    Check(p.Position.X> -15 && !wall.IsAlive && gold==bot.Gold,"destroyed wall no bounty");
    bot.Position=p.Position+new Vec2(2,0);bot.Speed=0;
    g.Cast(Ability.E,bot.Position);g.Step(.31f,default);var held=bot.Position;
    bot.Move(new Vec2(1,0),1);
    Check(bot.IsRooted && bot.Position.X==held.X && !bot.Cast(Ability.E,p.Position) && bot.Cast(Ability.Q,p.Position),"root blocks only movement");
    bot.AttackTimer=0;Check(g.Fire(bot,p),"root allows attack");
    g.Cast(Ability.R,bot.Position);g.Step(.46f,default);
    Check(Count(g,UnitKind.Wall)==10 && Vec2.Distance(p.Position,held)<.05f,"ring surrounds landing");
    p.Move(new Vec2(1,0),2);Check(p.Position.X<held.X+2.6f,"ring confines hero");
    var segment=Find(g,UnitKind.Wall,Team.Blue,held.Y);
    Check(segment.Position.X>held.X && !g.ClearLanding(p,segment.Position),"intact segment blocks landing");
    Check(g.Damage(bot,segment,9999,DamageSource.Attack),"break one ring segment");
    Check(g.ClearLanding(p,held+new Vec2(3.02f,0)),"neighbouring wall tips leave room to land");
    p.Move(new Vec2(1,0),.6f);
    Check(p.Position.X>held.X+4.4f,"one broken segment opens a hero-sized gap");
    g.Step(3.4f,default);Check(Count(g,UnitKind.Wall)==0,"ring expiry");
    g=NewMatch(HeroId.Moss);p=g.Player;bot=g.Bot;p.Position=new Vec2(-14,7);bot.Position=new Vec2(20,0);
    var camp=Find(g,UnitKind.Monster,Team.Neutral,7);camp.Speed=0;g.Cast(Ability.Q,camp.Position);g.Step(.45f,default);
    Check(camp.Hp<camp.MaxHp && camp.Position.X> -8,"rock knockback");

    g=NewMatch(HeroId.Dusk);p=g.Player;bot=g.Bot;p.Position=new Vec2(-16,8);bot.Position=new Vec2(-12,8);bot.Speed=0;
    int hits=0;g.Hit+=h=>{if(h.Attacker==p && h.Victim==bot && h.Source==DamageSource.Bolt)hits++;};
    g.Cast(Ability.Q,bot.Position);g.Step(1.25f,default);
    Check(hits==2 && p.Energy==2,"outbound and return, once each");
    g.Cast(Ability.W,p.Position);var copy=p.Clone;var start=p.Position;
    g.Step(.2f,new Vec2(1,0));Check(copy.IsAlive && copy.Position.X>start.X && bot.Target==copy,"decoy moves and draws aggro");
    hp=p.Hp; g.Damage(bot,copy,50,DamageSource.Attack);Check(p.Hp==hp && copy.Hp<copy.MaxHp,"clone independent health");
    float at=copy.Position.X;g.Cast(Ability.E,default);Check(p.Position.X==at && p.Clone==null && !copy.IsAlive,"swap consumes decoy");
    hp=bot.Hp;g.Cast(Ability.R,bot.Position,bot);g.Step(.5f,default);
    Check(p.Energy==3 && bot.Hp<hp-300 && bot.IsAlive && Vec2.Distance(p.Position,bot.Position)<1,"marked pursuit");
    hp=bot.Hp;p.AttackTimer=0;g.Fire(p,bot);Check(p.Energy==0 && hp-bot.Hp>200,"weakness consumed by next attack");
    g=NewMatch(HeroId.Dusk);p=g.Player;bot=g.Bot;start=p.Position;
    g.Cast(Ability.E,new Vec2(-20,3));float mana=p.Mp;
    Check(p.IsRecast(Ability.E) && g.Cast(Ability.E,default) && p.Position.X==start.X && p.Mp==mana,"dash leaves one free shadow swap");
    Check(g.Cast(Ability.R,bot.Position,bot),"lock hero");bot.Position=new Vec2(22,0);g.Step(.55f,default);
    Check(bot.Hp==bot.MaxHp && p.Position.X==start.X,"out of range hunt fails");
    Console.WriteLine("Phase 3 PASS: charge, mark, rain, double shot, rest, walls, root, ring, clone, swap, blades, execute");
}

static int Count(MatchSimulation g,UnitKind kind,Team team=Team.Blue)
{
    int n=0;foreach(var u in g.Units) if(u.Kind==kind && u.Team==team && u.IsAlive)n++;
    return n;
}

static void Roster()
{
    foreach(HeroId id in Enum.GetValues(typeof(HeroId)))
    {
        foreach(Ability slot in Enum.GetValues(typeof(Ability)))
        {
            var g=NewMatch(id);var p=g.Player;
            p.Reward(0,180);float s=p.Strength(slot);
            Check(g.Upgrade(slot) && p.Strength(slot)>s,$"{id} {slot} rank");
            g.Bot.Position=p.Position+new Vec2(3,0);
            var spec=p.Skill(slot);
            Check(g.Cast(slot,g.Bot.Position) && p.Cooldowns[slot]==spec.Cooldown && p.Mp==p.MaxMp-spec.Cost,$"{id} {slot} transaction");
            if (!p.IsRecast(slot)) Check(!g.Cast(slot,g.Bot.Position),$"{id} {slot} rejects double cast");
            var time=g.Time;float mp=p.Mp;int active=g.Effects.Count;
            g.Paused=true;g.Step(5,default);
            Check(g.Time==time && g.Effects.Count==active && mp==p.Mp && !g.Cast(slot,default),$"{id} {slot} pause");
            g.Paused=false;p.TakeDamage(99999);g.Step(1f/30,default);
            Check(!p.IsAlive && !p.Charging && !p.CanReturn && p.Clone==null && p.Marked==null && p.Energy==0 && p.ParryTime==0,$"{id} {slot} death reset");
            foreach (var u in g.Units) Check(!(u is SummonedUnit summon) || summon.Owner!=p,"no orphaned summons");
            foreach (var e in g.Effects) Check(e.Owner!=p,"no orphaned effects");
            g.Step(7,default);Check(p.IsAlive && p.Hp==p.MaxHp && p.Mp==p.MaxMp,$"{id} respawn");
        }
    }
}

static void Stress()
{
    foreach (HeroId opponent in Enum.GetValues(typeof(HeroId)))
    {
        int games=0, casts=0, maxUnits=0, maxEffects=0, mask=0;
        foreach (HeroId player in Enum.GetValues(typeof(HeroId)))
        {
            var g = new MatchSimulation(player,opponent);
            g.Start();
            g.Spell += (owner,slot,position) => { if(owner==g.Bot) { casts++; mask |= 1 << (int)slot; } };
            for (int i=0;i<1500 && !g.Winner.HasValue;i++)
            {
                g.Step(.2f, default);
                maxUnits=Math.Max(maxUnits,g.Units.Count);
                maxEffects=Math.Max(maxEffects,g.Effects.Count);
                foreach (var u in g.Units)
                {
                    Check(Math.Abs(u.Position.X)<=28.001 && Math.Abs(u.Position.Y)<=20.001,$"{opponent} map bounds");
                    if (u is SummonedUnit s) Check(s.IsAlive && s.Owner.IsAlive && s.Remaining>0,"stale summon");
                }
            }
            if(g.Winner==Team.Red)games++;
            else Console.WriteLine($"AI incomplete {opponent} vs {player}: {g.Winner} at {g.Time}, hp {g.Bot.Hp}, pos {g.Bot.Position.X} mana {g.Bot.Mp}");
        }
        Console.WriteLine($"AI {opponent} idle wins {games}/6 casts={casts} slots={mask} peakUnits={maxUnits} peakEffects={maxEffects}");
        Check(games==6 && casts>0 && maxUnits<160 && maxEffects<32, $"{opponent} must finish all matches with bounded objects");
    }
    foreach(HeroId id in Enum.GetValues(typeof(HeroId)))
    {
        var g=NewMatch(id);
        var p=g.Player;
        g.Bot.Position=new Vec2(22,0);
        for(int n=0;n<40;n++)
        {
            p.Position=new Vec2(-16,9);
            foreach(Ability slot in Enum.GetValues(typeof(Ability)))
            {
                p.Cooldowns[slot]=0;
                g.Cast(slot,p.Position+new Vec2(2,0));
            }
            g.Step(.5f,default);
            p.TakeDamage(99999);g.Step(.1f,default);
            foreach (var u in g.Units) Check(!(u is SummonedUnit summon) || summon.Owner!=p,"no surviving summons");
            foreach (var e in g.Effects) Check(e.Owner!=p,"no surviving effects");
            p.Tick(7);
        }
    }
    Console.WriteLine("Lifecycle: 240 death/respawn cycles clean");
}

static MatchSimulation Duel(HeroId player, HeroId rival)
{
    var match = new MatchSimulation(player, rival);
    match.Start();
    match.Player.Position = new Vec2(-20, 10);
    match.Bot.Position = new Vec2(-17, 10);
    match.Bot.Speed = 0;
    match.Bot.AttackTimer = 99;
    foreach (Ability slot in Enum.GetValues(typeof(Ability))) match.Bot.Cooldowns[slot] = 99;
    foreach (var unit in match.Units) if (unit.Structure) unit.AttackTimer = 99;
    return match;
}

static void GaleCombat()
{
    foreach (float fraction in new[] { 0, .5f, 1 })
    {
        var shot = Duel(HeroId.Gale, HeroId.Moss);
        var archer = shot.Player;
        archer.Position = new Vec2(-25, 19);
        int flashes = 0;
        shot.Cue += c => { if (c.Kind == EffectKind.FullDraw) flashes++; };
        Check(archer.BeginCharge() && !shot.Fire(archer, shot.Bot), "drawing prevents auto attacks");
        shot.Step(MobileHero.ChargeDuration * fraction + (fraction == 1 ? .5f : 0), default);
        float range = 8 + 6 * fraction;
        var near = shot.Summon(shot.Bot, UnitKind.Anchor, archer.Position + new Vec2(6, 0), 1000, 3);
        var far = shot.Summon(shot.Bot, UnitKind.Anchor, archer.Position + new Vec2(13, 0), 1000, 3);
        Check(flashes == (fraction == 1 ? 1 : 0) && shot.Cast(Ability.Q, far.Position), "one flash only at full draw");
        var arrow = shot.Effects[0];
        Check(arrow.Enhanced == (fraction == 1) && Math.Abs(Vec2.Distance(arrow.Start, arrow.End) - range) < .001f,
            "released arrow retains charge and range");
        shot.Step(.6f, default);
        float expected = archer.Strength(Ability.Q) * (1 + .95f * fraction);
        Check(Math.Abs(near.MaxHp - near.Hp - expected) < .001f && far.Hp == (fraction == 1 ? near.Hp : far.MaxHp),
            $"charge {fraction} expected {expected}, actual damage {near.MaxHp - near.Hp} close and {far.MaxHp - far.Hp} far");
    }

    var game = Duel(HeroId.Gale, HeroId.Ember);
    var p = game.Player;
    int regular = 0, gust = 0;
    game.Cue += c => {
        if (c.Kind == EffectKind.WindShot) regular++;
        if (c.Kind == EffectKind.Gust) gust++;
    };
    game.Bot.Cooldowns[Ability.W] = 0;
    Check(game.Bot.Cast(Ability.W, default) && game.Fire(p, game.Bot) && p.Energy == 0, "parry denies wind stack");
    for (int i = 1; i <= p.MaxEnergy; i++)
    {
        p.AttackTimer = 0;
        Check(game.Fire(p, game.Bot) && p.Energy == i, "one stack for each landed normal shot");
    }
    p.AttackTimer = 0;
    Check(game.Fire(p, game.Bot) && p.Energy == 0 && gust == 1 && regular == p.MaxEnergy + 1, "only empowered arrow emits gust");

    game = Duel(HeroId.Gale, HeroId.Moss);
    p = game.Player;
    var center = p.Position + new Vec2(5, 0);
    var dummy = game.Summon(game.Bot, UnitKind.Anchor, center, 1000, 10);
    var marked = game.Summon(game.Bot, UnitKind.Anchor, center + new Vec2(3, 0), 1000, 10);
    Check(game.Cast(Ability.W, marked.Position, marked) && p.MarkTime == p.Skill(Ability.W).MarkDuration,
        "wind mark uses its configured duration");
    Check(game.Fire(p, dummy) && p.AttackTimer == p.AttackPeriod, "unmarked attacks keep their normal cadence");
    int rounds = 0, centerHits = 0, markedHits = 0;
    game.Cue += c => {
        if (c.Kind != EffectKind.Volley && c.Kind != EffectKind.Windstorm) return;
        rounds++;
        Check((c.Kind == EffectKind.Windstorm) == (rounds == MobileHero.VolleyCount), "only final round ends in a storm");
        Check(Vec2.Distance(c.End, rounds == 1 ? marked.Position : center) < .001f, "rain cue matches current impact");
    };
    game.Hit += h => {
        if (h.Source != DamageSource.Storm) return;
        if (h.Victim == dummy) centerHits++;
        if (h.Victim == marked) markedHits++;
    };
    Check(game.Cast(Ability.R, center), "start rain");
    game.Step(.4f, default);
    Check(rounds == 1 && markedHits == 1 && centerHits == 0, "marked unit draws the first volley");
    marked.Position = center + new Vec2(4, 0);
    game.Step(1.5f, default);
    Check(rounds == MobileHero.VolleyCount && centerHits == rounds - 1 && markedHits == 1 && game.Effects.Count == 0,
        "each remaining volley hits the original center after the mark leaves the area");
    game.Step(p.MarkTime, default);
    Check(p.Marked == null && p.MarkTime == 0 && Math.Abs(p.Cooldowns[Ability.W] - 3) < .001f, "expired mark gives no refund");

    game = Duel(HeroId.Gale, HeroId.Moss);
    p = game.Player;
    int rolls = 0, secondHits = 0;
    game.Cue += c => {
        if (c.Kind == EffectKind.Shot) secondHits++;
        if (c.Kind != EffectKind.Roll) return;
        rolls++;
        Check(Vec2.Distance(c.Start, p.RollOrigin) < .001f && Vec2.Distance(c.End, p.Position) < .001f, "trail uses actual roll path");
    };
    Check(game.Cast(Ability.E, game.Bot.Position), "start roll");
    game.Step(.1f, new Vec2(0, 1));
    Check(p.Rolling && p.Position.Y == 10 && p.Position.X > -20 && p.DoubleShotTime == 0 && !p.BeginCharge(),
        "roll advances over multiple ticks without extra steering or charging");
    var wall = game.Summon(game.Bot, UnitKind.Wall, new Vec2(-16.7f, 10), 1000, 4, new Vec2(0, 1), 2);
    game.Step(.2f, default);
    Check(!p.Rolling && rolls == 1 && p.DoubleShotTime > 0 && p.Position.X < wall.Position.X && game.ClearLanding(p, p.Position),
        "wall raised mid-roll clips landing and grants one double shot");
    Check(game.Fire(p, game.Bot) && p.DoubleShotTime == 0, "consume double shot");
    game.Bot.Position = new Vec2(20, 0);
    game.Step(.2f, default);
    Check(secondHits == 0 && game.Effects.Count == 0, "second arrow loses escaped target independently");
    p.Cooldowns[Ability.E] = 0;
    Check(game.Cast(Ability.E, p.Position + new Vec2(-1, 0)), "start return roll");
    game.Step(.1f, default);
    p.RootTime = 1;
    game.Step(.2f, default);
    Check(!p.Rolling && rolls == 1 && p.DoubleShotTime == 0, "interrupted roll grants no shot or landing cue");

    var fleeting = game.Summon(game.Bot, UnitKind.Anchor, p.Position + new Vec2(1, 0), 1000, .1f);
    Check(game.Cast(Ability.W, fleeting.Position, fleeting), "mark an expiring summon");
    game.Step(.1f, default);
    Check(!game.Contains(fleeting) && p.Marked == null && p.MarkTime == 0 && p.Cooldowns[Ability.W] > 8,
        "despawn clears the wind mark in the same tick without a kill refund");
    Console.WriteLine("Gale PASS: charge scaling, penetration, wind, mark, roll sweep, interruption, double shot and final storm");
}

static void SkillInteractions()
{
    foreach (var id in new[] { HeroId.Ember, HeroId.Tide, HeroId.Moss })
    {
        var g = Duel(id, HeroId.Ember);
        var enemy = g.Bot;
        enemy.Cooldowns[Ability.W] = 0;
        Check(enemy.Cast(Ability.W, default) && g.Cast(Ability.E, enemy.Position), "prepare parry");
        g.Step(.6f, default);
        Check(enemy.Hp == enemy.MaxHp && enemy.ParryTime == 0 && g.Player.Hp < g.Player.MaxHp,
            $"{id} parry must negate one hit and counter");
        Check(!enemy.Burning && !enemy.IsRooted && !enemy.IsPulled && enemy.Position.X == -17,
            $"{id} parried impact must not apply a secondary effect");
    }

    var game = Duel(HeroId.Gale, HeroId.Moss);
    var p = game.Player;
    game.Bot.Cooldowns[Ability.Q] = 0;
    Check(p.BeginCharge() && game.Bot.Cast(Ability.Q, p.Position), "charge before impact");
    game.Step(.3f, default);
    Check(!p.Charging && p.Charge == 0 && p.Cooldowns[Ability.Q] == 0 && p.Mp == p.MaxMp, "knockback interrupts charge for free");
    game = Duel(HeroId.Tide, HeroId.Moss);
    p = game.Player;
    for (int i=0; i<3; i++) game.Damage(p, game.Bot, 1, DamageSource.Bolt);
    p.TakeDamage(200);
    float hp = p.Hp;
    Check(p.Energy == 3 && game.Cast(Ability.W, p.Position) && p.Energy == 0, "tide spends three stacks on healing");
    game.Step(1f/30, default);
    Check(Math.Abs(p.Hp - hp - p.Strength(Ability.W)*1.38f - 2.8f/30)<.001f, "empowered spring first tick");

    game = Duel(HeroId.Moss, HeroId.Dusk);
    p = game.Player;
    game.Cast(Ability.E, game.Bot.Position);
    game.Step(1.45f, default);
    p.Cooldowns[Ability.E] = 0;
    game.Cast(Ability.E, game.Bot.Position);
    game.Step(.4f, default);
    Check(!game.Bot.IsRooted && game.Bot.ControlImmunity>0, "chain root leaves a recovery window");
    game.Cast(Ability.W, p.Position + new Vec2(2,0));
    var wall = Find(game, UnitKind.Wall, Team.Blue, 10);
    game.Step(4.1f, default);
    Check(!game.Contains(wall) && game.ClearLanding(p, wall.Position), "expired wall has no collision");

    game = Duel(HeroId.Dusk, HeroId.Moss);
    p = game.Player;
    game.Cast(Ability.E, game.Bot.Position);
    var shadow = p.Clone;
    game.Damage(game.Bot, shadow, 9999, DamageSource.Attack);
    Check(!p.IsRecast(Ability.E) && !game.Cast(Ability.E, default), "destroying the shadow removes the free swap");
    game.Step(.05f, default);
    Check(!game.Contains(shadow) && p.Clone == null, "destroyed clone is removed");
    foreach (float fraction in new[] { 1f, .3f })
    {
        game = Duel(HeroId.Dusk, HeroId.Moss);
        p = game.Player;
        game.Bot.Hp = game.Bot.MaxHp*fraction;
        float dealt = 0;
        game.Hit += hit => { if (hit.Attacker == p && hit.Victim == game.Bot) dealt += hit.Damage; };
        Check(game.Cast(Ability.R, game.Bot.Position, game.Bot), "hunt starts");
        game.Step(.5f, default);
        float expected = p.Strength(Ability.R)*(fraction < .32f ? 1.52f : 1)/1.18f;
        Check(Math.Abs(dealt - expected)<.01f && game.Bot.IsAlive, "conditional execute damage is bounded");
    }
    game = new MatchSimulation(HeroId.Starbud, HeroId.Gale);
    game.Start();
    game.Player.Position = game.Bot.Position + new Vec2(-2,0);
    game.Step(1f/30, default);
    Check(game.Bot.DoubleShotTime == 0, "AI starts a roll before priming arrows");
    game.Step(.3f, default);
    Check(game.Bot.DoubleShotTime > 0 && Vec2.Distance(game.Bot.Position, game.Player.Position) > 5, "Gale rolls away at close range");
    Check(game.Bot.BeginCharge(), "AI begins charging");
    game.Bot.TakeDamage(game.Bot.MaxHp*.82f);
    game.Step(1f/30, default);
    Check(!game.Bot.Charging, "retreat interrupts bot charge");
    game = new MatchSimulation(HeroId.Starbud, HeroId.Dusk);
    game.Start();
    game.Player.Position = game.Bot.Position + new Vec2(-9.5f, 0);
    game.Player.Hp = 310;
    game.Step(1f/30, default);
    Check(game.Bot.Cooldowns[Ability.R] > 0, "Dusk hunts vulnerable heroes at full lock range");
    game = Duel(HeroId.Starbud, HeroId.Tide);
    game.Step(3.2f, default);
    game.Bot.Cooldowns[Ability.R] = 0;
    var cluster = new Vec2(-12, 10);
    foreach (var u in game.Units) if (u.Kind == UnitKind.Minion && u.Team == Team.Blue)
    {
        u.Position = cluster;
        u.Speed = 0;
    }
    game.Step(.25f, default);
    Check(game.Effects.Count == 1 && game.Effects[0].Kind == EffectKind.Whirlpool &&
        Vec2.Distance(game.Effects[0].End, cluster) < .01f, "Tide prefers clustered enemies over an isolated hero");
    Console.WriteLine("Interactions PASS: parried effects, interrupts, tide, immunity, expiry, shadow, execute, AI decisions");
}

if (args.Length == 1 && args[0] == "--openings")
{
    OpeningTrials.Run();
    return;
}

if (args.Length == 1 && args[0] == "--split-push")
{
    SplitPushTrials.Run();
    return;
}

GaleCombat();
SkillInteractions();
Stress();
MovementPrediction();
CastAtBounds();
MinionBalance();
Controls();
SkillUpgrades();
HeroCredit();
Progression();
ShopTrials.Run();
CrystalProtection();
ClockAndWaves();
FirstThree();
LastThree();
Roster();
foreach (HeroId id in Enum.GetValues(typeof(HeroId))) { FullMatch(false, id); FullMatch(true, id); }
Console.WriteLine("CoreHarness PASS: six kits, 24 spells, control, cleanup, progression, fixed steps, waves, idle losses, push wins");
