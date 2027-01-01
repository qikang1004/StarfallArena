using System.Collections;
using System.Linq;
using NUnit.Framework;
using Starfall.Mobile.Core;
using Starfall.Mobile.View;
using UnityEngine;
using UnityEngine.TestTools;

namespace Starfall.Mobile.Tests
{
    public partial class TouchMatch
    {
        void RecordTurn(Transform body, string path)
        {
            var cam = game.FollowCamera;
            var position = cam.transform.position;
            float size = cam.orthographicSize, aspect = cam.aspect;
            var rt = RenderTexture.GetTemporary(480,420,24);
            try
            {
                cam.targetTexture = rt;
                cam.aspect = (float)rt.width/rt.height;
                cam.orthographicSize = 2.1f;
                cam.transform.position = body.parent.position+cam.transform.up*.97f-cam.transform.forward*32;
                Save(cam,rt,"multiview/"+path);
            }
            finally
            {
                cam.targetTexture = null;
                cam.aspect = aspect;
                cam.orthographicSize = size;
                cam.transform.position = position;
                RenderTexture.ReleaseTemporary(rt);
            }
        }

        [UnityTest] public IEnumerator EightWayWalkingAndAimingKeepTheShoePivotOverTheRing()
        {
            bool record = System.Environment.GetEnvironmentVariable("STARFALL_RECORD") == "1";
            var directions = new[] { Vector2.up, new Vector2(1,1), Vector2.right, new Vector2(1,-1),
                Vector2.down, new Vector2(-1,-1), Vector2.left, new Vector2(-1,1) };
            foreach (var id in new[] { HeroId.Starbud, HeroId.Gale })
            {
                if (id != game.Simulation.Player.Id)
                {
                    game.RestartWith(id,HeroId.Starbud);
                    yield return Reloaded(id);
                }
                game.enabled = false;
                var body = GameObject.Find("Blue Hero").transform.Find("Body");
                var ring = GameObject.Find("Blue foot glow").transform;
                var skin = body.GetComponent<Renderer>();
                var filter = body.GetComponent<MeshFilter>();
                var move = Touch("Move",43);
                var origin = move.position;
                game.Stick.OnPointerDown(move);
                var q = Touch("Ability Q",44);
                float sign = 1;
                for (int pass=0;pass<2;pass++)
                {
                    if (pass==1) game.Router.Begin(Ability.Q,44,q.position);
                    for (int i=0;i<directions.Length;i++)
                    {
                        var dir = directions[i];
                        if (dir.x != 0) sign = Mathf.Sign(dir.x);
                        var drag = dir.normalized*70*game.Hud.Scale;
                        move.position = pass==0 ? origin+drag : origin-drag;
                        game.Stick.OnDrag(move);
                        if (pass==1) game.Router.Aim(44,q.position+drag);
                        string suffix = dir.y>0 ? "_back" : dir.y<0 ? "" : "_side";
                        string file = (id==HeroId.Gale ? "hero_gale" : "hero_starbud")+suffix;
                        int footX = id==HeroId.Gale ? (dir.y>0 ? 301 : dir.y<0 ? 261 : 286)
                            : (dir.y>0 ? 221 : dir.y<0 ? 211 : 223);
                        for (int frame=0;frame<8;frame++)
                        {
                            game.Advance(1f/60);
                            string texture = skin.sharedMaterial.mainTexture.name;
                            bool running = texture != file;
                            if (running) StringAssert.IsMatch("^"+file+"_run_[0-5]$",texture);
                            Assert.AreEqual(sign,Mathf.Sign(body.localScale.x),file);
                            var bounds = filter.sharedMesh.bounds;
                            var shoe = body.TransformPoint(bounds.min+Vector3.right*((running ? 256 : footX)*bounds.size.x/512));
                            Assert.AreEqual(ring.position.x,shoe.x,.0001f,file);
                            Assert.AreEqual(ring.position,body.parent.position);
                            Assert.AreEqual(0,bounds.min.y,.0001f,file);
                            if (record && (pass==0 || frame==7))
                                RecordTurn(body,id+(pass==0 ? "/walk/" : "/aim/")+(8*i+frame).ToString("D3"));
                        }
                    }
                }
                game.Router.Cancel();
                game.Stick.OnPointerUp(move);
                game.Advance(.2f);
                Assert.AreEqual(-1,Mathf.Sign(body.localScale.x));
                StringAssert.EndsWith("_back",skin.sharedMaterial.name);
            }
        }

