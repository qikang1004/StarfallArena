using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Starfall.Mobile.Core;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Starfall.Mobile.Tests
{
    public partial class TouchMatch
    {
        [UnityTest] public IEnumerator StartideHealthClearsTheCrownAndTheHeadIsSelectable()
        {
            game.enabled = false;
            var match = game.Simulation;
            match.Start();
            var boss = match.Units.Single(u=>u.Kind==UnitKind.Boss && u.Position.Y>0);
            var player = match.Player;
            var approach = boss.Position-new Vec2(3,0)-player.Position;
            player.Move(approach,approach.Length/player.Speed);
            game.Advance(1f/30);
            Canvas.ForceUpdateCanvases();
            var camera = game.FollowCamera;
            var model = GameObject.Find("Battle World").transform.Cast<Transform>()
                .Single(t=>t.name=="Neutral Boss" && t.position.z>0);
            var body = model.Find("Body");
            var top = body.GetComponent<MeshFilter>().sharedMesh.bounds.max.y;
            var crown = camera.WorldToScreenPoint(body.TransformPoint(Vector3.up*top));
            float footX = camera.WorldToScreenPoint(model.position).x;
            var labels = (RectTransform)game.Hud.transform.Find("World labels");
            var bar = labels.Cast<RectTransform>().Single(t=>t.gameObject.activeSelf && t.name=="Health" &&
                Mathf.Abs(t.position.x-footX)<2 && Mathf.Abs(t.position.y-crown.y)<camera.pixelHeight*.1f);
            Assert.Greater(bar.position.y-5*game.Hud.Scale,crown.y,"Boss health must clear the painted crown");
            game.SelectAt(crown);
            Assert.AreSame(boss,game.Target);
            yield return null;
        }

        [UnityTest] public IEnumerator PaintedWallCoversTheBlockingSegment()
        {
            foreach (var aim in new[] { new Vec2(0,4), new Vec2(3,3), new Vec2(4,0) })
            {
                game.RestartWith(HeroId.Moss,HeroId.Starbud);
                yield return Reloaded(HeroId.Moss);
                game.enabled = false;
                // Center all three casts on the same open lane. The spawn-side trees and
                // shoreline rocks would occlude different parts of each wall.
                var player = game.Simulation.Player;
                var centerPoint = new Vec2(-9,0);
                var approach = centerPoint-aim-player.Position;
                player.Move(approach,approach.Length/player.Speed);
                game.Cast(Ability.W,centerPoint);
                game.Advance(1f/30);
                var wall = game.Simulation.Units.OfType<SummonedUnit>().Single(u=>u.Kind==UnitKind.Wall);
                var model = GameObject.Find("Blue Wall");
                var camera = game.FollowCamera;
                var rt = RenderTexture.GetTemporary(640,640,24);
                Texture2D painted = null, control = null;
                try
                {
                    camera.targetTexture = rt;
                    camera.aspect = 1;
                    camera.orthographicSize = 3.5f;
                    camera.transform.position = model.transform.position-camera.transform.forward*32;
                    painted = Capture(camera,rt);
                    string direction = aim.X==0 ? "horizontal" : aim.Y==0 ? "vertical" : "diagonal";
                    if (System.Environment.GetEnvironmentVariable("STARFALL_RECORD")=="1")
                        WriteFrame(painted,"gemini-v2-integration/wall-"+direction);
                    model.SetActive(false);
                    control = Capture(camera,rt);
                    var axis = new Vector3(wall.Axis.X,0,wall.Axis.Y);
                    var normal = Vector3.Cross(axis,Vector3.up);
                    // The two renders differ only by the wall. Look for painted rock across
                    // the width of each cross section, including both ends of the blocking line.
                    for (int step=-25;step<=25;step++)
                    {
                        var center = model.transform.position+axis*(step*wall.HalfLength/25);
                        int ink = 0;
                        for (int j=-8;j<=8;j++)
                        {
                            var pixel = camera.WorldToScreenPoint(center+normal*(j*SummonedUnit.WallThickness/8));
                            int x = (int)pixel.x, y = (int)pixel.y;
                            var delta = painted.GetPixel(x,y)-control.GetPixel(x,y);
                            if (Mathf.Abs(delta.r)+Mathf.Abs(delta.g)+Mathf.Abs(delta.b)>.08f) ink++;
                        }
                        Assert.GreaterOrEqual(ink,3,$"{direction} gap at {step*wall.HalfLength/25:F2}");
                    }
                }
                finally
                {
                    camera.targetTexture = null;
                    RenderTexture.ReleaseTemporary(rt);
                    Object.Destroy(painted);
                    Object.Destroy(control);
                }
            }
        }

        [UnityTest] public IEnumerator RunningFramesCoverEveryViewAndReturnToIdle()
        {
            bool record = System.Environment.GetEnvironmentVariable("STARFALL_RECORD")=="1";
            foreach (HeroId id in System.Enum.GetValues(typeof(HeroId)))
            {
                if (id!=game.Simulation.Player.Id)
                {
                    game.RestartWith(id,HeroId.Starbud);
                    yield return Reloaded(id);
                }
                game.enabled = false;
                var body = GameObject.Find("Blue Hero").transform.Find("Body");
                var skin = body.GetComponent<Renderer>();
                bool leftFront = id == HeroId.Moss || id == HeroId.Dusk;
                Assert.AreEqual(leftFront ? -1 : 1,Mathf.Sign(body.localScale.x),id.ToString());
                var move = Touch("Move",45);
                var origin = move.position;
                game.Stick.OnPointerDown(move);
                foreach (var (dir,suffix) in new[] { (Vector2.right,"_side"),(Vector2.up,"_back"),(Vector2.down,"") })
                {
                    string file = "hero_"+id.ToString().ToLowerInvariant()+suffix;
                    var frames = new HashSet<string>();
                    move.position = origin+dir*90*game.Hud.Scale;
                    game.Stick.OnDrag(move);
                    for (int tick=0;tick<60;tick++)
                    {
                        game.Advance(1f/60);
                        string texture = skin.sharedMaterial.mainTexture.name;
                        Assert.AreEqual(suffix=="" && leftFront ? -1 : 1,Mathf.Sign(body.localScale.x),file);
                        if (texture!=file)
                        {
                            StringAssert.IsMatch("^"+file+"_run_[0-5]$",texture);
                            frames.Add(texture);
                        }
                        if (record && tick%2==0)
                            RecordTurn(body,"runs/"+id+(suffix=="" ? "_front" : suffix)+"/"+tick.ToString("D3"));
                        if (record && tick==20 && suffix=="_side")
                            yield return RecordOverlapFrame("runs-"+id,"side",game.Simulation.Player.Position);
                    }
                    Assert.AreEqual(6,frames.Count,file);
                }
                game.Stick.OnPointerUp(move);
                for (int i=0;i<15;i++) game.Advance(1f/60);
                Assert.AreEqual("hero_"+id.ToString().ToLowerInvariant(),skin.sharedMaterial.mainTexture.name);
                Assert.AreEqual(leftFront ? -1 : 1,Mathf.Sign(body.localScale.x));
            }
        }

        [UnityTest] public IEnumerator RedStarbudRunsAsFlamehornAndSharesTheStrideMesh()
        {
            game.enabled = false;
            var bot = game.Simulation.Bot;
            var body = GameObject.Find("Red Hero").transform.Find("Body");
            var skin = body.GetComponent<Renderer>();
            var filter = body.GetComponent<MeshFilter>();
            bool record = System.Environment.GetEnvironmentVariable("STARFALL_RECORD")=="1";
            Mesh stride = null;
            // Move before the first player command, so AI decisions cannot turn the test subject.
            foreach (var (dir,suffix) in new[] { (Vector2.left,"_side"),(Vector2.up,"_back"),(Vector2.down,"") })
            {
                string file = "hero_flamehorn"+suffix;
                var frames = new HashSet<Material>();
                for (int tick=0;tick<60;tick++)
                {
                    if (tick%2==0) bot.Move(new Vec2(dir.x,dir.y),1f/30);
                    game.Advance(1f/60);
                    Assert.AreEqual(suffix=="" ? 1 : -1,Mathf.Sign(body.localScale.x),file);
                    if (tick>0)
                    {
                        StringAssert.IsMatch("^"+file+"_run_[0-5]$",skin.sharedMaterial.name);
                        frames.Add(skin.sharedMaterial);
                        if (!stride) stride = filter.sharedMesh;
                        Assert.AreSame(stride,filter.sharedMesh);
                    }
                    if (record && tick%2==0)
                        RecordTurn(body,"runs/Flamehorn"+(suffix=="" ? "_front" : suffix)+"/"+tick.ToString("D3"));
                }
                Assert.AreEqual(6,frames.Count,file);
                var frozen = skin.sharedMaterial;
                game.Pause();
                game.Advance(.25f);
                Assert.AreSame(frozen,skin.sharedMaterial);
                game.Resume();
            }
            game.Advance(.2f);
            Assert.AreEqual("hero_flamehorn",skin.sharedMaterial.name);
            Assert.Greater(body.localScale.x,0);
            Assert.IsFalse(game.Simulation.Started);
            yield return null;
        }

        [UnityTest] public IEnumerator HeroAttacksUseTheirOwnFourPaintedBrushes()
        {
            foreach (HeroId id in System.Enum.GetValues(typeof(HeroId)))
            {
                if (id!=game.Simulation.Player.Id)
                {
                    game.RestartWith(id,HeroId.Starbud);
                    yield return Reloaded(id);
                }
                game.enabled = false;
                var match = game.Simulation;
                match.Start();
                var hero = match.Player;
                var bot = match.Bot;
                var gap = bot.Position-hero.Position;
                hero.Move(gap,(gap.Length-1.1f)/hero.Speed);
                Assert.IsTrue(hero.Attack(bot),id.ToString());
                var mesh = GameObject.Find("Combat effects").GetComponent<MeshFilter>().sharedMesh;
                var uv = new List<Vector3>();
                var cells = new HashSet<int>();
                // The opposing Flamehorn's first basic attack is delayed by 1.5 seconds.
                for (int i=0;i<(id==HeroId.Starbud ? 115 : 12);i++)
                {
                    game.Advance(1f/60);
                    mesh.GetUVs(0,uv);
                    foreach (var p in uv)
                        if (p.z<-.5f) cells.Add(Mathf.FloorToInt(p.x*8)+8*Mathf.FloorToInt((1-p.y)*4));
                }
                int index = System.Array.IndexOf(new[] {"Starbud","Flamehorn","Ember","Gale",
                    "Tide","Moss","Dusk"},id.ToString());
                for (int i=0;i<(id==HeroId.Starbud ? 8 : 4);i++)
                    CollectionAssert.Contains(cells,index*4+i,id+" brush "+i);
            }
        }

        [UnityTest] public IEnumerator TowerDamageAndRuinsFollowActualBattle()
        {
            game.enabled = false;
            var match = game.Simulation;
            var world = GameObject.Find("Battle World").transform;
            var towers = match.Units.Where(u=>u.Kind==UnitKind.Tower && u.Team==Team.Blue).ToArray();
            Transform Model(Unit unit) => world.Cast<Transform>().Single(t=>t.name=="Blue "+unit.Kind &&
                t.position.x==unit.Position.X && t.position.z==unit.Position.Y);
            string Painting(Transform t) => t.Find("Body").GetComponent<Renderer>().sharedMaterial.mainTexture.name;
            var middle = Model(towers.Single(t=>t.Position.Y==0));
            if (System.Environment.GetEnvironmentVariable("STARFALL_RECORD")=="1")
                RecordTurn(middle.Find("Body"),"tower-0");
            var top = middle.Find("Body/Attack core");
            var initial = top.localPosition;
            match.Start();
            game.Advance(.1f);
            Assert.AreNotEqual(initial,top.localPosition);
            game.Pause();
            var frozen = top.localPosition;
            game.Advance(.5f);
            Assert.AreEqual(frozen,top.localPosition);
            game.Resume();
            bool damaged = false, ruined = false;
            for (int i=0;i<2400 && !match.Winner.HasValue;i++)
            {
                match.Step(.25f,default);
                if (ruined || !towers.Any(t=>t.Hp<t.MaxHp*.5f && (t.IsAlive!=damaged))) continue;
                game.Advance(.001f);
                foreach (var tower in towers)
                {
                    var model = Model(tower);
                    int slot = !tower.IsAlive ? 3 : tower.Hp<tower.MaxHp*.5f ? 2 : 0;
                    Assert.IsTrue(model.gameObject.activeSelf);
                    Assert.AreEqual("tower_blue_parts_"+slot,Painting(model));
                    Assert.AreEqual(tower.IsAlive,model.Find("Body/Attack core").gameObject.activeSelf);
                    if (slot==0 || slot==2 && damaged || slot==3 && ruined) continue;
                    if (slot==2) damaged = true;
                    else ruined = true;
                    if (System.Environment.GetEnvironmentVariable("STARFALL_RECORD")=="1")
                        RecordTurn(model.Find("Body"),"tower-"+slot);
                }
            }
            Assert.IsTrue(damaged && ruined);
            game.Advance(.001f);
            Assert.AreEqual(Team.Red,match.Winner);
            var crystal = Model(match.Units.Single(u=>u.Kind==UnitKind.Base && u.Team==Team.Blue));
            Assert.AreEqual("core_blue_parts_3",Painting(crystal));
            Assert.IsFalse(crystal.Find("Body/Main crystal").gameObject.activeSelf);
            Assert.IsFalse(crystal.Find("Body/Ornament").gameObject.activeSelf);
            var result = GameObject.Find("Match result").GetComponentsInChildren<Image>();
            Assert.AreEqual(2,result.Count(img=>img.sprite && img.sprite.name.StartsWith("Portrait_")));
            yield return null;
        }
    }
}
