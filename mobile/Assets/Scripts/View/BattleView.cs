using System.Collections.Generic;
using Starfall.Mobile.Core;
using Starfall.Mobile.Input;
using Starfall.Mobile.UI;
using UnityEngine;
using UnityEngine.Rendering;

namespace Starfall.Mobile.View
{
    // One presenter per live unit. Reuse minion meshes and UI across successive waves.
    public sealed class BattleView : System.IDisposable
    {
        sealed class Actor
        {
            public Transform Model;
            public MeshRenderer[] SummonSkins;
            public PaintedStructure Building;
            public HeroMotion Motion;
            public UnitLabel Label;
            public float Flash;
            public SpritePose Sprite;
            public Vector3 AttackDirection;
            public float Swing, Death, Stride;
            public int Frame;
        }
        readonly MatchDriver driver;
        readonly Camera camera;
        readonly Transform world;
        readonly ArenaArt art;
        readonly Dictionary<Unit,Actor> actors = new Dictionary<Unit,Actor>(96);
        readonly List<Unit> stale = new List<Unit>(48);
        readonly Dictionary<(UnitKind,Team,bool),Stack<Actor>> reserves = new Dictionary<(UnitKind,Team,bool),Stack<Actor>>();
        readonly MaterialPropertyBlock flash = new MaterialPropertyBlock();
        readonly Transform hero, opponent, playerBoost, rivalBoost;
        readonly MeshRenderer focus;
        internal Material GroundStrokes { get; }
        readonly LineRenderer range, path, end, dashArrow, outline;
        const float GuideAlpha = .85f;
        readonly DamageNumbers numbers;
        static readonly int FlashId = Shader.PropertyToID("_Flash");
        int frame;
        Vector3 center;
        Vec2 lastPlayerPosition;
        // The floor and projected scenery shadows share one water phase.
        static readonly int RiverClock = Shader.PropertyToID("_StarfallRiverTime");
        float riverTime;

        public BattleView(MatchDriver owner)
        {
            driver = owner;
            camera = owner.FollowCamera;
            world = new GameObject("Battle World").transform;
            art = new ArenaArt(owner.Garden,owner.UnitSprites);
            art.CreateMap(world);
            numbers = new DamageNumbers(owner.Hud);
            hero = art.FootDecal(ArenaArt.FootTile.Blue,world,"Blue foot glow");
            opponent = art.FootDecal(ArenaArt.FootTile.Red,world,"Red foot glow");
            playerBoost = EmpoweredRing(owner.Simulation.Player,hero);
            rivalBoost = EmpoweredRing(owner.Simulation.Bot,opponent);
            focus = art.FootDecal(ArenaArt.FootTile.Gold,world,"Target ring").GetComponent<MeshRenderer>();
            // One shared pass between foot decals (-10) and unit paintings (-5).
            GroundStrokes = new Material(owner.Strokes) { renderQueue = (int)RenderQueue.Transparent - 8 };
            range = Stroke("Skill range",true,.052f);
            path = Stroke("Aim path",false,.17f);
            end = Stroke("Target area",true,.1f);
            dashArrow = Stroke("Dash direction",false,.25f);
            outline = Stroke("Skill footprint",true,.085f);
            dashArrow.positionCount = 3;
            // Bring the arrow in front of bushes along the orthographic viewing axis.
            dashArrow.useWorldSpace = false;
            dashArrow.transform.position = -camera.transform.forward*2;
        }

        public void Dispose()
        {
            Object.Destroy(GroundStrokes);
            art.Dispose();
        }

        Actor Spawn(Unit unit)
        {
            if (unit is MobileHero heroUnit)
            {
                var motion = art.CreateHero(unit.Team,world,heroUnit.Id);
                return new Actor { Model = motion.Root, Motion = motion, Label = new UnitLabel(unit,driver.Hud) };
            }
            var key = PoolKey(unit);
            Actor actor;
            if (reserves.TryGetValue(key,out var pool) && pool.Count>0)
                actor = pool.Pop();
            else
            {
                var model = art.CreateModel(unit.Kind,unit.Team,world,out var sprite,out var building,key.ranged);
                actor = new Actor { Model = model, Sprite = sprite, Building = building, Label = new UnitLabel(unit,driver.Hud) };
                if (unit is SummonedUnit)
                    actor.SummonSkins = model.GetComponentsInChildren<MeshRenderer>();
            }
            if (unit is SummonedUnit summon && summon.Kind == UnitKind.Wall)
                ArenaArt.PositionWall(actor.Model,summon);
            return actor;
        }