        [UnityTest] public IEnumerator ReleasingBetweenTicksDoesNotTurnThePlayerAround()
        {
            game.enabled = false;
            var body = GameObject.Find("Blue Hero").transform.Find("Body");
            var move = Touch("Move",31);
            game.Stick.OnPointerDown(move);
            move.position += Vector2.up*70*game.Hud.Scale;
            game.Stick.OnDrag(move);
            game.Advance(1f/60);
            var skin = body.GetComponent<Renderer>();
            StringAssert.IsMatch("^hero_starbud_back(_run_[0-5])?$",skin.sharedMaterial.mainTexture.name);
            game.Stick.OnPointerUp(move);
            game.Advance(1f/60);
            StringAssert.IsMatch("^hero_starbud_back(_run_[0-5])?$",skin.sharedMaterial.mainTexture.name);
            game.Advance(.2f);
            Assert.AreEqual("hero_starbud_back",skin.sharedMaterial.mainTexture.name);
            yield return null;
        }

        [UnityTest] public IEnumerator DirectionBandsRetainSharedCardsAndRespectActionPriority()
        {
            using var art = new ArenaArt(game.Garden,game.UnitSprites);
            var stage = new GameObject("Turn samples").transform;
            try
            {
                var match = game.Simulation;
                var hero = art.CreateHero(Team.Red,stage);
                var other = art.CreateHero(Team.Red,stage);
                var body = hero.Root.Find("Body");
                var skin = body.GetComponent<Renderer>();
                var filter = body.GetComponent<MeshFilter>();
                var copy = other.Root.Find("Body");
                // Turn the stationary hero by aiming. Running swaps materials on each stride.
                void Turn(Vector3 dir) => hero.Animate(match.Bot,Vector3.zero,dir,1f/60,match.Effects);
                Vector3 Heading(float z) => new Vector3(Mathf.Sqrt(1-z*z),0,z);
                foreach (float sign in new[] { 1f,-1f })
                {
                    Turn(Vector3.right);
                    var side = skin.sharedMaterial;
                    var card = filter.sharedMesh;
                    Assert.AreEqual("hero_flamehorn_side",side.name);
                    for (int i=0;i<20;i++)
                    {
                        Turn(Heading(sign*(i%2==0 ? .39f : .46f)));
                        Assert.AreSame(side,skin.sharedMaterial);
                        Assert.AreSame(card,filter.sharedMesh);
                    }
                    var diagonal = Heading(sign*.51f);
                    Turn(diagonal);
                    other.Animate(match.Bot,Vector3.zero,diagonal,1f/60,match.Effects);
                    Assert.AreSame(copy.GetComponent<Renderer>().sharedMaterial,skin.sharedMaterial);
                    Assert.AreSame(copy.GetComponent<MeshFilter>().sharedMesh,filter.sharedMesh);
                    Assert.AreEqual(sign>0 ? "hero_flamehorn_back" : "hero_flamehorn",skin.sharedMaterial.name);
                    Assert.AreEqual(sign,Mathf.Sign(body.localScale.x),"Only the original front faces left");
                    var angled = skin.sharedMaterial;
                    for (int i=0;i<20;i++)
                    {
                        Turn(Heading(sign*(i%2==0 ? .36f : .48f)));
                        Assert.AreSame(angled,skin.sharedMaterial);
                    }
                    Turn(Heading(sign*.33f));
                    Assert.AreSame(side,skin.sharedMaterial);
                    Assert.AreSame(card,filter.sharedMesh);
                }
                long before = System.GC.GetAllocatedBytesForCurrentThread();
                for (int i=0;i<100;i++)
                {
                    Turn(Vector3.forward);
                    Turn(Vector3.left);
                    Turn(Vector3.back);
                }
                long allocated = System.GC.GetAllocatedBytesForCurrentThread()-before;
                Assert.AreEqual(0,allocated,"Switching between warmed cards must not allocate");
                hero.Attack(Vector3.forward);
                hero.Animate(match.Bot,Vector3.left,Vector3.zero,1f/60,match.Effects);
                Assert.AreEqual("hero_flamehorn_back",skin.sharedMaterial.name);
                hero.Cast(Ability.Q,Vector3.back);
                hero.Animate(match.Bot,Vector3.right,Vector3.zero,1f/60,match.Effects);
                StringAssert.StartsWith("hero_flamehorn_run_",skin.sharedMaterial.name);
                hero.Animate(match.Bot,Vector3.right,Vector3.left,1f/60,match.Effects);
                StringAssert.StartsWith("hero_flamehorn_side_run_",skin.sharedMaterial.name);
                Assert.Less(body.localScale.x,0);
            }
            finally { Object.Destroy(stage.gameObject); }
            yield return null;
        }

