using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Starfall.Mobile.Core;
using Starfall.Mobile.Input;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Starfall.Mobile.Tests
{
    public partial class TouchMatch
    {
        const float OverlapStep = 1f / 30;
        static bool RecordOverlap => System.Environment.GetEnvironmentVariable("STARFALL_RECORD") == "1";
        static readonly FieldInfo MatchViewField = typeof(MatchDriver).GetField("view",BindingFlags.Instance | BindingFlags.NonPublic);

        [UnityTest]
        public IEnumerator StarfallAndArrowRainFollowTheirAnnouncedLandings()
        {
            foreach (bool redStars in new[] { false, true })
            {
                var playerId = redStars ? HeroId.Gale : HeroId.Starbud;
                game.RestartWith(playerId, redStars ? HeroId.Starbud : HeroId.Gale);
                yield return Reloaded(playerId);
                game.enabled = false;
                yield return CheckOverlappingUltimates(redStars, false);
            }

            game.RestartWith(HeroId.Starbud, HeroId.Gale);
            yield return Reloaded(HeroId.Starbud);
            game.enabled = false;
            yield return CheckOverlappingUltimates(false, true);
            game.Restart();
            yield return Reloaded(HeroId.Starbud);
            Assert.IsEmpty(game.Simulation.Effects);
        }

        IEnumerator CheckOverlappingUltimates(bool redStars, bool empty)
        {
            var match = game.Simulation;
            var star = redStars ? match.Bot : match.Player;
            var archer = redStars ? match.Player : match.Bot;
            // Keep the empty targets clear of the side waves at y = +/-14.
            var starPoint = empty ? new Vec2(-1,19) : new Vec2(-.8f,.15f);
            var rainPoint = empty ? new Vec2(1,-19) : new Vec2(.8f,.15f);
            var scene = empty ? "empty" : redStars ? "bridge-red-stars" : "bridge-blue-stars";
            var cameraPoint = empty ? starPoint : new Vec2(0,0);
            var mesh = GameObject.Find("Combat effects").GetComponent<MeshFilter>().sharedMesh;
            var cues = new List<SkillCue>();
            SkillEffect stars = null;
            int starLandings = 0;
            int countBefore = 0;
            int hitCount = 0;
            void Observe(SkillCue cue)
            {
                if (cue.Owner == archer && (cue.Kind == EffectKind.Volley || cue.Kind == EffectKind.Windstorm))
                    cues.Add(cue);
                // The AI can also trigger Detonate by shooting a star anchor. During
                // the R cue the field is still on the pulse it is about to resolve.
                if (cue.Owner == star && cue.Kind == EffectKind.Detonate &&
                    stars?.Owner == star && stars.Kind == EffectKind.Starfall &&
                    stars.Count == starLandings && stars.Age + .0001f >= stars.Next)
                {
                    starLandings++;
                    cues.Add(cue);
                }
            }
            void OnHit(CombatHit hit)
            {
                if (hit.Source == DamageSource.Storm && (hit.Attacker == star || hit.Attacker == archer))
                    hitCount++;
            }
            match.Cue += Observe;
            match.Hit += OnHit;
            match.Start();
            try
            {
                if (empty)
                {
                    MoveOverlapHero(star,new Vec2(-1,12));
                    MoveOverlapHero(archer,new Vec2(1,-12));
                    float mana = star.Mp;
                    Vector2 origin = GameObject.Find("Ability R").transform.position;
                    game.Router.Begin(Ability.R,88,origin);
                    Assert.AreEqual(Ability.R,game.Router.Pending);
                    game.Advance(.001f);
                    yield return RecordOverlapFrame(scene + "-stars", "00-aim", cameraPoint);
                    game.Router.Cancel();
                    game.Advance(.001f);
                    Assert.IsNull(game.Router.Pending);
                    Assert.IsEmpty(cues);
                    Assert.AreEqual(mana,star.Mp);
                    Assert.AreEqual(0,star.Cooldowns[Ability.R]);
                    Assert.IsFalse(match.Effects.Any(e=>e.Kind==EffectKind.Starfall));
                    yield return RecordOverlapFrame(scene + "-stars", "01-cancel", cameraPoint);
                }
                else
                {
                    // Bring both combatants to the bridge. Lane units still follow their rules.
                    MoveOverlapHero(star,new Vec2(-2.7f,1.7f));
                    MoveOverlapHero(archer,new Vec2(2.1f,-1.35f));
                    Assert.IsTrue(archer.Cast(Ability.W,star.Position,star));
                    Assert.AreSame(star,archer.Marked);
                }
                game.Advance(.001f);
                yield return RecordOverlapFrame(empty ? scene + "-stars" : scene,"02-before",cameraPoint);
                if (empty) yield return RecordOverlapFrame(scene + "-rain","02-before",rainPoint);
                Assert.IsTrue(star.Cast(Ability.R,starPoint));
                Assert.IsTrue(archer.Cast(Ability.R,rainPoint));
                stars = match.Effects.Single(e=>e.Kind==EffectKind.Starfall && e.Owner==star);
                var rain = match.Effects.Single(e=>e.Kind==EffectKind.Volley && e.Owner==archer);

                int peakVertices = 0;
                for (int tick=0;tick<78;tick++)
                {
                    // The marked unit takes one sidestep while it is still inside the lock area.
                    if (!empty && tick==5) star.Move(new Vec2(0,-1),.1f);
                    var starFocus = stars.Focus;
                    float starRadius = stars.Count==3 ? stars.Radius : MobileHero.StarImpactRadius;
                    var rainFocus = archer.Marked != null && archer.Marked.IsAlive &&
                        Vec2.Distance(archer.Marked.Position,rain.End) <= rain.Radius ? archer.Marked.Position : rain.End;

                    game.Advance(OverlapStep);
                    peakVertices = Mathf.Max(peakVertices,mesh.vertexCount);
                    bool impact = cues.Count > countBefore;
                    foreach (var cue in cues.Skip(countBefore))
                    {
                        bool fallingStar = cue.Owner == star;
                        var focus = fallingStar ? starFocus : rainFocus;
                        float radius = fallingStar ? starRadius : MobileHero.VolleyRadius;
                        Assert.AreEqual(focus.X,cue.End.X,.00001f,scene);
                        Assert.AreEqual(focus.Y,cue.End.Y,.00001f,scene);
                        Assert.AreEqual(radius,cue.Radius,.00001f,scene);
                        if (RecordOverlap)
                            Debug.Log($"Landing {scene} tick={tick+1} {cue.Kind} x={cue.End.X} y={cue.End.Y} radius={cue.Radius}");
                        var edge = new Vector3(focus.X+(fallingStar ? radius : 0),.14f,focus.Y);
                        Assert.IsTrue(HasOverlapVertex(mesh,0,edge),scene+" impact missing");
                    }
                    countBefore = cues.Count;

                    if (stars.Owner == star && stars.Kind == EffectKind.Starfall)
                        AssertOverlapWarning(mesh,stars.Focus,stars.Count==3 ? stars.Radius : MobileHero.StarImpactRadius,.17f,star.Team);
                    if (rain.Owner == archer && rain.Kind == EffectKind.Volley)
                        AssertOverlapWarning(mesh,rain.Focus,MobileHero.VolleyRadius,.16f,archer.Team);
                    if (tick == 7)
                    {
                        var vertices = mesh.vertices;
                        float matchTime = match.Time;
                        match.Paused = true;
                        game.Advance(.1f);
                        Assert.AreEqual(matchTime,match.Time);
                        CollectionAssert.AreEqual(vertices,mesh.vertices);
                        match.Paused = false;
                    }
                    if (RecordOverlap && (tick%3==0 || impact || tick==9 || tick==12 || tick==77))
                    {
                        string frame = (tick+3).ToString("D2") + (impact ? "-land" : "");
                        yield return RecordOverlapFrame(empty ? scene + "-stars" : scene,frame,cameraPoint);
                        if (empty) yield return RecordOverlapFrame(scene + "-rain",frame,rainPoint);
                    }
                }
                Assert.AreEqual(4,cues.Count(c=>c.Owner==star),scene);
                Assert.AreEqual(5,cues.Count(c=>c.Owner==archer),scene);
                Assert.That(peakVertices,Is.InRange(1,8192),scene);
                if (RecordOverlap) Debug.Log($"Landing {scene} peak vertices={peakVertices}");
                Assert.AreEqual(EffectKind.Windstorm,cues.Last(c=>c.Owner==archer).Kind);
                Assert.IsFalse(match.Effects.Any(e=>e.Kind==EffectKind.Starfall || e.Kind==EffectKind.Volley));
                if (empty) Assert.AreEqual(0,hitCount,"An unoccupied radius still has a landing cue");
            }
            finally
            {
                match.Cue -= Observe;
                match.Hit -= OnHit;
            }
        }

        [UnityTest]
        public IEnumerator RecordRiverChargeAndBankWall()
        {
            if (!RecordOverlap) yield break;
            game.RestartWith(HeroId.Gale,HeroId.Starbud);
            yield return Reloaded(HeroId.Gale);
            game.enabled = false;
            var match = game.Simulation;
            MoveOverlapHero(match.Player,new Vec2(-1.3f,4));
            MoveOverlapHero(match.Bot,new Vec2(4,5.2f));
            match.Start();
            game.Cast(Ability.W,match.Bot.Position,match.Bot);
            Assert.AreSame(match.Bot,match.Player.Marked);
            game.Advance(.001f);
            yield return RecordOverlapFrame("river-charge","00-before",new Vec2(0,4.5f));
            Vector2 start = GameObject.Find("Ability Q").transform.position;
            game.Router.Begin(Ability.Q,89,start);
            var direction = start - new Vector2(80,0)*game.Hud.Scale;
            game.Router.Aim(89,direction);
            var move = new PointerEventData(EventSystem.current) {
                pointerId=90,position=GameObject.Find("Move").transform.position
            };
            game.Stick.OnPointerDown(move);
            move.position += Vector2.up*65*game.Hud.Scale;
            game.Stick.OnDrag(move);
            for (int tick=0;tick<38;tick++)
            {
                if (tick==12) game.Stick.OnPointerUp(move);
                game.Advance(OverlapStep);
                if (tick%3==0)
                    yield return RecordOverlapFrame("river-charge",(tick+1).ToString("D2")+"-draw",new Vec2(0,4.5f));
            }
            game.Router.Release(89,direction);
            Assert.IsTrue(match.Effects.Any(e=>e.Kind==EffectKind.Arrow && e.Owner==match.Player));
            for (int tick=0;tick<21;tick++)
            {
                game.Advance(OverlapStep);
                if (tick%3==0)
                    yield return RecordOverlapFrame("river-charge",(tick+39).ToString("D2")+"-release",new Vec2(0,4.5f));
            }
            game.RestartWith(HeroId.Moss,HeroId.Gale);
            yield return Reloaded(HeroId.Moss);
            game.enabled = false;
            match = game.Simulation;
            var bank = new Vec2(1.8f,5.8f);
            MoveOverlapHero(match.Player,new Vec2(-1,5.8f));
            MoveOverlapHero(match.Bot,new Vec2(4,5.8f));
            match.Start();
            game.Advance(.001f);
            yield return RecordOverlapFrame("bank-wall","00-before",bank);
            game.Cast(Ability.W,bank);
            Assert.IsTrue(match.Units.Any(u=>u.Kind==UnitKind.Wall && u.Team==Team.Blue));
            Assert.IsTrue(match.Bot.Cast(Ability.R,bank));
            for (int tick=0;tick<124;tick++)
            {
                game.Advance(OverlapStep);
                if ((tick<67 && tick%3==0) || tick==118 || tick==123)
                    yield return RecordOverlapFrame("bank-wall",(tick+1).ToString("D3"),bank);
            }
            Assert.IsFalse(match.Units.Any(u=>u.Kind==UnitKind.Wall && u.Team==Team.Blue && u.IsAlive));
        }

        static void MoveOverlapHero(MobileHero hero, Vec2 destination)
        {
            var delta = destination - hero.Position;
            hero.Move(delta.Normalized,delta.Length/hero.Speed);
        }

        static bool HasOverlapVertex(Mesh mesh, int layer, Vector3 point)
        {
            var vertices = mesh.vertices;
            return mesh.GetTriangles(layer).Any(i=>(vertices[i]-point).sqrMagnitude<.000001f);
        }

        static void AssertOverlapWarning(Mesh mesh, Vec2 focus, float radius, float height, Team team)
        {
            var edge = new Vector3(focus.X+radius,height,focus.Y);
            Assert.IsTrue(HasOverlapVertex(mesh,1,edge),"Missing next landing boundary");
            // The red warning has a chevron pointing in from the right-hand edge.
            var tip = edge - Vector3.right*.38f;
            var vertices = mesh.vertices;
            var colors = mesh.colors32;
            bool danger = mesh.GetTriangles(1).Any(i => (vertices[i]-tip).sqrMagnitude < .003f &&
                colors[i].r > 190 && colors[i].g < 50);
            Assert.AreEqual(team == Team.Red,danger,"Hostile marker must follow the caster's team");
        }

        IEnumerator RecordOverlapFrame(string scene, string frame, Vec2 focus)
        {
            if (!RecordOverlap) yield break;
            var cam = game.FollowCamera;
            var hud = game.Hud.GetComponent<Canvas>();
            var scaler = hud.GetComponent<CanvasScaler>();
            var oldTarget = cam.targetTexture;
            var oldPosition = cam.transform.position;
            var oldMode = hud.renderMode;
            var oldWorldCamera = hud.worldCamera;
            bool cameraEnabled = cam.enabled, scalerEnabled = scaler.enabled;
            float zoom = cam.orthographicSize, aspect = cam.aspect, plane = hud.planeDistance, scale = hud.scaleFactor;
            try
            {
                cam.enabled = scaler.enabled = false;
                hud.renderMode = RenderMode.ScreenSpaceCamera;
                hud.worldCamera = cam;
                hud.planeDistance = 2;
                var oldOffset = oldPosition - new Vector3(focus.X,0,focus.Y);
                var capturePosition = oldPosition - Vector3.ProjectOnPlane(oldOffset,cam.transform.forward);
                cam.transform.position = capturePosition;
                cam.orthographicSize = 7;
                foreach (var size in new[] { new Vector2Int(2340,1080), new Vector2Int(1024,768) })
                {
                    var target = RenderTexture.GetTemporary(size.x,size.y,24);
                    try
                    {
                        cam.targetTexture = target;
                        cam.aspect = (float)size.x/size.y;
                        hud.scaleFactor = Mathf.Min(size.x/1160f,size.y/720f);
                        ReprojectOverlapLabels(cam);
                        Save(cam,target,$"impact-readability/{size.x}/{scene}/{frame}");
                    }
                    finally
                    {
                        cam.targetTexture = oldTarget;
                        RenderTexture.ReleaseTemporary(target);
                    }
                }
            }
            finally
            {
                cam.transform.position = oldPosition;
                cam.orthographicSize = zoom;
                cam.aspect = aspect;
                cam.enabled = cameraEnabled;
                hud.renderMode = oldMode;
                hud.worldCamera = oldWorldCamera;
                hud.planeDistance = plane;
                hud.scaleFactor = scale;
                scaler.enabled = scalerEnabled;
                Canvas.ForceUpdateCanvases();
            }
            yield return null;
        }

        void ReprojectOverlapLabels(Camera camera)
        {
            // Capture at a fixed camera without advancing the match or re-animating the
            // world. Unit bars are the HUD elements anchored to world positions.
            Canvas.ForceUpdateCanvases();
            var view = MatchViewField.GetValue(game);
            var actors = (IDictionary)view.GetType().GetField("actors",BindingFlags.Instance | BindingFlags.NonPublic).GetValue(view);
            var match = game.Simulation;
            var size = ((RectTransform)game.Hud.transform.Find("World labels")).rect.size;
            foreach (DictionaryEntry entry in actors)
            {
                var unit = (Unit)entry.Key;
                var actor = entry.Value;
                var type = actor.GetType();
                var model = (Transform)type.GetField("Model").GetValue(actor);
                var label = type.GetField("Label").GetValue(actor);
                label.GetType().GetMethod("Draw").Invoke(label,new object[] {
                    unit, model.position, camera, size, match.Player, match.Bot
                });
            }
        }
    }
}