        static (UnitKind kind, Team team, bool ranged) PoolKey(Unit unit) =>
            (unit.Kind,unit.Team,unit.Kind == UnitKind.Minion && unit.Range > 1);

        public void Render(float dt)
        {
            var match = driver.Simulation;
            var player = match.Player;
            riverTime += dt;
            Shader.SetGlobalFloat(RiverClock,riverTime);
            // Leave room for combat ahead and under the top HUD. Snap on recall or respawn.
            float lookAhead = Mathf.Clamp(2.65f - (player.Position.X-19)*.5f,0,2.65f);
            // On long phones, keep the opening fight above the right-hand controls.
            float offset = Mathf.Lerp(1.65f,2.52f,Mathf.InverseLerp(1.45f,1.9f,camera.aspect));
            // Leave the upper 80 HUD units clear of a full upward dash, without panning on touch.
            if (player.Skill(Ability.E).Mobility) offset = Mathf.Min(offset,8.1f-player.SkillRange(Ability.E));
            var goal = At(driver.RenderPosition) + new Vector3(lookAhead,0,-offset);
            float size = Mathf.Max(8.55f,11.8f/camera.aspect);
            // Include the actual landing circle on long ground casts and charged shots.
            var pending = driver.Router.Pending;
            if (pending.HasValue)
            {
                var skill = player.Skill(pending.Value);
                var aim = At(player.CastLimit(pending.Value,driver.Router.Destination()))-goal;
                float margin = skill.Aim==AimMode.Ground || skill.Aim==AimMode.Wall || skill.Aim==AimMode.Homing ||
                    pending==Ability.R ? skill.Radius : .65f;
                float height = (Mathf.Abs(aim.z)+margin)*.819f;
                float width = (Mathf.Abs(aim.x)+margin)/camera.aspect;
                size = Mathf.Max(size,Mathf.Max(height*(aim.z>0 ? 1.22f : 1.08f),width*1.08f));
            }
            center = dt <= 0 || (center-goal).sqrMagnitude > 60 ? goal : Vector3.Lerp(center, goal, 1-Mathf.Exp(-17*dt));
            if (dt>0 || frame==0) camera.orthographicSize = frame==0 ? size : Mathf.Lerp(camera.orthographicSize,size,1-Mathf.Exp(-12*dt));
            camera.transform.position = center - camera.transform.forward * 32;
            frame++;
            var units = match.Units;
            for (int i=0;i<units.Count;i++)
            {
                var u=units[i];
                if (!actors.TryGetValue(u,out Actor actor))
                {
                    actors.Add(u,actor=Spawn(u));
                    actor.Model.position = At(u.Position);
                }
                actor.Frame = frame;
                var t = actor.Model;
                bool visible = u.IsAlive;
                Vector3 position = At(u == player ? driver.RenderPosition : u.Position);
                var delta = position - t.position;
                if (u.IsAlive && (u is MobileHero || u is SummonedUnit || u.Structure || dt <= 0 || delta.sqrMagnitude > 54))
                    t.position = position;
                else if (u.IsAlive) t.position = Vector3.Lerp(t.position,position,1-Mathf.Exp(-28*dt));
                if (u is MobileHero champion)
                {
                    if (u == player)
                    {
                        // On release the predicted position snaps back to the last 30 Hz tick.
                        // Only real displacement (e.g. auto-pursuit) should turn the idle hero.
                        if (driver.Stick.Value == Vector2.zero) delta = At(player.Position-lastPlayerPosition);
                        lastPlayerPosition = player.Position;
                    }
                    var movement = dt > 0 && delta.sqrMagnitude > .000001f && delta.sqrMagnitude < 2
                        ? delta : Vector3.zero;
                    var aiming = u == player && driver.Router.Pending.HasValue && !driver.Router.Cancelling
                        ? At(driver.Router.Destination()-player.Position) : Vector3.zero;
                    visible = actor.Motion.Animate(champion,movement.normalized,aiming,dt,match.Effects,movement.magnitude);
                }
                else if (actor.Building != null)
                {
                    // Ruins keep their foot position after Core removes the objective's protection.
                    visible = true;
                    actor.Building.Pose(u,riverTime,actor.Flash*5);
                    actor.Flash = Mathf.Max(0,actor.Flash-dt);
                }
                else if (actor.Sprite != null)
                {
                    if (!u.IsAlive) visible = Fall(actor,dt);
                    else if (dt > 0) AnimateUnit(actor,u,delta,dt);
                }
                else if (u.IsAlive && actor.Flash > 0 && dt > 0)
                {
                    actor.Flash = Mathf.Max(0,actor.Flash-dt);
                    flash.SetFloat(FlashId,actor.Flash*4);
                    foreach (var skin in actor.SummonSkins)
                        skin.SetPropertyBlock(actor.Flash <= 0 ? null : flash);
                }
                if (t.gameObject.activeSelf != visible) t.gameObject.SetActive(visible);
                actor.Label.Draw(u,t.position,camera,driver.Hud.World.rect.size,player,match.Bot);
            }
            if (actors.Count != units.Count)
            {
                stale.Clear();
                foreach(var pair in actors) if (pair.Value.Frame != frame) stale.Add(pair.Key);
                foreach(var u in stale)
                {
                    var a = actors[u];
                    a.Label.Hide();
                    // Minions leave Core on the killing tick. Keep the outgoing view only
                    // until its fade finishes, then return the clean actor to its wave pool.
                    if (a.Sprite != null && Fall(a,dt)) continue;
                    a.Model.gameObject.SetActive(false);
                    a.Flash = a.Swing = a.Death = a.Stride = 0;
                    a.AttackDirection = Vector3.zero;
                    a.Sprite?.Reset();
                    if (a.SummonSkins != null)
                        foreach (var skin in a.SummonSkins) skin.SetPropertyBlock(null);
                    var key=PoolKey(u);
                    if (!reserves.TryGetValue(key,out var pool)) reserves.Add(key,pool=new Stack<Actor>());
                    pool.Push(a);
                    actors.Remove(u);
                }
            }
            numbers.Tick(camera,driver.Hud.World.rect.size,dt);
            Rings(player);
        }

