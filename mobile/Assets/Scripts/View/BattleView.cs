using System.Collections.Generic;
using Starfall.Mobile.Core;
using Starfall.Mobile.Input;
using Starfall.Mobile.UI;
using UnityEngine;
using UnityEngine.Rendering;

namespace Starfall.Mobile.View
{
    // One presenter per live unit. Reuse minion meshes and UI across successive waves.
    public sealed class BattleView
    {
        sealed class Actor
        {
            public Transform Model;
            public Renderer Skin;
            public UnitLabel Label;
            public float Flash;
            public int Frame;
        }
        readonly MatchDriver driver;
        readonly Camera camera;
        readonly Transform world;
        readonly ArenaArt art;
        readonly Dictionary<Unit,Actor> actors = new Dictionary<Unit,Actor>(96);
        readonly List<Unit> stale = new List<Unit>(48);
        readonly Stack<Actor>[] reserves = { new Stack<Actor>(), new Stack<Actor>() };
        readonly MaterialPropertyBlock flash = new MaterialPropertyBlock();
        readonly LineRenderer hero, focus, range, path, end;
        readonly DamageNumbers numbers;
        static readonly int FlashId = Shader.PropertyToID("_Flash");
        int frame;
        Vector3 center;

        public BattleView(MatchDriver owner)
        {
            driver = owner;
            camera = owner.FollowCamera;
            world = new GameObject("Battle World").transform;
            art = new ArenaArt(owner.Garden);
            art.CreateMap(world);
            numbers = new DamageNumbers(owner.Hud);
            hero = Stroke("Player ring",true,.067f);
            focus = Stroke("Target ring",true,.08f);
            range = Stroke("Skill range",true,.052f);
            path = Stroke("Aim path",false,.17f);
            end = Stroke("Target area",true,.1f);
        }

        Actor Spawn(Unit unit)
        {
            if (unit.Kind == UnitKind.Minion && reserves[(int)unit.Team].Count > 0)
                return reserves[(int)unit.Team].Pop();
            var model = art.CreateModel(unit.Kind,unit.Team,world);
            return new Actor { Model = model, Skin = model.GetComponent<Renderer>(), Label = new UnitLabel(unit,driver.Hud) };
        }

        public void Render(float dt)
        {
            var match = driver.Simulation;
            var player = match.Player;
            // Leave room for combat ahead and under the top HUD. Snap on recall or respawn.
            float lookAhead = Mathf.Clamp(2.65f - (player.Position.X-19)*.5f,0,2.65f);
            // On long phones, keep the opening fight above the right-hand controls.
            float offset = Mathf.Lerp(1.65f,3.05f,Mathf.InverseLerp(1.45f,1.9f,camera.aspect));
            var goal = At(driver.RenderPosition) + new Vector3(lookAhead,0,-offset);
            center = dt <= 0 || (center-goal).sqrMagnitude > 60 ? goal : Vector3.Lerp(center, goal, 1-Mathf.Exp(-17*dt));
            camera.orthographicSize = Mathf.Max(8.55f,11.8f/camera.aspect);
            camera.transform.position = center - camera.transform.forward * 32;
            frame++;
            var units = match.Units;
            for (int i=0;i<units.Count;i++)
            {
                var u=units[i];
                if (!actors.TryGetValue(u,out Actor actor)) actors.Add(u,actor=Spawn(u));
                actor.Frame = frame;
                var t = actor.Model;
                if (t.gameObject.activeSelf != u.IsAlive) t.gameObject.SetActive(u.IsAlive);
                if (u.IsAlive)
                {
                    Vector3 position = At(u == player ? driver.RenderPosition : u.Position);
                    if (u == player || u.Structure || dt <= 0 || (position-t.position).sqrMagnitude > 54)
                        t.position = position;
                    else t.position = Vector3.Lerp(t.position,position,1-Mathf.Exp(-28*dt));
                    if (actor.Flash > 0)
                    {
                        actor.Flash = Mathf.Max(0,actor.Flash-dt);
                        flash.SetFloat(FlashId,actor.Flash*4);
                        actor.Skin.SetPropertyBlock(actor.Flash <= 0 ? null : flash);
                    }
                    if (!u.Structure)
                    {
                        float beat = Mathf.Sin(match.Time*8 + i*2.7f)*.018f - actor.Flash*.68f;
                        t.localScale = new Vector3(1-beat*.35f,1+beat,1-beat*.35f);
                    }
                }
                actor.Label.Draw(u,t.position,camera,driver.Hud.World.rect.size);
            }
            if (actors.Count != units.Count)
            {
                stale.Clear();
                foreach(var pair in actors) if (pair.Value.Frame != frame) stale.Add(pair.Key);
                foreach(var u in stale)
                {
                    var a = actors[u];
                    a.Model.gameObject.SetActive(false);
                    a.Label.Hide();
                    a.Flash = 0;
                    a.Skin.SetPropertyBlock(null);
                    reserves[(int)u.Team].Push(a);
                    actors.Remove(u);
                }
            }
            numbers.Tick(camera,driver.Hud.World.rect.size,dt);
            Rings(player);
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
                Vector2 top = camera.WorldToScreenPoint(pair.Value.Model.position + Vector3.up * UnitLabel.Height(u.Kind));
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

        public void Impact(Unit attacker, Unit victim, float damage)
        {
            if (actors.TryGetValue(victim,out var actor)) actor.Flash = .14f;
            if (attacker == driver.Simulation.Player || victim == driver.Simulation.Player)
                numbers.Show(victim,damage);
        }

        LineRenderer Stroke(string name,bool loop,float width)
        {
            var line = new GameObject(name).AddComponent<LineRenderer>();
            line.transform.SetParent(world,false);
            line.sharedMaterial = driver.Strokes;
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
            stroke.startColor = stroke.endColor = tint;
            position.y = .11f;
            for (int i=0;i<64;i++)
            {
                float a=i*Mathf.PI/32;
                stroke.SetPosition(i,position+new Vector3(Mathf.Cos(a)*radius,0,Mathf.Sin(a)*radius));
            }
        }
        void Rings(MobileHero p)
        {
            var router = driver.Router;
            var target = driver.Locked;
            hero.enabled = p.IsAlive;
            if (hero.enabled) Ring(hero,actors[p].Model.position,.98f,HudKit.Aqua);
            focus.enabled = p.IsAlive && p.CanHit(target);
            if (focus.enabled) Ring(focus,At(target.Position),target.Radius+.35f,HudKit.Gold);
            range.enabled = path.enabled = end.enabled = router.Pending.HasValue;
            if (!range.enabled) return;
            var slot = router.Pending.Value;
            var destination = At(router.Destination());
            Color tint = router.Cancelling ? HudKit.Coral : HudKit.Hex(0x91faff);
            Ring(range,At(p.Position),MobileHero.RangeFor(slot),tint);
            Ring(end,destination,slot == Ability.R ? 3.25f : .53f,tint);
            path.startColor = path.endColor = tint;
            path.SetPosition(0,At(p.Position)+Vector3.up*.13f);
            path.SetPosition(1,destination+Vector3.up*.13f);
        }
    }
}