        [UnityTest] public IEnumerator LaneWavesReuseSideCardsAndKeepRedTint()
        {
            game.enabled = false;
            game.Simulation.Start();
            game.Advance(.1f);
            var world = GameObject.Find("Battle World").transform;
            foreach (var team in new[] { Team.Blue,Team.Red })
            {
                var bodies = world.Cast<Transform>().Where(t=>t.name==team+" Minion")
                    .Select(t=>t.Find("Body")).ToArray();
                Assert.AreEqual(9,bodies.Length);
                bool red = team==Team.Red;
                string prefix = red ? "minion_red" : "minion_blue";
                foreach (bool ranged in new[] {false,true})
                {
                    string file = prefix+(ranged ? "_ranged" : "")+"_side";
                    var members = bodies.Where(b=>b.GetComponent<Renderer>().sharedMaterial.mainTexture.name==file).ToArray();
                    Assert.AreEqual(ranged ? 3 : 6,members.Length,file);
                    var surface = members[0].GetComponent<Renderer>().sharedMaterial;
                    if (!ranged) Assert.AreEqual(red ? new Color(1.12f,1,.96f) : Color.white,surface.GetColor("_Tint"));
                    foreach (var body in members)
                    {
                        Assert.AreSame(surface,body.GetComponent<Renderer>().sharedMaterial);
                        Assert.AreEqual(red ? -1 : 1,Mathf.Sign(body.localScale.x));
                    }
                }
            }
            yield return null;
        }

        [UnityTest] public IEnumerator MushroomTurnsUphillToChaseAndKeepsItsAttackFacing()
        {
            game.enabled = false;
            var match = game.Simulation;
            var camp = match.Units.First(u=>u.Kind==UnitKind.Monster && u.Position.X<0 && u.Position.Y<0);
            var home = new Vector3(camp.Position.X,0,camp.Position.Y);
            var root = GameObject.Find("Battle World").transform.Cast<Transform>()
                .Single(t=>t.name=="Neutral Monster" && t.position==home);
            var body = root.Find("Body");
            var skin = body.GetComponent<Renderer>();
            var player = match.Player;
            match.Start();
            player.Move(camp.Position-player.Position,1.55f);
            game.Advance(.1f);
            Assert.Greater(root.position.z,home.z);
            Assert.AreEqual("creep_mushroom_back",skin.sharedMaterial.name);
            Assert.Greater(body.localScale.x,0);
            float hp = player.Hp;
            for (int i=0;i<20 && player.Hp>=hp;i++) game.Advance(1f/30);
            Assert.Less(player.Hp,hp);
            Assert.AreEqual("creep_mushroom_back",skin.sharedMaterial.name);
            yield return null;
        }
    }
}