        static bool Fall(Actor actor,float dt)
        {
            if (actor.Death >= 1) return false;
            actor.Death = Mathf.Min(1,actor.Death+dt/.32f);
            float scale = Mathf.SmoothStep(1,0,actor.Death);
            actor.Sprite.Set(Vector3.zero,Vector3.zero,actor.Death*18,scale,scale);
            actor.Sprite.Shade(actor.Flash*5,scale);
            actor.Flash = Mathf.Max(0,actor.Flash-dt);
            return actor.Death < 1;
        }

        void AnimateUnit(Actor actor,Unit unit,Vector3 delta,float dt)
        {
            var sprite = actor.Sprite;
            if (actor.Death > 0)
            {
                actor.Death = actor.Flash = actor.Swing = 0;
                sprite.Reset();
            }
            sprite.Shade(actor.Flash*5);
            actor.Flash = Mathf.Max(0,actor.Flash-dt);
            bool moving = delta.sqrMagnitude > .0001f && delta.sqrMagnitude < 2;
            if (moving) actor.Stride += dt*14;
            float step = moving ? Mathf.Abs(Mathf.Sin(actor.Stride)) : 0;
            float swing = Mathf.Sin(actor.Swing*Mathf.PI*.76f);
            var direction = swing > 0 ? actor.AttackDirection : moving ? delta : Vector3.zero;
            float stretch = moving ? step*.04f : .015f+.015f*Mathf.Sin(riverTime*4+unit.Home.X);
            var offset = SpritePose.Project(actor.AttackDirection)*(.14f*swing) + Vector3.up*(step*.061f);
            sprite.Set(direction,offset,(moving ? 4+step*2 : 0)+swing*4,
                1-stretch*.4f+swing*.065f,1+stretch+swing*.08f);
            actor.Swing = Mathf.MoveTowards(actor.Swing,0,dt*4.8f);
        }

        internal HeroMotion MotionOf(MobileHero hero) => actors[hero].Motion;

        internal Vector3 MarkPosition(Unit target)
        {
            var actor=actors[target];
            float pixel=2*camera.orthographicSize/driver.Hud.World.rect.height;
            float gap=target is MobileHero ? 44+actor.Label.Lift : 19;
            return actor.Model.position+Vector3.up*UnitLabel.BarHeight(target.Kind)
                +SpellMesh.ScreenUp*(gap*pixel+.33f);
        }

        public Unit Pick(Vector2 screen)
        {
            Unit best = null;
            float distance = float.MaxValue;
            foreach (var pair in actors)
            {
                var u = pair.Key;
                if (!u.IsAlive || u.Team == Team.Blue) continue;
                Vector2 foot = camera.WorldToScreenPoint(pair.Value.Model.position);
                if (u is SummonedUnit wall && wall.Kind==UnitKind.Wall)
                {
                    Vector2 tip = camera.WorldToScreenPoint(At(wall.Position+wall.Axis*wall.HalfLength));
                    Vector2 axis = tip-foot;
                    float along = Vector2.Dot(screen-foot,axis)/Mathf.Max(1,axis.sqrMagnitude);
                    foot += axis*Mathf.Clamp(along,-1,1);
                }
                Vector2 top = foot+Vector2.up*(UnitLabel.Height(u.Kind)*camera.pixelHeight*.574f/(2*camera.orthographicSize));
                // The projected head can be well above the point where a ground ray lands.
                float dy = screen.y-Mathf.Clamp(screen.y,foot.y,top.y);
                float dx = foot.x-screen.x;
                float pixelRadius = Mathf.Max(26*driver.Hud.Scale,(u.Radius+.2f)*camera.pixelHeight/(camera.orthographicSize*2));
                float score = (dx*dx+dy*dy)/(pixelRadius*pixelRadius);
                if (score > 1 || score >= distance) continue;
                best = u;
                distance = score;
            }
            return best;
        }

        public void Cast(Unit caster, Ability ability, Vec2 endpoint)
        {
            var motion = actors[caster].Motion;
            motion.Cast(ability,At(endpoint-caster.Position));
        }

        public void Impact(CombatHit hit)
        {
            var attacker = hit.Attacker;
            var victim = hit.Victim;
            if (hit.Source == DamageSource.Attack && attacker is MobileHero champion)
            {
                if (champion.Id != HeroId.Gale)
                    actors[attacker].Motion.Attack(At(victim.Position-attacker.Position));
            }
            else if (hit.Source == DamageSource.Attack && !attacker.Structure && actors.TryGetValue(attacker,out var striker))
            {
                striker.Swing = 1;
                striker.AttackDirection = At(victim.Position-attacker.Position).normalized;
            }
            if (actors.TryGetValue(victim,out var actor) && hit.Damage > 0)
            {
                if (actor.Motion != null) actor.Motion.Hit();
                else actor.Flash = .14f;
            }
            if (attacker == driver.Simulation.Player || victim == driver.Simulation.Player)
                numbers.Show(victim,hit.Damage);
        }

        LineRenderer Stroke(string name,bool loop,float width)
        {
            var line = new GameObject(name).AddComponent<LineRenderer>();
            line.transform.SetParent(world,false);
            line.sharedMaterial = GroundStrokes;
            line.loop = loop;
            line.positionCount = loop ? 64 : 2;
            line.startWidth = line.endWidth = width;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }
        static Vector3 At(Vec2 p) => new Vector3(p.X,0,p.Y);
        static void Ring(LineRenderer stroke, Vector3 position, float radius, Color tint)
        {
            stroke.startColor = stroke.endColor = SpellMesh.Fade(tint,GuideAlpha);
            position.y = .11f;
            for (int i=0;i<64;i++)
            {
                float a=i*Mathf.PI/32;
                stroke.SetPosition(i,position+new Vector3(Mathf.Cos(a)*radius,0,Mathf.Sin(a)*radius));
            }
        }
        Transform EmpoweredRing(MobileHero unit, Transform ring)
        {
            if (unit.Id != HeroId.Gale) return null;
            var gold = art.FootDecal(ArenaArt.FootTile.Gold,ring,"Empowered shot");
            gold.localScale = new Vector3(.54f,1,.54f);
            return gold;
        }

        void Rings(MobileHero p)
        {
            var router = driver.Router;
            var target = router.Pending.HasValue ? router.AimTarget : driver.Locked;
            // Selection has its own gold ring. Keep the team colour underneath it.
            var rival = driver.Simulation.Bot;
            hero.gameObject.SetActive(p.IsAlive);
            opponent.gameObject.SetActive(rival.IsAlive);
            hero.position = actors[p].Model.position;
            opponent.position = actors[rival].Model.position;
            if (playerBoost) playerBoost.gameObject.SetActive(p.Energy >= p.MaxEnergy || p.DoubleShotTime > 0);
            if (rivalBoost) rivalBoost.gameObject.SetActive(rival.Energy >= rival.MaxEnergy || rival.DoubleShotTime > 0);
            range.enabled = path.enabled = end.enabled = dashArrow.enabled = outline.enabled = false;
            if (!p.IsAlive || !router.Pending.HasValue)
            {
                Highlight(p,target);
                return;
            }

            var slot = router.Pending.Value;
            if (router.WaitingForPick && slot == Ability.W)
            {
                focus.enabled = false;
                range.enabled = true;
                Ring(range,At(p.Position),p.SkillRange(slot),HudKit.Aqua);
                return;
            }
            var spec = p.Skill(slot);
            var limit = p.CastLimit(slot,router.Destination());
            bool tracking = spec.Aim==AimMode.Target || spec.Aim==AimMode.Homing;
            bool failed = p.Blocked(slot,limit) || tracking && target==null;
            bool direct = spec.Aim==AimMode.Direction;
            bool fan = slot==Ability.Q && p.Id==HeroId.Ember;
            bool wall = spec.Aim==AimMode.Wall;
            bool firstHit = slot==Ability.Q && (p.Id==HeroId.Starbud || p.Id==HeroId.Moss);
            var point = tracking && target!=null ? target.Position : limit;
            if (firstHit) point = p.BoltEnd(limit,out target);
            Highlight(p,target);
            var destination = At(point);
            var origin = At(p.Position);
            Color tint = router.Cancelling || failed ? HudKit.Coral : p.Charging && p.Charge>=1 ? HudKit.Gold : HudKit.Hex(0x91faff);
            tint.a = GuideAlpha;
            bool fixedReturn = slot==Ability.E && (p.CanReturn || p.Clone?.IsAlive==true);
            range.enabled = !fixedReturn && p.SkillRange(slot)>0;
            if (range.enabled) Ring(range,origin,p.SkillRange(slot),tint);
            end.enabled = !wall && !fan;
            if (end.enabled)
            {
                float radius = spec.Aim==AimMode.Target && target!=null ? target.Radius+.12f : Mathf.Max(.42f,spec.Radius);
                Ring(end,destination,radius,tint);
            }
            path.enabled = spec.Aim!=AimMode.Self;
            path.startColor = path.endColor = SpellMesh.Fade(tint,.78f);
            path.SetPosition(0,origin+Vector3.up*.13f);
            path.SetPosition(1,destination+Vector3.up*.13f);
            var forward = (destination-origin).normalized;
            var side = Vector3.Cross(Vector3.up,forward);
            dashArrow.enabled = direct && !fan;
            if (dashArrow.enabled)
            {
                var tip = destination + Vector3.up*.15f;
                dashArrow.startColor = dashArrow.endColor = tint;
                dashArrow.SetPosition(0,tip-forward*.8f+side*.56f);
                dashArrow.SetPosition(1,tip);
                dashArrow.SetPosition(2,tip-forward*.8f-side*.56f);
            }
            outline.startColor = outline.endColor = tint;
            if (p.Id==HeroId.Gale && slot==Ability.R)
            {
                outline.enabled=true;
                outline.positionCount=64;
                Ring(outline,At(p.VolleyFocus(point)),MobileHero.VolleyRadius,router.Cancelling ? HudKit.Coral : HudKit.Gold);
            }
            else if (wall)
            {
                Vector3 wallAxis=At(SummonedUnit.WallAxis(p.Position,point));
                var axis=wallAxis*SummonedUnit.WallHalfLength;
                Rectangle(destination-axis,destination+axis,Vector3.Cross(Vector3.up,wallAxis)*SummonedUnit.WallThickness);
            }
            else if (fan)
            {
                outline.enabled=true;
                outline.positionCount=26;
                var pivot=origin+Vector3.up*.13f;
                outline.SetPosition(0,pivot);
                for (int i=0;i<=24;i++)
                {
                    float angle=MobileHero.SlashHalfAngle*(i/12f-1f);
                    var blade=Quaternion.AngleAxis(angle,Vector3.up)*forward;
                    outline.SetPosition(i+1,pivot+blade*p.SkillRange(slot));
                }
            }
            else if (direct && (!spec.Mobility || p.Id==HeroId.Ember))
            {
                float halfWidth = firstHit ? .48f : p.Id==HeroId.Ember && slot==Ability.R ? MobileHero.FireRadius : spec.Radius;
                Rectangle(origin,destination,side*halfWidth);
            }
        }

        void Highlight(MobileHero player,Unit target)
        {
            focus.enabled = player.IsAlive && player.CanHit(target);
            if (!focus.enabled) return;
            float radius = target.Radius + .35f;
            focus.transform.position = At(target.Position);
            focus.transform.localScale = new Vector3(radius,1,radius);
        }

        void Rectangle(Vector3 start,Vector3 finish,Vector3 width)
        {
            outline.enabled=true;
            outline.positionCount=4;
            start.y=finish.y=.13f;
            outline.SetPosition(0,start-width);
            outline.SetPosition(1,start+width);
            outline.SetPosition(2,finish+width);
            outline.SetPosition(3,finish-width);
        }
    }
}
