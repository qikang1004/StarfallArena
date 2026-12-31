using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Starfall.Mobile.Core;
using Starfall.Mobile.Input;
using Starfall.Mobile.View;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Starfall.Mobile.Tests
{
    public partial class TouchMatch
    {
        MatchDriver game;
        [UnitySetUp] public IEnumerator Setup()
        {
            yield return SceneManager.LoadSceneAsync("Main");
            yield return null;
            game = Object.FindObjectOfType<MatchDriver>();
            Assert.NotNull(game);
            for (int i=0;game.Loading && i<300;i++) yield return null;
            Assert.IsFalse(game.Loading,"Loading cover did not close");
            Assert.NotNull(EventSystem.current.GetComponent<InputSystemUIInputModule>());
            Assert.NotNull(game.Simulation);
            Canvas.ForceUpdateCanvases();
        }
        static PointerEventData Touch(string name,int id)
        {
            var target=GameObject.Find(name);
            Assert.NotNull(target,name);
            var pointer=new PointerEventData(EventSystem.current) {pointerId=id, position=target.transform.position};
            var hits=new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer,hits);
            Assert.IsTrue(hits.Count>0,"No raycast: "+name);
            Assert.AreSame(target,hits[0].gameObject,name);
            return pointer;
        }
        static void Click(string name)
        {
            var e=Touch(name,8);
            ExecuteEvents.Execute(GameObject.Find(name),e,ExecuteEvents.pointerClickHandler);
        }

        [UnityTest] public IEnumerator StickStartsAtFingerAndKeepsItsOwner()
        {
            var move=Touch("Move",31);
            move.position+=new Vector2(70,15)*game.Hud.Scale;
            game.Stick.OnPointerDown(move);
            Assert.AreEqual(Vector2.zero,game.Stick.Value,"Touch down must not jump toward the old center");
            move.position+=Vector2.right*8*game.Hud.Scale;
            game.Stick.OnDrag(move);
            Assert.Greater(game.Stick.Value.x,.04f,"Small thumb movement must leave the dead zone");
            Assert.Less(game.Stick.Value.x,.4f,"Small movement retains analog control");
            var other=new PointerEventData(EventSystem.current){pointerId=32,position=move.position+Vector2.left*200};
            game.Stick.OnPointerDown(other);
            game.Stick.OnDrag(other);
            game.Stick.OnPointerUp(other);
            Assert.Greater(game.Stick.Value.x,0,"Another finger cannot steal or release movement");
            game.Stick.OnPointerUp(move);
            Assert.AreEqual(Vector2.zero,game.Stick.Value);
            yield return null;
        }

        [UnityTest] public IEnumerator MovementCanStartOutsideTheVisibleStick()
        {
            var move=Touch("Move",33);
            move.position+=Vector2.right*165*game.Hud.Scale;
            var hits=new List<RaycastResult>();
            EventSystem.current.RaycastAll(move,hits);
            Assert.IsTrue(hits.Count>0);
            Assert.AreEqual("Move",hits[0].gameObject.name,"Left thumb catchment extends beyond the visible disk");
            game.Stick.OnPointerDown(move);
            move.position+=Vector2.up*60*game.Hud.Scale;
            game.Stick.OnDrag(move);
            Assert.Greater(game.Stick.Value.y,.9f);
            game.Stick.Clear();
            yield return null;
        }

        [UnityTest] public IEnumerator OnlyExplicitCancelZoneDiscardsTheCast()
        {
            var q=Touch("Ability Q",34);
            var player=game.Simulation.Player;
            game.Router.Begin(Ability.Q,34,q.position);
            Assert.NotNull(GameObject.Find("Aim stick"),"Aim feedback is visible on touch down");
            game.Router.Aim(34,q.position+Vector2.left*185*game.Hud.Scale);
            Assert.IsFalse(game.Router.Cancelling,"Overshooting the ring must keep the aim");
            game.Router.Release(35,q.position);
            Assert.AreEqual(Ability.Q,game.Router.Pending);
            var cancel=(Vector2)GameObject.Find("Cancel aim").transform.position;
            game.Router.Aim(34,cancel);
            Assert.IsTrue(game.Router.Cancelling);
            game.Router.Aim(34,q.position+Vector2.left*65*game.Hud.Scale);
            Assert.IsFalse(game.Router.Cancelling,"Dragging back restores aiming");
            game.Router.Release(34,cancel);
            Assert.IsNull(game.Router.Pending);
            Assert.AreEqual(0,player.Cooldowns[Ability.Q]);
            Assert.AreEqual(player.MaxMp,player.Mp);
            Assert.IsFalse(game.Simulation.Started);
            yield return null;
            Assert.IsFalse(GameObject.Find("Combat effects").GetComponent<MeshRenderer>().enabled);
        }

        [UnityTest] public IEnumerator DashSurvivesLongFlickWithOtherThumbMoving()
        {
            using(var screen=new TestScreen())
            {
                yield return null;
                var move=Touch("Move",1).position;
                var e=Touch("Ability E",2).position;
                var end=e+Vector2.left*245*game.Hud.Scale;
                screen.Send(1,move,UnityEngine.InputSystem.TouchPhase.Began);
                yield return null;
                screen.Send(1,move+Vector2.right*65*game.Hud.Scale,UnityEngine.InputSystem.TouchPhase.Moved);
                screen.Send(2,e,UnityEngine.InputSystem.TouchPhase.Began);
                yield return null;
                screen.Send(2,GameObject.Find("Cancel aim").transform.position,UnityEngine.InputSystem.TouchPhase.Moved);
                yield return null;
                Assert.IsTrue(game.Router.Cancelling);
                screen.Send(2,end,UnityEngine.InputSystem.TouchPhase.Moved);
                yield return null;
                Assert.IsFalse(game.Router.Cancelling);
                var p=game.Simulation.Player;
                float x=p.Position.X;
                screen.Send(2,end,UnityEngine.InputSystem.TouchPhase.Ended);
                yield return null;
                Assert.Less(p.Position.X,x-4.8f);
                Assert.Greater(p.Cooldowns[Ability.E],0);
                Assert.Greater(game.Stick.Value.x,.9f);
                Assert.IsNull(game.Router.Pending);
                screen.Send(1,move,UnityEngine.InputSystem.TouchPhase.Ended);
                yield return null;
            }
        }

        [UnityTest] public IEnumerator DashUsesOriginalTouchWhenFlickArrivesInOneFrame()
        {
            using(var screen=new TestScreen())
            {
                yield return null;
                var p=game.Simulation.Player;
                var e=Touch("Ability E",2).position;
                float x=p.Position.X;
                screen.Send(2,e,UnityEngine.InputSystem.TouchPhase.Began);
                screen.Send(2,e+Vector2.left*100*game.Hud.Scale,UnityEngine.InputSystem.TouchPhase.Moved);
                screen.Send(2,e+Vector2.left*294*game.Hud.Scale,UnityEngine.InputSystem.TouchPhase.Ended);
                yield return null;
                Assert.Less(p.Position.X,x-5);
                Assert.Greater(p.Cooldowns[Ability.E],0);
                Assert.IsNull(game.Router.Pending);
            }
        }

        [UnityTest] public IEnumerator CancelledTouchAndSingleFrameFlickAcrossButtons()
        {
            using(var screen=new TestScreen())
            {
                yield return null;
                var p=game.Simulation.Player;
                var e=Touch("Ability E",2).position;
                var w=Touch("Ability W",3).position;
                screen.Send(2,e,UnityEngine.InputSystem.TouchPhase.Began);
                yield return null;
                screen.Send(2,w,UnityEngine.InputSystem.TouchPhase.Canceled);
                yield return null;
                Assert.IsNull(game.Router.Pending);
                Assert.AreEqual(p.MaxMp,p.Mp);
                Assert.IsFalse(game.Simulation.Started);
                screen.Send(3,e,UnityEngine.InputSystem.TouchPhase.Began);
                screen.Send(3,w,UnityEngine.InputSystem.TouchPhase.Ended);
                yield return null;
                Assert.Greater(p.Cooldowns[Ability.E],0);
                Assert.AreEqual(0,p.Cooldowns[Ability.W]);
                Assert.IsNull(game.Router.Pending);
            }
        }

        [UnityTest] public IEnumerator FlickStartingOutsideSkillsCannotCastOnRelease()
        {
            using(var screen=new TestScreen())
            {
                yield return null;
                var start=Touch("Attack",1).position;
                var end=Touch("Ability E",2).position;
                var p=game.Simulation.Player;
                var origin=p.Position;
                screen.Send(1,start,UnityEngine.InputSystem.TouchPhase.Began);
                screen.Send(1,end,UnityEngine.InputSystem.TouchPhase.Moved);
                screen.Send(1,end,UnityEngine.InputSystem.TouchPhase.Ended);
                yield return null;
                Assert.AreEqual(0,p.Cooldowns[Ability.E],"Release must not steal an attack gesture");
                Assert.AreEqual(p.MaxMp,p.Mp);
                Assert.Less(Vec2.Distance(origin,p.Position),1);
                Assert.IsNull(game.Router.Pending);
            }
        }

        [UnityTest] public IEnumerator SmallThumbDriftKeepsSmartAim()
        {
            var q=Touch("Ability Q",71);
            var p=game.Simulation.Player;
            var bot=game.Simulation.Bot;
            game.Router.Begin(Ability.Q,71,q.position);
            game.Router.Aim(71,q.position+Vector2.up*14*game.Hud.Scale);
            Assert.Less(Vec2.Distance(bot.Position,game.Router.Destination()),.01f);
            game.Router.Release(71,q.position+Vector2.up*14*game.Hud.Scale);
            Assert.Less(bot.Hp,bot.MaxHp);
            var e=Touch("Ability E",72);
            float x=p.Position.X;
            game.Router.Begin(Ability.E,72,e.position);
            game.Router.Release(72,e.position+Vector2.left*17*game.Hud.Scale);
            Assert.Greater(p.Position.X,x+5,"A tiny drift should not reverse a dash");
            yield return null;
        }

        [UnityTest] public IEnumerator SmartAimHonorsManualTargetAndFallsBackToFacing()
        {
            var p=game.Simulation.Player;
            Assert.AreSame(game.Simulation.Bot,game.AbilityTarget(Ability.R));
            var camp=System.Linq.Enumerable.First(game.Simulation.Units,u=>u.Kind==UnitKind.Monster && u.Position.Y>0 && u.Position.X<0);
            game.SelectAt(game.FollowCamera.WorldToScreenPoint(new Vector3(camp.Position.X,1,camp.Position.Y)));
            Assert.AreSame(camp,game.AbilityTarget(Ability.Q));
            Assert.AreSame(camp,game.AbilityTarget(Ability.R));
            p.Move(new Vec2(-1,1),100);
            Assert.IsNull(game.AbilityTarget(Ability.Q));
            var q=Touch("Ability Q",46);
            game.Router.Begin(Ability.Q,46,q.position);
            Assert.AreEqual(p.Position.X+p.SkillRange(Ability.Q),game.Router.Destination().X,.001f);
            game.Router.Cancel();
            yield return null;
        }

        [UnityTest] public IEnumerator QuickDashKeepsLastMovementDirection()
        {
            var move=Touch("Move",36);
            game.Stick.OnPointerDown(move);
            move.position+=Vector2.left*85*game.Hud.Scale;
            game.Stick.OnDrag(move);
            yield return null;
            yield return null;
            game.Stick.OnPointerUp(move);
            var e=Touch("Ability E",37);
            var player=game.Simulation.Player;
            game.Router.Begin(Ability.E,37,e.position);
            Assert.Less(game.Router.Destination().X,player.Position.X-5,"Quick dash follows the direction just steered");
            Assert.AreEqual(player.Position.Y,game.Router.Destination().Y,.01f);
            float x=player.Position.X;
            game.Router.Release(37,e.position);
            Assert.Less(player.Position.X,x-5);
            Assert.Greater(player.Cooldowns[Ability.E],0);
        }

        [UnityTest] public IEnumerator FocusLossAndPauseDiscardAllPendingTouches()
        {
            var move=Touch("Move",38);
            game.Stick.OnPointerDown(move);
            move.position+=Vector2.right*70*game.Hud.Scale;
            game.Stick.OnDrag(move);
            var q=Touch("Ability Q",39);
            game.Router.Begin(Ability.Q,39,q.position);
            game.SendMessage("OnApplicationFocus",false);
            Assert.AreEqual(Vector2.zero,game.Stick.Value);
            Assert.IsNull(game.Router.Pending);
            game.Router.Release(39,q.position);
            Assert.AreEqual(0,game.Simulation.Player.Cooldowns[Ability.Q]);
            game.Pause();
            game.Stick.OnPointerDown(move);
            game.Stick.OnDrag(move);
            game.Router.Begin(Ability.E,40,q.position);
            Assert.AreEqual(Vector2.zero,game.Stick.Value,"A paused driver rejects stale pointer callbacks");
            Assert.IsNull(game.Router.Pending);
            game.Resume();
            yield return null;
        }

        [UnityTest] public IEnumerator SimultaneousMovementAndCast()
        {
            var m=game.Simulation;
            var move=Touch("Move",1);
            var q=Touch("Ability Q",2);
            var cast=GameObject.Find("Ability Q").GetComponent<AbilityButton>();
            game.Stick.OnPointerDown(move);
            move.position+=Vector2.right*100;
            game.Stick.OnDrag(move);
            cast.OnPointerDown(q);
            game.Router.Begin(Ability.E,3,q.position);
            game.Router.Release(3,q.position);
            Assert.AreEqual(Ability.Q,game.Router.Pending);
            Assert.Greater(game.Stick.Value.x,.5f);
            q.position+=Vector2.left*90*game.Hud.Scale;
            cast.OnDrag(q);
            Assert.Less(game.Router.Destination().X,m.Player.Position.X);
            yield return null;
            cast.OnPointerUp(q);
            Assert.Greater(m.Player.Cooldowns[Ability.Q],0);
            Assert.IsNull(game.Router.Pending);
            Assert.Greater(game.Stick.Value.x,.5f);
            game.Stick.OnPointerUp(move);
            Assert.AreEqual(Vector2.zero,game.Stick.Value);
            var cancel=Touch("Ability R",5);
            game.Router.Begin(Ability.R,5,cancel.position);
            game.Router.Release(5,GameObject.Find("Cancel aim").transform.position);
            Assert.AreEqual(0,m.Player.Cooldowns[Ability.R]);
            var anchor=Touch("Ability W",6);
            var w=GameObject.Find("Ability W").GetComponent<AbilityButton>();
            w.OnPointerDown(anchor);
            Assert.AreEqual(Ability.W,game.Router.Pending);
            anchor.position+=Vector2.right*50*game.Hud.Scale;
            w.OnDrag(anchor);
            var point=game.Router.Destination();
            w.OnPointerUp(anchor);
            var mark=m.Units.Single(u=>u.Team==Team.Blue && u.Kind==UnitKind.Anchor);
            Assert.Less(Vec2.Distance(point,mark.Position),.001f);
            Assert.Greater(mark.Position.X,m.Player.Position.X);
            yield return null;
        }
        // Batch-mode editors have no focused Game View. Only change a temporary settings
        // copy while feeding events through the scene's real UI actions and raycaster.
        sealed class TestScreen : System.IDisposable
        {
            readonly InputSettings previous = InputSystem.settings;
            readonly Touchscreen device;
            public TestScreen()
            {
                InputSystem.settings=Object.Instantiate(previous);
                InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                device=InputSystem.AddDevice<Touchscreen>();
            }
            public void Dispose()
            {
                var module=EventSystem.current ? EventSystem.current.GetComponent<InputSystemUIInputModule>() : null;
                if (module) module.enabled=false;
                InputSystem.RemoveDevice(device);
                var temporary=InputSystem.settings;
                InputSystem.settings=previous;
                Object.Destroy(temporary);
                if (module) module.enabled=true;
            }
            public void Send(int id, Vector2 position, UnityEngine.InputSystem.TouchPhase phase)
            {
                Assert.IsTrue(device.enabled,"Virtual touchscreen disabled");
                InputSystem.QueueStateEvent(device,new TouchState {touchId=id,position=position,phase=phase});
            }
            public IEnumerator Tap(string name)
            {
                var center=Touch(name,1).position;
                Send(1,center,UnityEngine.InputSystem.TouchPhase.Began);
                yield return null;
                Send(1,center,UnityEngine.InputSystem.TouchPhase.Ended);
                yield return null;
            }
        }

        [UnityTest] public IEnumerator InputSystemRoutesTwoFingers()
        {
            using(var screen=new TestScreen())
            {
                yield return null;
                var left = Touch("Move",1).position;
                var skill = Touch("Ability E",2).position;
                screen.Send(1,left,UnityEngine.InputSystem.TouchPhase.Began);
                yield return null;
                screen.Send(1,left+Vector2.right*game.Hud.Scale*50,UnityEngine.InputSystem.TouchPhase.Moved);
                screen.Send(2,skill,UnityEngine.InputSystem.TouchPhase.Began);
                yield return null;
                screen.Send(2,skill+Vector2.up*game.Hud.Scale*85,UnityEngine.InputSystem.TouchPhase.Moved);
                yield return null;
                Assert.Greater(game.Stick.Value.x,.3f);
                Assert.AreEqual(Ability.E,game.Router.Pending);
                Assert.Less(Vector2.Distance(skill,GameObject.Find("Aim stick").transform.position),1);
                var p = game.Simulation.Player;
                float y=p.Position.Y;
                screen.Send(2,skill+Vector2.up*game.Hud.Scale*85,UnityEngine.InputSystem.TouchPhase.Ended);
                yield return null;
                Assert.Greater(p.Position.Y,y+5);
                Assert.Greater(game.Stick.Value.x,.3f);
                screen.Send(1,left,UnityEngine.InputSystem.TouchPhase.Ended);
                yield return null;
                Assert.AreEqual(Vector2.zero,game.Stick.Value);
            }
        }

        [UnityTest] public IEnumerator TouchShoppingAndUpgrades()
        {
            using(var screen=new TestScreen())
            {
                yield return null;
                yield return screen.Tap("Shop");
                yield return null;
                Assert.IsTrue(game.Simulation.Paused);
                Vector2 stick=game.Stick.transform.position;
                screen.Send(3,stick,UnityEngine.InputSystem.TouchPhase.Began);
                yield return null;
                screen.Send(3,stick+Vector2.right*55*game.Hud.Scale,UnityEngine.InputSystem.TouchPhase.Moved);
                yield return null;
                Assert.AreEqual(Vector2.zero,game.Stick.Value);
                screen.Send(3,stick,UnityEngine.InputSystem.TouchPhase.Ended);
                yield return null;
                yield return screen.Tap("法术之书");
                var player=game.Simulation.Player;
                Assert.AreEqual(110,player.Power);
                Assert.AreEqual(80,player.Gold);
                yield return screen.Tap("返回战场");
                yield return screen.Tap("Ability W");
                Assert.IsTrue(game.Simulation.Units.Any(u=>u.Team==Team.Blue && u.Kind==UnitKind.Anchor));
                player.Reward(0,1080);
                game.Hud.Refresh(0);
                yield return null;
                foreach (Ability slot in System.Enum.GetValues(typeof(Ability)))
                {
                    Touch("Ability "+slot,1);
                    yield return screen.Tap("Upgrade "+slot);
                    Assert.AreEqual(2,player.Rank(slot));
                    Assert.IsNull(game.Router.Pending);
                }
                Assert.AreEqual(0,player.Cooldowns[Ability.R]);
                Assert.AreEqual(0,player.Cooldowns[Ability.E]);
                Assert.AreEqual(0,player.Cooldowns[Ability.Q]);
            }
        }

        [UnityTest] public IEnumerator UltimateReachesRightEdgeAndCancelsWithoutCost()
        {
            using(var screen=new TestScreen())
            {
                yield return null;
                Vector2 r=Touch("Ability R",4).position;
                var player=game.Simulation.Player;
                screen.Send(4,r,UnityEngine.InputSystem.TouchPhase.Began);
                yield return null;
                Vector2 cancel=GameObject.Find("Cancel aim").transform.position;
                screen.Send(4,cancel,UnityEngine.InputSystem.TouchPhase.Moved);
                yield return null;
                Assert.IsTrue(game.Router.Cancelling);
                screen.Send(4,cancel,UnityEngine.InputSystem.TouchPhase.Ended);
                yield return null;
                Assert.IsNull(game.Router.Pending);
                Assert.AreEqual(0,player.Cooldowns[Ability.R]);
                Assert.AreEqual(player.MaxMp,player.Mp);
                Assert.IsFalse(game.Simulation.Started);

                Vector2 edge=r+Vector2.right*80*game.Hud.Scale;
                Assert.IsTrue(Screen.safeArea.Contains(edge),"A full-range right cast must fit the safe area");
                screen.Send(5,r,UnityEngine.InputSystem.TouchPhase.Began);
                yield return null;
                screen.Send(5,edge,UnityEngine.InputSystem.TouchPhase.Moved);
                yield return null;
                Assert.AreEqual(player.Position.X+player.SkillRange(Ability.R),game.Router.Destination().X,.01f);
                screen.Send(5,edge,UnityEngine.InputSystem.TouchPhase.Ended);
                yield return null;
                Assert.Greater(player.Cooldowns[Ability.R],0);
                Assert.IsTrue(game.Simulation.Started);
            }
        }

        [UnityTest] public IEnumerator ControlsSurviveSceneSerialization()
        {
            Assert.IsFalse(game.Simulation.Started);
            Click("Shop");
            Assert.IsTrue(game.Simulation.Paused);
            yield return null;
            Click("法术之书");
            Assert.AreEqual(80,game.Simulation.Player.Gold);
            Click("返回战场");
            Assert.IsFalse(game.Simulation.Paused);
            var e=Touch("Attack",4);
            game.Hud.Attack.OnPointerDown(e);
            Assert.IsTrue(game.Simulation.Started);
            yield return null;
            Click("Pause");
            Assert.IsTrue(game.Simulation.Paused);
            Assert.IsFalse(game.Hud.Attack.Held);
            float t=game.Simulation.Time;
            yield return null;
            Assert.AreEqual(t,game.Simulation.Time);
            Click("继续战斗");
            Assert.IsFalse(game.Simulation.Paused);
            game.Simulation.Step(600,default);
            yield return null;
            Assert.IsNotNull(game.Simulation.Winner);
            // Result() runs in Update; its Graphics have no hit-test depth until that frame renders.
            yield return null;
            var bars=GameObject.Find("Scoreboard").GetComponentsInChildren<Text>();
            Assert.IsTrue(System.Array.Exists(bars,t=>t.text=="0%"),"Crystal health must settle before the result panel freezes the HUD");
            Click("再来一局");
            yield return null;
            yield return null;
            Assert.IsFalse(Object.FindObjectOfType<MatchDriver>().Simulation.Started);
        }

        [UnityTest] public IEnumerator HeroRunsCastsAndRespawnsWithoutLosingMovement()
        {
            game.enabled=false;
            var hero=GameObject.Find("Blue Hero");
            var body=hero.transform.Find("Body");
            var skin=body.GetComponent<MeshRenderer>();
            var plane=game.FollowCamera.transform.rotation;
            var target=game.Simulation.Bot;
            var move=Touch("Move",47);
            game.Stick.OnPointerDown(move);
            move.position+=Vector2.right*90*game.Hud.Scale;
            game.Stick.OnDrag(move);
            for(int tick=0;tick<6;tick++) game.Advance(1f/60);
            StringAssert.StartsWith("hero_starbud_side_run_",skin.sharedMaterial.mainTexture.name);
            Assert.Less(Quaternion.Angle(plane,body.rotation),2f);
            Assert.AreEqual(0,body.localPosition.y,.01f,"The run painting already contains the stride");
            Assert.Greater(body.localScale.x,0);
            Assert.Less(Vector3.Angle(body.forward,game.FollowCamera.transform.forward),.1f);
            float origin=hero.transform.position.x;
            game.Cast(Ability.Q,target.Position);
            game.Advance(.05f);
            Assert.Greater(hero.transform.position.x,origin);
            Assert.Greater(body.localPosition.x,.05f,"Cast leans into the shot while running");
            Assert.Greater(body.localScale.y,1.03f);
            var cast=body.localRotation;
            var position=body.localPosition;
            game.Pause();
            game.Advance(.13f);
            Assert.Less(Quaternion.Angle(cast,body.localRotation),.1f);
            Assert.AreEqual(position,body.localPosition);
            game.Resume();
            game.Simulation.Player.TakeDamage(9999);
            game.Advance(.12f);
            Assert.IsTrue(hero.activeSelf);
            Assert.That(Mathf.Abs(body.localScale.x),Is.InRange(.1f,.98f));
            var state=new MaterialPropertyBlock();
            skin.GetPropertyBlock(state);
            Assert.That(state.GetColor("_Tint").a,Is.InRange(.1f,.98f));
            for(int tick=0;tick<6;tick++) game.Advance(.1f);
            Assert.IsFalse(hero.activeSelf);
            for(int tick=0;tick<70;tick++) game.Advance(.1f);
            Assert.IsTrue(hero.activeSelf);
            Assert.AreEqual(-25,hero.transform.position.x,.01f);
            Assert.That(body.localScale.y,Is.InRange(.95f,1.05f));
            Assert.IsFalse(skin.HasPropertyBlock());
            yield return null;
        }

        [UnityTest] public IEnumerator AnchorAndConstellationFollowSimulation()
        {
            game.enabled=false;
            var mesh=GameObject.Find("Combat effects").GetComponent<MeshFilter>();
            var match=game.Simulation;
            var p=match.Player;
            game.Cast(Ability.W,p.Position+new Vec2(-3,0));
            game.Advance(.05f);
            var mark=match.Units.Single(u=>u.Team==Team.Blue && u.Kind==UnitKind.Anchor);
            Assert.Greater(mark.Hp,0);
            game.Cast(Ability.Q,mark.Position);
            game.Advance(.05f);
            Assert.IsFalse(mark.IsAlive);
            Assert.IsFalse(match.Units.Contains(mark));
            int pulses=0;
            match.Cue+=cue=>{if(cue.Owner==p && cue.Kind==EffectKind.Detonate) pulses++;};
            game.Cast(Ability.R,match.Bot.Position);
            for(int tick=0;tick<19;tick++)
            {
                game.Advance(.1f);
                Assert.Greater(mesh.sharedMesh.vertexCount,0);
            }
            Assert.AreEqual(4,pulses);
            Assert.IsFalse(match.Effects.Any(e=>e.Owner==p && e.Kind==EffectKind.Starfall));
            Assert.AreEqual(1,GameObject.Find("Combat effects").GetComponents<MeshRenderer>().Length);
            yield return null;
        }

        [UnityTest] public IEnumerator OutwardFlickAtWallDoesNotSpendManaOrStartMatch()
        {
            var p=game.Simulation.Player;
            p.Move(new Vec2(-1,0),100);
            foreach(var slot in new[]{Ability.E,Ability.Q})
            {
                var origin=Touch("Ability "+slot,19).position;
                game.Router.Begin(slot,19,origin);
                game.Router.Release(19,origin+Vector2.left*210*game.Hud.Scale);
                Assert.AreEqual(p.MaxMp,p.Mp,slot.ToString());
                Assert.AreEqual(0,p.Cooldowns[slot]);
                Assert.IsFalse(game.Simulation.Started);
            }
            yield return null;
        }

        [UnityTest] public IEnumerator VerticalFlickAvoidsCancelAndDeathResetsDirection()
        {
            var p=game.Simulation.Player;
            var origin=Touch("Ability E",19).position;
            game.Router.Begin(Ability.E,19,origin);
            var cancel=GameObject.Find("Cancel aim").transform.position;
            game.Router.Aim(19,new Vector2(origin.x,cancel.y));
            Assert.IsFalse(game.Router.Cancelling);
            game.Router.Release(19,cancel);
            Assert.AreEqual(p.MaxMp,p.Mp);
            Assert.IsFalse(game.Simulation.Started);
            var move=Touch("Move",17);
            game.Stick.OnPointerDown(move);
            move.position+=Vector2.left*80*game.Hud.Scale;
            game.Stick.OnDrag(move);
            game.Advance(.04f);
            game.Router.Begin(Ability.E,19,origin);
            Assert.Less(game.Router.Destination().X,p.Position.X);
            p.TakeDamage(9999);
            game.Advance(.05f);
            Assert.IsNull(game.Router.Pending);
            Assert.AreEqual(Vector2.zero,game.Stick.Value);
            game.Advance(7);
            game.Router.Begin(Ability.E,19,origin);
            game.Router.Release(19,origin);
            Assert.Greater(p.Position.X,-20,"Respawn must clear the previous movement");
            yield return null;
        }

        [UnityTest] public IEnumerator HeroMenuReturnsToBattlePauseAndResult()
        {
            Click("Choose hero");
            yield return null;
            Assert.IsFalse(game.Ready);
            Click("Pick Dusk");
            Click("返回");
            Assert.IsTrue(game.Ready);
            Assert.AreEqual(HeroId.Starbud,game.Simulation.Player.Id);
            Assert.IsFalse(game.Simulation.Started);
            game.Attack();
            yield return null;
            Assert.IsNull(GameObject.Find("Choose hero"));
            Click("Pause");
            yield return null;
            Click("换人重开");
            yield return null;
            Click("返回");
            yield return null;
            Assert.IsTrue(game.Simulation.Paused);
            Click("继续战斗");
            game.Simulation.Step(600,default);
            yield return null;
            yield return null;
            Click("更换英雄");
            yield return null;
            Click("返回");
            yield return null;
            Assert.IsNotNull(GameObject.Find("Match result"));
            Click("更换英雄");
            yield return null;
            Click("Pick Tide");
            Click("Confirm hero");
            yield return Reloaded(HeroId.Tide);
            game.Cast(Ability.W,default);
            Click("Pause");
            yield return null;
            Click("重新开始");
            yield return Reloaded(HeroId.Tide);
            Assert.AreEqual(0,game.Simulation.Effects.Count);
            Assert.IsFalse(game.Simulation.Units.Any(u=>u is SummonedUnit));
            Assert.AreEqual(0,game.Simulation.Player.Cooldowns[Ability.W]);
        }

        IEnumerator Reloaded(HeroId expected)
        {
            yield return null;
            yield return null;
            game=Object.FindObjectOfType<MatchDriver>();
            Canvas.ForceUpdateCanvases();
            Assert.AreEqual(expected,game.Simulation.Player.Id);
            Assert.IsFalse(game.Simulation.Started);
            Assert.IsTrue(game.Ready);
            Assert.IsNull(game.Router.Pending);
        }

        IEnumerator PickHero(HeroId id)
        {
            Click("Choose hero");
            yield return null;
            Click("Pick "+id);
            Click("Confirm hero");
            yield return Reloaded(id);
        }

        [UnityTest] public IEnumerator OpponentSelectionSurvivesRestartButNotNewScene()
        {
            Click("Choose hero");
            yield return null;
            Click("Next opponent");
            Click("Pick Moss");
            Click("Confirm hero");
            yield return Reloaded(HeroId.Moss);
            Assert.AreEqual(HeroId.Ember,game.Simulation.Bot.Id);
            Assert.AreEqual("炽尾",game.Hud.BotName);
            game.Cast(Ability.W,game.Simulation.Player.Position+new Vec2(3,0));
            Assert.IsTrue(game.Simulation.Units.Any(u=>u.Kind==UnitKind.Wall));
            game.Restart();
            yield return Reloaded(HeroId.Moss);
            Assert.AreEqual(HeroId.Ember,game.Simulation.Bot.Id);
            Assert.IsFalse(game.Simulation.Units.Any(u=>u is SummonedUnit));
            yield return SceneManager.LoadSceneAsync("Main");
            yield return Reloaded(HeroId.Starbud);
            Assert.AreEqual(HeroId.Starbud,game.Simulation.Bot.Id);
            Assert.AreEqual("焰角",game.Hud.BotName);
        }

        [UnityTest] public IEnumerator StarGateSecondTapReturnsWithoutCost()
        {
            game.enabled=false;
            var p=game.Simulation.Player;
            Vec2 origin=p.Position;
            using(var screen=new TestScreen())
            {
                yield return null;
                yield return screen.Tap("Ability E");
                game.Advance(.04f);
                Assert.IsTrue(p.CanReturn);
                Assert.IsNotNull(GameObject.Find("Recast"));
                Assert.Greater(Vec2.Distance(origin,p.Position),5);
                float mp=p.Mp,cd=p.Cooldowns[Ability.E];
                yield return screen.Tap("Ability E");
                Assert.IsFalse(p.CanReturn);
                Assert.AreEqual(mp,p.Mp);
                Assert.AreEqual(cd,p.Cooldowns[Ability.E]);
                Assert.Less(Vec2.Distance(origin,p.Position),.001f);
                game.Advance(.04f);
                Assert.IsNull(GameObject.Find("Recast"));
            }
        }

        [UnityTest] public IEnumerator ChargeScalesIndicatorAndCancelsCleanly()
        {
            yield return PickHero(HeroId.Gale);
            game.enabled=false;
            var p=game.Simulation.Player;
            using(var screen=new TestScreen())
            {
                yield return null;
                var q=Touch("Ability Q",1).position;
                float baseline=p.SkillRange(Ability.Q);
                screen.Send(1,q,UnityEngine.InputSystem.TouchPhase.Began);
                yield return null;
                game.Advance(.5f);
                Assert.IsTrue(p.Charging);
                Assert.Greater(p.SkillRange(Ability.Q),baseline);
                Assert.IsNotNull(GameObject.Find("Charge"));
                var ring=GameObject.Find("Skill range").GetComponent<LineRenderer>();
                Assert.AreEqual(p.SkillRange(Ability.Q),ring.GetPosition(0).x-p.Position.X,.001f);
                var cancel=GameObject.Find("Cancel aim").transform.position;
                screen.Send(1,cancel,UnityEngine.InputSystem.TouchPhase.Ended);
                yield return null;
                Assert.IsFalse(p.Charging);
                Assert.AreEqual(baseline,p.SkillRange(Ability.Q));
                Assert.AreEqual(p.MaxMp,p.Mp);
                Assert.AreEqual(0,p.Cooldowns[Ability.Q]);
                screen.Send(2,q,UnityEngine.InputSystem.TouchPhase.Began);
                yield return null;
                game.Advance(.15f);
                game.Pause();
                Assert.IsFalse(p.Charging);
                Assert.IsNull(game.Router.Pending);
                screen.Send(2,q,UnityEngine.InputSystem.TouchPhase.Ended);
                yield return null;
                game.Resume();
                Assert.AreEqual(0,p.Cooldowns[Ability.Q]);
                screen.Send(3,q,UnityEngine.InputSystem.TouchPhase.Began);
                yield return null;
                game.Advance(MobileHero.ChargeDuration+.1f);
                Assert.AreEqual(1,p.Charge,.001f);
                float range=p.SkillRange(Ability.Q);
                screen.Send(3,q+Vector2.left*92*game.Hud.Scale,UnityEngine.InputSystem.TouchPhase.Ended);
                yield return null;
                var arrow=game.Simulation.Effects.Single(x=>x.Owner==p && x.Kind==EffectKind.Arrow);
                Assert.AreEqual(range,Vec2.Distance(arrow.Start,arrow.End),.001f);
                Assert.AreEqual(p.SkillCost(Ability.Q),p.MaxMp-p.Mp,.001f);
                Assert.IsFalse(p.Charging);
            }
        }

        [UnityTest] public IEnumerator GroundGesturesMatchAnchorSpringWallAndRoots()
        {
            foreach (var id in new[] { HeroId.Starbud, HeroId.Tide, HeroId.Moss })
            {
                game.RestartWith(id,HeroId.Starbud);
                yield return Reloaded(id);
                game.enabled=false;
                var match=game.Simulation;
                var p=match.Player;
                Vec2 DragLeft(Ability slot)
                {
                    var button=Touch("Ability "+slot,61).position;
                    var drag=button-Vector2.right*45*game.Hud.Scale;
                    game.Router.Begin(slot,61,button);
                    game.Router.Aim(61,drag);
                    var point=game.Router.Destination();
                    Assert.AreEqual(p.Position.X-p.SkillRange(slot)*.5f,point.X,.01f);
                    Assert.AreEqual(p.Position.Y,point.Y,.01f);
                    game.Router.Release(61,drag);
                    return point;
                }
                var target=DragLeft(Ability.W);
                if (id==HeroId.Tide)
                {
                    var spring=match.Effects.Single(e=>e.Kind==EffectKind.Spring);
                    Assert.Less(Vec2.Distance(spring.End,target),.001f);
                    continue;
                }
                var summon=match.Units.OfType<SummonedUnit>().Single();
                Assert.Less(Vec2.Distance(summon.Position,target),.001f);
                if (id==HeroId.Starbud) Assert.AreEqual(UnitKind.Anchor,summon.Kind);
                else
                {
                    Assert.AreEqual(UnitKind.Wall,summon.Kind);
                    Assert.AreEqual(-1,summon.Axis.Y,.001f);
                    var roots=DragLeft(Ability.E);
                    Assert.Less(Vec2.Distance(match.Effects.Single(e=>e.Kind==EffectKind.Root).End,roots),.001f);
                }
            }
        }

        [UnityTest] public IEnumerator ChargedShotReleasesAndRollUsesTheOtherThumb()
        {
            yield return PickHero(HeroId.Gale);
            game.enabled=false;
            var p=game.Simulation.Player;
            using (var screen=new TestScreen())
            {
                yield return null;
                var q=Touch("Ability Q",71).position;
                screen.Send(71,q,UnityEngine.InputSystem.TouchPhase.Began);
                yield return null;
                game.Advance(1.5f);
                Assert.AreEqual(1,p.Charge);
                screen.Send(71,q+Vector2.right*120*game.Hud.Scale,UnityEngine.InputSystem.TouchPhase.Ended);
                yield return null;
                var arrow=game.Simulation.Effects.Single(e=>e.Owner==p && e.Kind==EffectKind.Arrow);
                Assert.AreEqual(14,Vec2.Distance(arrow.Start,arrow.End),.01f);
                Assert.IsFalse(p.Charging);
                var stick=Touch("Move",72).position;
                screen.Send(72,stick,UnityEngine.InputSystem.TouchPhase.Began);
                yield return null;
                var drag=stick+Vector2.up*70*game.Hud.Scale;
                screen.Send(72,drag,UnityEngine.InputSystem.TouchPhase.Moved);
                yield return null;
                var start=p.Position;
                yield return screen.Tap("Ability E");
                screen.Send(72,drag,UnityEngine.InputSystem.TouchPhase.Ended);
                yield return null;
                game.Advance(.34f);
                Assert.AreEqual(start.Y+p.SkillRange(Ability.E),p.Position.Y,.01f);
                Assert.Greater(p.DoubleShotTime,0);
                Assert.IsNotNull(GameObject.Find("Next arrow"));
                game.Advance(4.1f);
                Assert.IsNull(GameObject.Find("Next arrow"));
            }
        }

        [UnityTest] public IEnumerator GaleTapsToPickAMarkAndDragsRainAcrossTheMap()
        {
            yield return PickHero(HeroId.Gale);
            game.enabled=false;
            var match=game.Simulation;
            var p=match.Player;
            var bot=match.Bot;
            var delta=p.Position+new Vec2(3,1)-bot.Position;
            bot.Move(delta.Normalized,delta.Length/bot.Speed);
            game.Advance(.01f);
            Vector2 At(Vec2 point,float y=0) => game.FollowCamera.WorldToScreenPoint(new Vector3(point.X,y,point.Y));
            using (var screen=new TestScreen())
            {
                yield return null;
                yield return screen.Tap("Ability W");
                Assert.IsTrue(game.Router.WaitingForPick);
                Assert.IsFalse(match.Started);
                Assert.IsNull(GameObject.Find("Aim stick"));
                yield return screen.Tap("Cancel aim");
                Assert.IsNull(game.Router.Pending);
                yield return screen.Tap("Ability W");
                var empty=At(p.Position);
                screen.Send(2,empty,UnityEngine.InputSystem.TouchPhase.Began);
                yield return null;
                screen.Send(2,empty,UnityEngine.InputSystem.TouchPhase.Ended);
                yield return null;
                Assert.IsNull(p.Marked);
                Assert.IsFalse(match.Started);
                Assert.AreEqual(p.MaxMp,p.Mp);
                Assert.AreEqual(0,p.Cooldowns[Ability.W]);
                yield return screen.Tap("Ability W");
                var target=At(bot.Position,1);
                screen.Send(3,target,UnityEngine.InputSystem.TouchPhase.Began);
                yield return null;
                Assert.AreSame(bot,game.Router.AimTarget);
                screen.Send(3,target,UnityEngine.InputSystem.TouchPhase.Ended);
                yield return null;
                Assert.AreSame(bot,p.Marked);
                Assert.AreEqual(p.MaxMp-p.SkillCost(Ability.W),p.Mp);
                Assert.IsNull(game.Router.Pending);
                game.Advance(.04f);
                Assert.IsNotNull(GameObject.Find("Wind mark"));
                yield return screen.Tap("Ability R");
                Assert.IsTrue(game.Router.WaitingForPick);
                yield return screen.Tap("Ability R");
                Assert.IsNull(game.Router.Pending);
                yield return screen.Tap("Ability R");
                var start=At(p.Position+new Vec2(2,-1));
                screen.Send(4,start,UnityEngine.InputSystem.TouchPhase.Began);
                yield return null;
                screen.Send(4,start,UnityEngine.InputSystem.TouchPhase.Canceled);
                yield return null;
                Assert.IsNull(game.Router.Pending);
                Assert.AreEqual(0,p.Cooldowns[Ability.R]);
                yield return screen.Tap("Ability R");
                screen.Send(5,start,UnityEngine.InputSystem.TouchPhase.Began);
                yield return null;
                var end=p.Position+new Vec2(4,1);
                var release=At(end);
                screen.Send(5,release,UnityEngine.InputSystem.TouchPhase.Moved);
                yield return null;
                Assert.Less(Vec2.Distance(game.Router.Destination(),end),.01f);
                game.Advance(.04f);
                screen.Send(5,release,UnityEngine.InputSystem.TouchPhase.Ended);
                yield return null;
                var rain=match.Effects.Single(e=>e.Owner==p && e.Kind==EffectKind.Volley);
                Assert.Less(Vec2.Distance(rain.End,end),.01f);
                Assert.Less(Vec2.Distance(rain.Focus,bot.Position),.01f);
                Assert.IsNull(game.Router.Pending);
                bot.TakeDamage(9999);
                game.Advance(.04f);
                Assert.IsNull(GameObject.Find("Wind mark"));
            }
        }

        [UnityTest] public IEnumerator GaleSelectionCannotSurviveFocusLossOrDeath()
        {
            yield return PickHero(HeroId.Gale);
            var p=game.Simulation.Player;
            var w=Touch("Ability W",9).position;
            game.Router.Begin(Ability.W,9,w);
            game.Router.Release(9,w);
            Assert.IsTrue(game.Router.WaitingForPick);
            game.SendMessage("OnApplicationFocus",false);
            Assert.IsNull(game.Router.Pending);
            Assert.IsFalse(game.Simulation.Started);
            var r=Touch("Ability R",10).position;
            game.Router.Begin(Ability.R,10,r);
            game.Router.Release(10,r);
            Assert.IsTrue(game.Router.WaitingForPick);
            p.TakeDamage(9999);
            game.Advance(.05f);
            Assert.IsNull(game.Router.Pending);
            Assert.AreEqual(p.MaxMp,p.Mp);
            Assert.AreEqual(0,p.Cooldowns[Ability.R]);
        }

        [UnityTest] public IEnumerator VolleyDistinguishesMarkTrackingFromDamageRadius()
        {
            yield return PickHero(HeroId.Gale);
            game.enabled=false;
            var p=game.Simulation.Player;
            var bot=game.Simulation.Bot;
            void AtDistance(float distance)
            {
                var delta=p.Position+new Vec2(distance,0)-bot.Position;
                bot.Move(delta.Normalized,delta.Length/bot.Speed);
            }
            AtDistance(14.5f);
            Assert.AreNotSame(bot,game.AbilityTarget(Ability.R),"The outer circle only tracks a wind mark");
            AtDistance(13.8f);
            Assert.AreSame(bot,game.AbilityTarget(Ability.R));
            AtDistance(9);
            game.Cast(Ability.W,bot.Position,bot);
            AtDistance(15.3f);
            Assert.AreNotSame(bot,game.AbilityTarget(Ability.R),"Tracking checks the marked unit's centre");
            AtDistance(14.5f);
            var r=Touch("Ability R",1).position;
            game.Router.Begin(Ability.R,1,r);
            Assert.AreSame(bot,game.Router.AimTarget);
            game.Advance(.001f);
            var impact=GameObject.Find("Skill footprint").GetComponent<LineRenderer>();
            Assert.IsTrue(impact.enabled);
            Assert.AreEqual(bot.Position.X+MobileHero.VolleyRadius,impact.GetPosition(0).x,.01f);
            game.Router.Release(1,r+Vector2.right*MobileInputRouter.AimRadius*game.Hud.Scale);
            var rain=game.Simulation.Effects.Single(e=>e.Kind==EffectKind.Volley);
            Assert.AreEqual(bot.Position.X,rain.Focus.X,.01f);
            Assert.AreEqual(p.Position.X+p.SkillRange(Ability.R),rain.End.X,.01f);
        }

        [UnityTest] public IEnumerator BoltHighlightsFirstHitAndGateShowsOnlyItsReturnPoint()
        {
            game.enabled=false;
            var p=game.Simulation.Player;
            var bot=game.Simulation.Bot;
            var blocker=game.Simulation.Units.First(u=>u.Kind==UnitKind.Minion && u.Team==Team.Red && Mathf.Abs(u.Position.Y)<1);
            var delta=blocker.Position+(blocker.Position-p.Position).Normalized*.5f-bot.Position;
            bot.Move(delta.Normalized,delta.Length/bot.Speed);
            var q=Touch("Ability Q",1).position;
            game.Router.Begin(Ability.Q,1,q);
            game.Advance(.001f);
            var focus=GameObject.Find("Target ring").GetComponent<MeshRenderer>();
            Assert.IsTrue(focus.enabled);
            Assert.AreEqual(blocker.Position.Y,focus.transform.position.z,.01f,"The front minion intercepts the bolt");
            Assert.AreEqual(blocker.Position.X,focus.transform.position.x,.01f);
            Assert.AreEqual(.75f,focus.transform.localScale.x,.001f,"Keep the original minion selection radius");
            Assert.AreSame(Resources.Load<Material>("UnitFootRings"),focus.sharedMaterial);
            game.Router.Cancel();
            var e=Touch("Ability E",2).position;
            game.Router.Begin(Ability.E,2,e);
            game.Router.Release(2,e);
            p.Move(new Vec2(1,0),.3f);
            game.Router.Begin(Ability.E,2,e);
            game.Advance(.001f);
            Assert.IsTrue(GameObject.Find("Target area").GetComponent<LineRenderer>().enabled);
            Assert.IsFalse(GameObject.Find("Skill range").GetComponent<LineRenderer>().enabled);
            Assert.Greater(Vec2.Distance(game.Router.Destination(),p.Position),p.SkillRange(Ability.E));
            game.Router.Cancel();
            yield return null;
        }

        [UnityTest] public IEnumerator InvalidExplicitLockDoesNotSpendOnAnotherEnemy()
        {
            foreach (var id in new[] { HeroId.Dusk, HeroId.Gale })
            {
                game.RestartWith(id,HeroId.Starbud);
                yield return Reloaded(id);
                game.enabled=false;
                var match=game.Simulation;
                var p=match.Player;
                var slot=id==HeroId.Dusk ? Ability.R : Ability.W;
                Unit invalid=match.Units.First(u=>u.Kind==UnitKind.Monster && u.Position.X<0 && u.Position.Y>0);
                if (id==HeroId.Gale)
                {
                    var delta=p.Position+new Vec2(p.SkillRange(slot)+.5f,0)-match.Bot.Position;
                    match.Bot.Move(delta.Normalized,delta.Length/match.Bot.Speed);
                    invalid=match.Bot;
                }
                game.Advance(.01f);
                var button=Touch("Ability "+slot,1).position;
                game.Router.Begin(slot,1,button);
                var automatic=game.Router.AimTarget;
                Assert.IsNotNull(automatic);
                Assert.AreNotSame(invalid,automatic);
                game.SelectAt(game.FollowCamera.WorldToScreenPoint(new Vector3(invalid.Position.X,1,invalid.Position.Y)));
                Assert.IsNull(game.Router.AimTarget,id.ToString());
                game.Router.Release(1,button);
                Assert.AreEqual(p.MaxMp,p.Mp);
                Assert.AreEqual(0,p.Cooldowns[slot]);
                Assert.IsFalse(match.Started);

                // A fresh attempt can still choose the suggested unit. Gale confirms
                // it on the map, while Dusk retains his one-tap execution.
                game.Router.Begin(slot,2,button);
                Assert.AreSame(automatic,game.Router.AimTarget);
                game.Router.Release(2,button);
                if (id == HeroId.Gale)
                {
                    Assert.IsTrue(game.Router.WaitingForPick);
                    game.SelectAt(game.FollowCamera.WorldToScreenPoint(new Vector3(automatic.Position.X,1,automatic.Position.Y)));
                    Assert.AreSame(automatic,p.Marked);
                }
                Assert.AreEqual(p.MaxMp-p.SkillCost(slot),p.Mp);
            }
        }

        [UnityTest] public IEnumerator LostExplicitMarkTargetDoesNotRedirectToANeighbour()
        {
            yield return PickHero(HeroId.Gale);
            game.enabled=false;
            var bot=game.Simulation.Bot;
            var minion=game.Simulation.Units.First(u=>u.Kind==UnitKind.Minion && u.Team==Team.Red && Mathf.Abs(u.Position.Y)<1);
            var delta=minion.Position+new Vec2(-1.5f,0)-bot.Position;
            bot.Move(delta.Normalized,delta.Length/bot.Speed);
            game.Advance(.01f);
            var w=Touch("Ability W",1).position;
            game.Router.Begin(Ability.W,1,w);
            game.SelectAt(game.FollowCamera.WorldToScreenPoint(new Vector3(bot.Position.X,1,bot.Position.Y)));
            Assert.AreSame(bot,game.Router.AimTarget);
            bot.TakeDamage(9999);
            Assert.IsNull(game.Router.AimTarget);
            game.Router.Release(1,w);
            var p=game.Simulation.Player;
            Assert.IsNull(p.Marked);
            Assert.AreEqual(0,p.Cooldowns[Ability.W]);
            Assert.AreEqual(p.MaxMp,p.Mp);
        }

        [UnityTest] public IEnumerator DragMarkAndPointBlankShadowSwap()
        {
            yield return PickHero(HeroId.Gale);
            game.enabled=false;
            var p=game.Simulation.Player;
            var camp=game.Simulation.Units.First(u=>u.Kind==UnitKind.Monster && u.Position.X<0 && u.Position.Y>0);
            var w=Touch("Ability W",1).position;
            game.Router.Begin(Ability.W,1,w);
            Assert.AreSame(game.Simulation.Bot,game.Router.AimTarget);
            var offset=camp.Position-p.Position;
            var screen=new Vector2(offset.X,offset.Y*Mathf.Sin(55*Mathf.Deg2Rad)).normalized;
            var drag=w+screen*(18+(MobileInputRouter.AimRadius-18)*offset.Length/p.SkillRange(Ability.W))*game.Hud.Scale;
            game.Router.Aim(1,drag);
            Assert.AreSame(camp,game.Router.AimTarget);
            game.Router.Release(1,drag);
            Assert.AreSame(camp,p.Marked);
            var move=Touch("Move",2);
            game.Stick.OnPointerDown(move);
            move.position+=Vector2.up*62*game.Hud.Scale;
            game.Stick.OnDrag(move);
            var roll=Touch("Ability E",3).position;
            var start=p.Position;
            game.Router.Begin(Ability.E,3,roll);
            game.Router.Release(3,roll+Vector2.left*72*game.Hud.Scale);
            game.Stick.OnPointerUp(move);
            game.Advance(.34f);
            Assert.AreEqual(start.X,p.Position.X,.001f);
            Assert.AreEqual(start.Y+p.SkillRange(Ability.E),p.Position.Y,.001f);
            Assert.Greater(p.DoubleShotTime,0);
            game.RestartWith(HeroId.Dusk,HeroId.Starbud);
            yield return Reloaded(HeroId.Dusk);
            game.enabled=false;
            p=game.Simulation.Player;
            using(var display=new TestScreen())
            {
                yield return null;
                yield return display.Tap("Ability W");
                game.Advance(.3f);
                Assert.IsNotNull(p.Clone);
                var dest=p.Clone.Position;
                yield return display.Tap("Ability E");
                Assert.IsNull(p.Clone);
                Assert.AreEqual(0,Vec2.Distance(dest,p.Position),.001f);
                var r=Touch("Ability R",3).position;
                game.Router.Begin(Ability.R,3,r);
                Assert.AreSame(game.Simulation.Bot,game.Router.AimTarget);
                game.Router.Release(3,r+Vector2.left*75*game.Hud.Scale);
                Assert.AreEqual(0,p.Cooldowns[Ability.R],"An empty drag cannot lock an unintended hero");
                yield return display.Tap("Ability R");
                Assert.IsTrue(game.Simulation.Effects.Any(x=>x.Kind==EffectKind.Hunt && x.Target==game.Simulation.Bot));
            }
        }

        [UnityTest] public IEnumerator RosterSwitchesModelsAbilitiesAndIndicators()
        {
            var portraits=new HashSet<Sprite>();
            var icons=new HashSet<Sprite>();
            var names=new HashSet<string>();
            var models=new HashSet<Texture>();
            foreach(HeroId id in System.Enum.GetValues(typeof(HeroId)))
            {
                if (!game.Simulation.Started) Click("Choose hero");
                else
                {
                    Click("Pause");
                    yield return null;
                    Click("换人重开");
                }
                yield return null;
                Click("Pick "+id);
                Click("Confirm hero");
                yield return Reloaded(id);
                game.enabled=false;
                var p=game.Simulation.Player;
                Vec2 bolt=default, bounce=default;
                game.Simulation.Cue+=cue=>{if(cue.Owner==p && cue.Kind==EffectKind.Bounce) bounce=cue.End;};
                var eOrigin=Touch("Ability E",41).position;
                game.Router.Begin(Ability.E,41,eOrigin);
                game.Router.Aim(41,eOrigin+Vector2.up*185*game.Hud.Scale);
                game.Advance(.01f);
                if (p.Skill(Ability.E).Mobility)
                {
                    var arrow=GameObject.Find("Dash direction").GetComponent<LineRenderer>();
                    Assert.IsTrue(arrow.enabled);
                    var tip=game.FollowCamera.WorldToScreenPoint(arrow.GetPosition(1));
                    Assert.Less(tip.y,Screen.height-70*game.Hud.Scale,id+" upward arrow must clear the scoreboard");
                }
                game.Router.Cancel();
                game.Simulation.Spell+=(caster,slot,end)=>{ if(caster==p && slot==Ability.Q) bolt=end; };
                Assert.IsTrue(names.Add(game.Hud.HeroName));
                var labels=GameObject.Find("Hero stats").GetComponentsInChildren<Text>();
                Assert.IsTrue(System.Array.Exists(labels,t=>t.text==game.Hud.HeroName));
                Assert.IsTrue(portraits.Add(GameObject.Find("Portrait").transform.Find("Icon").GetComponent<Image>().sprite));
                var portrait = GameObject.Find("Portrait").transform.Find("Icon").GetComponent<Image>().sprite;
                Assert.AreEqual("Portrait_"+id.ToString().ToLowerInvariant(),portrait.texture.name);
                Assert.IsTrue(GameObject.Find("Minimap").GetComponentsInChildren<Image>()
                    .Any(img=>img.sprite==portrait));
                Assert.IsTrue(models.Add(GameObject.Find("Blue Hero").transform.Find("Body").GetComponent<MeshRenderer>().sharedMaterial.mainTexture));
                foreach(Ability a in System.Enum.GetValues(typeof(Ability)))
                {
                    var button=GameObject.Find("Ability "+a);
                    var icon=button.transform.Find("Icon").GetComponent<Image>().sprite;
                    Assert.IsTrue(icon && icons.Add(icon));
                    var e=Touch(button.name,42);
                    var spec=p.Skill(a);
                    float budget=p.Mp;
                    game.Router.Begin(a,42,e.position);
                    Assert.AreEqual(a,game.Router.Pending,id+" cancel "+a);
                    game.Router.Release(42,GameObject.Find("Cancel aim").transform.position);
                    Assert.IsNull(game.Router.Pending);
                    Assert.IsFalse(p.Charging);
                    Assert.AreEqual(budget,p.Mp);
                    Assert.AreEqual(0,p.Cooldowns[a]);
                    game.Router.Begin(a,42,e.position);
                    Assert.AreEqual(a,game.Router.Pending,id+" "+a);
                    if (spec.Aim==AimMode.Wall || id==HeroId.Gale && a==Ability.R)
                    {
                        e.position+=(id==HeroId.Gale ? Vector2.right : Vector2.left)*72*game.Hud.Scale;
                        game.Router.Aim(42,e.position);
                    }
                    game.Advance(.01f);
                    var circle=GameObject.Find("Skill range").GetComponent<LineRenderer>();
                    bool swapping=a==Ability.E && p.Clone?.IsAlive==true;
                    Assert.AreEqual(spec.Range>0 && !swapping,circle.enabled,id+" "+a);
                    if (circle.enabled) Assert.AreEqual(p.SkillRange(a),circle.GetPosition(0).x-p.Position.X,.001f);
                    if (spec.Aim==AimMode.Ground)
                    {
                        var area=GameObject.Find("Target area").GetComponent<LineRenderer>();
                        Assert.AreEqual(spec.Radius,area.GetPosition(0).x-game.Router.Destination().X,.001f);
                    }
                    if (spec.Aim==AimMode.Target || spec.Aim==AimMode.Homing) Assert.IsNotNull(game.Router.AimTarget);
                    var marker=GameObject.Find("Aim path").GetComponent<LineRenderer>().GetPosition(1);
                    float mp=p.Mp;
                    float range=p.SkillRange(a);
                    game.Router.Release(42,e.position);
                    if (id == HeroId.Gale && a == Ability.W)
                    {
                        var bot=game.Simulation.Bot;
                        Assert.IsTrue(game.Router.WaitingForPick);
                        game.SelectAt(game.FollowCamera.WorldToScreenPoint(new Vector3(bot.Position.X,1,bot.Position.Y)));
                        Assert.AreSame(bot,p.Marked);
                    }
                    Assert.AreEqual(spec.Cost,mp-p.Mp,.001f,id+" "+a);
                    if (a==Ability.Q)
                    {
                        var endpoint=id==HeroId.Starbud ? bounce : id==HeroId.Moss ?
                            game.Simulation.Effects.Single(x=>x.Owner==p && x.Kind==EffectKind.Rock).End : bolt;
                        Assert.AreEqual(marker.x,endpoint.X,.001f,id.ToString());
                        Assert.AreEqual(marker.z,endpoint.Y,.001f,id.ToString());
                        if (id==HeroId.Gale) Assert.AreEqual(range,Vec2.Distance(p.Position,bolt),.001f);
                    }
                    game.Advance(id==HeroId.Gale && a==Ability.E ? .34f : .05f);
                    Assert.Greater(p.Cooldowns[a],0);
                    var shade=System.Array.Find(button.GetComponentsInChildren<Image>(),x=>x.type==Image.Type.Filled);
                    Assert.AreEqual(p.IsRecast(a)?0:p.Cooldowns[a]/p.SkillCooldown(a),shade.fillAmount,.001f);
                }
                if (System.Environment.GetEnvironmentVariable("STARFALL_RECORD")=="1")
                    yield return RenderHeroSpells(id);
            }
            Assert.AreEqual(6,names.Count);
            Assert.AreEqual(24,icons.Count);
        }

        IEnumerator RenderHeroSpells(HeroId id)
        {
            var cam=game.FollowCamera;
            var canvas=game.Hud.GetComponent<Canvas>();
            var rt=RenderTexture.GetTemporary(1560,720,24);
            cam.targetTexture=rt;
            cam.aspect=1560f/720;
            canvas.renderMode=RenderMode.ScreenSpaceCamera;
            canvas.worldCamera=cam;
            canvas.planeDistance=2;
            canvas.GetComponent<CanvasScaler>().enabled=false;
            canvas.scaleFactor=1;
            yield return null;
            for(int i=0;i<16;i++)
            {
                game.Advance(.05f);
                Save(cam,rt,"heroes/"+id+"-"+i.ToString("D2"));
            }
            cam.targetTexture=null;
            RenderTexture.ReleaseTemporary(rt);
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            canvas.GetComponent<CanvasScaler>().enabled=true;
            yield return null;
        }

        [UnityTest] public IEnumerator GaleFeatherLayersFollowChargeAndClearOnCancel()
        {
            yield return PickHero(HeroId.Gale);
            game.enabled=false;
            var batch=GameObject.Find("Combat effects");
            var material=batch.GetComponent<MeshRenderer>().sharedMaterial;
            var mesh=batch.GetComponent<MeshFilter>().sharedMesh;
            Assert.IsTrue(material.HasProperty("_WindAtlas"));
            Assert.AreEqual("GaleWind",material.GetTexture("_WindAtlas").name);
            var uv=new List<Vector3>();
            int WindVertices()
            {
                mesh.GetUVs(0,uv);
                Assert.AreEqual(mesh.vertexCount,uv.Count);
                return uv.Count(v=>v.z>.5f);
            }
            var p=game.Simulation.Player;
            float mana=p.Mp;
            var start=Touch("Ability Q",79).position;
            game.Router.Begin(Ability.Q,79,start);
            // Check immediately after full draw, before the rival's first bolt uses the same brushes.
            for(int i=0;i<14;i++) game.Advance(.1f);
            game.Advance(.04f);
            Assert.AreEqual(1,p.Charge);
            int drawn=WindVertices();
            Assert.Greater(drawn,0);
            Assert.IsTrue(uv.Any(v=>v.z>.5f && v.x<.5f && v.y<.5f),"Missing feather brush");
            game.Router.Cancel();
            game.Advance(1f/30);
            Assert.IsFalse(p.Charging);
            Assert.AreEqual(mana,p.Mp);
            Assert.AreEqual(0,p.Cooldowns[Ability.Q]);
            Assert.AreEqual(0,WindVertices(),"Cancelled feathers and full-draw flare must clear together");
            Assert.IsFalse(game.Simulation.Effects.Any(e=>e.Kind==EffectKind.Arrow));

            // The opponent is still allowed to cast. Compare the entire UV stream at the same tick
            // against a run where the player never charged, including the rival's bolt and hit.
            game.Advance(.06f);
            Assert.Greater(WindVertices(),0);
            var afterCancel=uv.ToArray();
            game.Restart();
            yield return Reloaded(HeroId.Gale);
            game.enabled=false;
            game.Simulation.Start();
            for(int i=0;i<14;i++) game.Advance(.1f);
            game.Advance(.04f);
            game.Advance(1f/30);
            game.Advance(.06f);
            mesh=GameObject.Find("Combat effects").GetComponent<MeshFilter>().sharedMesh;
            WindVertices();
            CollectionAssert.AreEqual(uv,afterCancel,"An unrelated impact must survive cancellation unchanged");
        }

        [UnityTest] public IEnumerator GaleDrawsReleasesRollsAndRespawns()
        {
            yield return PickHero(HeroId.Gale);
            game.enabled=false;
            var p=game.Simulation.Player;
            var root=GameObject.Find("Blue Hero").transform;
            var body=root.Find("Body");
            var mesh=GameObject.Find("Combat effects").GetComponent<MeshFilter>().sharedMesh;
            Assert.AreEqual("hero_gale",body.GetComponent<Renderer>().sharedMaterial.mainTexture.name);
            bool DrawnArrow(float x = 401, float y = 349, float vertical = 0)
            {
                // The two ends of the charged shaft are two pairs of vertices in the VFX batch.
                var vertices=mesh.vertices;
                var bounds=body.GetComponent<MeshFilter>().sharedMesh.bounds;
                var grip=bounds.min+new Vector3(x,490-y,0)*(bounds.size.x/512);
                var camera=game.FollowCamera.transform;
                var axis=vertical==0 ? camera.right*Mathf.Sign(body.localScale.x) : camera.up*vertical;
                var tip=body.TransformPoint(grip)-camera.forward*1.65f+axis*Mathf.Lerp(.66f,.39f,p.Charge);
                var tail=tip-axis*(.85f+.48f*p.Charge);
                for (int i=0;i+3<vertices.Length;++i)
                    if (Vector3.Distance((vertices[i]+vertices[i+1])*.5f,tail)<.012f &&
                        Vector3.Distance((vertices[i+2]+vertices[i+3])*.5f,tip)<.012f) return true;
                return false;
            }
            Assert.IsFalse(DrawnArrow());
            bool record=System.Environment.GetEnvironmentVariable("STARFALL_RECORD")=="1";
            if (record) Portrait(game.FollowCamera,body,"gale/idle");
            var start=Touch("Ability Q",72).position;
            var aim=start+Vector2.right*80*game.Hud.Scale;
            game.Router.Begin(Ability.Q,72,start);
            game.Router.Aim(72,aim);
            game.Advance(.1f);
            var slack=body.localRotation;
            Assert.IsTrue(DrawnArrow());
            for (int i=0;i<14;i++) game.Advance(.1f);
            Assert.AreEqual(1,p.Charge);
            Assert.Greater(Quaternion.Angle(slack,body.localRotation),2);
            Assert.IsTrue(DrawnArrow(),"Full draw must track the painted grip");
            Assert.Greater(mesh.vertexCount,0);
            if (record) Portrait(game.FollowCamera,body,"gale/draw");
            foreach (var dir in new[] { Vector2.left,Vector2.up,Vector2.down,Vector2.right,Vector2.up,Vector2.down })
            {
                game.Router.Aim(72,start+dir*80*game.Hud.Scale);
                game.Advance(1f/60);
                Assert.IsTrue(dir.y>0 ? DrawnArrow(408,362,1) : dir.y<0 ? DrawnArrow(406,336,-1) : DrawnArrow(),
                    "The charged shaft must cross the painted grip for "+dir);
                if (record) RecordTurn(body,"charge/"+(body.localScale.x<0 ? "left" : "right")+
                    (dir.y>0 ? "-back" : dir.y<0 ? "-front" : "-side"));
            }
            game.Router.Aim(72,aim);
            var move=Touch("Move",73);
            game.Stick.OnPointerDown(move);
            move.position+=Vector2.left*70*game.Hud.Scale;
            game.Stick.OnDrag(move);
            float stride=0;
            for (int frame=0;frame<12;frame++)
            {
                game.Advance(1f/60);
                stride=Mathf.Max(stride,body.localPosition.magnitude);
                Assert.IsTrue(DrawnArrow(),"Walking must keep the arrow on the bow grip");
            }
            Assert.Greater(stride,.025f,"Walking at full draw must retain a stride");
            game.Stick.OnPointerUp(move);
            game.Router.Release(72,aim);
            game.Advance(.1f);
            game.Advance(.05f);
            Assert.IsFalse(DrawnArrow());
            Assert.IsTrue(game.Simulation.Effects.Any(e=>e.Kind==EffectKind.Arrow));
            game.Cast(Ability.E,p.Position+new Vec2(4,0));
            game.Advance(.15f);
            Assert.IsTrue(p.Rolling);
            Assert.Less(body.up.y,-.4f);
            var pose=body.rotation;
            game.Pause();
            game.Advance(.4f);
            Assert.Less(Quaternion.Angle(pose,body.rotation),.01f);
            game.Resume();
            game.Advance(.2f);
            Assert.IsFalse(p.Rolling);
            Assert.Greater(p.DoubleShotTime,0);
            Assert.AreSame(mesh,GameObject.Find("Combat effects").GetComponent<MeshFilter>().sharedMesh);
            p.TakeDamage(9999);
            game.Advance(.6f);
            Assert.IsFalse(root.gameObject.activeSelf);
            for (int i=0;i<70;i++) game.Advance(.1f);
            Assert.IsTrue(root.gameObject.activeSelf);
            Assert.IsFalse(DrawnArrow());
            Assert.IsNull(GameObject.Find("Next arrow"));
        }

        [UnityTest] public IEnumerator HeroTurnsOnItsFeetAndReboundsFromAStrike()
        {
            game.enabled=false;
            var match=game.Simulation;
            var cam=game.FollowCamera;
            bool record=System.Environment.GetEnvironmentVariable("STARFALL_RECORD")=="1";
            using var art=new ArenaArt(game.Garden,game.UnitSprites);
            var stage=new GameObject("Movement samples").transform;
            try
            {
                var hero=art.CreateHero(Team.Blue,stage);
                var body=hero.Root.Find("Body");
                var skin=body.GetComponent<Renderer>();
                var rt=record ? RenderTexture.GetTemporary(480,360,24) : null;
                var position=cam.transform.position;
                float size=cam.orthographicSize,aspect=cam.aspect;
                try
                {
                    if (record)
                    {
                        cam.targetTexture=rt;
                        cam.orthographicSize=1.95f;
                        cam.aspect=4f/3;
                        cam.transform.position=cam.transform.up*.87f-cam.transform.forward*32;
                        var ring=Object.Instantiate(GameObject.Find("Blue foot glow"),stage);
                        ring.transform.localPosition=Vector3.zero;
                    }
                    for (int i=0;i<90;i++)
                    {
                        var direction=i<12 || i>=44 ? Vector3.zero : i<28 ? Vector3.left : Vector3.right;
                        if (i==46) hero.Attack(Vector3.left);
                        if (i==65) hero.Hit();
                        hero.Animate(match.Player,direction,Vector3.zero,1f/60,match.Effects);
                        if (i<12) Assert.That(body.localScale.y,Is.InRange(1,1.03f));
                        if (i==23 || i==40)
                        {
                            Assert.AreEqual(Mathf.Sign(direction.x),Mathf.Sign(body.localScale.x));
                            Assert.Less(Quaternion.Angle(body.rotation,cam.transform.rotation),2f);
                            StringAssert.StartsWith("hero_starbud_side_run_",skin.sharedMaterial.mainTexture.name);
                        }
                        if (i==49)
                        {
                            Assert.Less(body.localPosition.x,-.18f);
                            Assert.Less(body.localScale.x,-1);
                        }
                        if (i==64) Assert.Less(body.localPosition.magnitude,.001f);
                        if (i==65) Assert.IsTrue(skin.HasPropertyBlock());
                        Assert.AreEqual(Vector3.zero,hero.Root.position);
                        if (record) Save(cam,rt,"unit-review/motion/"+i.ToString("D3"));
                    }
                    Assert.IsFalse(skin.HasPropertyBlock());
                }
                finally
                {
                    if (record)
                    {
                        cam.targetTexture=null;
                        cam.transform.position=position;
                        cam.orthographicSize=size;
                        cam.aspect=aspect;
                        RenderTexture.ReleaseTemporary(rt);
                    }
                }
            }
            finally { Object.Destroy(stage.gameObject); }
            yield return null;
        }

        [UnityTest] public IEnumerator HeroPortraitsReuseBattleMeshes()
        {
            bool record=System.Environment.GetEnvironmentVariable("STARFALL_RECORD")=="1";
            using var art=new ArenaArt(game.Garden,game.UnitSprites);
            var stage=new GameObject("Hero portraits").transform;
            try
            {
                void Check(MobileHero hero,MatchSimulation match,string name)
                {
                    var first=art.CreateHero(hero.Team,stage,hero.Id);
                    var second=art.CreateHero(hero.Team,stage,hero.Id);
                    var parts=first.Root.GetComponentsInChildren<MeshFilter>(true);
                    var copies=second.Root.GetComponentsInChildren<MeshFilter>(true);
                    Assert.AreEqual(parts.Length,copies.Length,name);
                    var surface = first.Root.Find("Body").GetComponent<Renderer>().sharedMaterial;
                    Assert.AreEqual(2,parts.Length,name);
                    Assert.AreSame(game.UnitSprites.shader,surface.shader);
                    string file = hero.Team == Team.Red ? "flamehorn" : name.ToLowerInvariant();
                    Assert.AreSame(Resources.Load<Texture2D>("UnitSprites/hero_"+file),surface.mainTexture,name);
                    Assert.AreSame(surface,second.Root.Find("Body").GetComponent<Renderer>().sharedMaterial,name);
                    foreach(var part in parts)
                    {
                        var expected = part.transform == first.Root ? Resources.Load<Material>("UnitFootRings") : surface;
                        Assert.AreSame(expected,part.GetComponent<MeshRenderer>().sharedMaterial,name);
                        Assert.AreEqual(IndexFormat.UInt16,part.sharedMesh.indexFormat,name);
                    }
                    CollectionAssert.AreEqual(parts.Select(p=>p.sharedMesh),copies.Select(p=>p.sharedMesh),name);
                    Assert.IsTrue(first.Animate(hero,Vector3.zero,Vector3.zero,0,match.Effects));
                    var body=first.Root.Find("Body");
                    var card=body.GetComponent<MeshFilter>().sharedMesh;
                    Assert.AreEqual(4,card.vertexCount);
                    float original=hero.Id switch
                    {
                        HeroId.Starbud or HeroId.Tide => 2.36f, HeroId.Ember => 2.56f, _ => 2.40f
                    };
                    Assert.That(card.bounds.size.x/original,Is.InRange(1.12f,1.18f),name);
                    Assert.AreEqual(0,card.bounds.min.y,.0001f,name);
                    Assert.AreEqual(Color.white,surface.GetColor("_Tint"),name);
                    Portrait(game.FollowCamera,body,record ? "heroes/"+name : null,2);
                    first.Hit();
                    first.Animate(hero,Vector3.zero,Vector3.zero,1f/60,match.Effects);
                    var flash=new MaterialPropertyBlock();
                    body.GetComponent<Renderer>().GetPropertyBlock(flash);
                    Assert.Greater(flash.GetFloat("_Flash"),0,name);
                    first.Animate(hero,Vector3.zero,Vector3.zero,.2f,match.Effects);
                    Assert.IsFalse(body.GetComponent<Renderer>().HasPropertyBlock(),name);
                }
                foreach(HeroId id in System.Enum.GetValues(typeof(HeroId)))
                {
                    var match=new MatchSimulation(id);
                    Check(match.Player,match,id.ToString());
                    if(id==HeroId.Starbud) Check(match.Bot,match,"Rival");
                }
            }
            finally
            {
                Object.Destroy(stage.gameObject);
            }
            yield return null;
        }

        static void Portrait(Camera cam,Transform body,string path,float halfHeight=1.82f)
        {
            // Capture the actual posed meshes without the arena, shadow or HUD.
            var parts=body.GetComponentsInChildren<MeshRenderer>(true);
            int mask=cam.cullingMask;
            var clear=cam.clearFlags;
            var color=cam.backgroundColor;
            var position=cam.transform.position;
            float size=cam.orthographicSize, aspect=cam.aspect;
            int sizePx=path==null ? 192 : 768;
            var rt=RenderTexture.GetTemporary(sizePx,sizePx,24);
            try
            {
                foreach(var part in parts) part.gameObject.layer=30;
                cam.cullingMask=1<<30;
                cam.targetTexture=rt;
                cam.aspect=1;
                cam.orthographicSize=halfHeight;
                cam.clearFlags=CameraClearFlags.SolidColor;
                cam.backgroundColor=Color.magenta;
                cam.transform.position=body.parent.position+cam.transform.up*.98f-cam.transform.forward*32;
                var shot=Capture(cam,rt);
                try
                {
                    var pixels=shot.GetPixels32();
                    int painted=pixels.Count(c=>c.g>45);
                    Assert.Greater(painted,pixels.Length/100,body.parent.name+" missing painting");
                    Assert.Less(painted,pixels.Length/2,body.parent.name+" missing transparency");
                    Assert.IsTrue(pixels.Any(c=>c.g>140 && c.r+c.b>150),body.parent.name+" missing highlights");
                    Assert.IsTrue(pixels.Any(c=>c.r<100 && c.g<100 && c.b<155),body.parent.name+" missing dark contour");
                    Assert.Greater(pixels.Count(c=>c.r>248 && c.b>248 && c.g<4),pixels.Length/2);
                    if (path!=null) WriteFrame(shot,path);
                }
                finally { Object.Destroy(shot); }
            }
            finally
            {
                foreach(var part in parts) part.gameObject.layer=body.parent.gameObject.layer;
                cam.targetTexture=null;
                cam.cullingMask=mask;
                cam.clearFlags=clear;
                cam.backgroundColor=color;
                cam.transform.position=position;
                cam.orthographicSize=size;
                cam.aspect=aspect;
                RenderTexture.ReleaseTemporary(rt);
            }
        }

        [UnityTest] public IEnumerator GaleDrawsWhenAMarkedEnemyParries()
        {
            game.RestartWith(HeroId.Gale,HeroId.Ember);
            yield return Reloaded(HeroId.Gale);
            game.enabled=false;
            var match=game.Simulation;
            var hero=match.Player;
            var bot=match.Bot;
            hero.Move(bot.Position-hero.Position,.5f);
            game.Cast(Ability.W,bot.Position,bot);
            Assert.AreSame(bot,hero.Marked);
            Assert.IsTrue(bot.Cast(Ability.W,bot.Position));
            Assert.IsTrue(hero.Attack(bot));
            Assert.AreEqual(0,bot.ParryTime);
            Assert.AreEqual(bot.MaxHp,bot.Hp);
            Assert.AreEqual(0,hero.Energy);
            game.Advance(1f/60);
            var body=GameObject.Find("Blue Hero").transform.Find("Body");
            Assert.Greater(body.localPosition.magnitude,.09f,"A parried shot still starts the shooting pose");
            Assert.Greater(GameObject.Find("Combat effects").GetComponent<MeshFilter>().sharedMesh.vertexCount,0);
        }

        [UnityTest] public IEnumerator GaleDisplaysEmpoweredShotUntilTheNextAttack()
        {
            yield return PickHero(HeroId.Gale);
            game.enabled=false;
            var m=game.Simulation;
            var hero=m.Player;
            var boss=m.Units.First(u=>u.Kind==UnitKind.Boss && u.Position.Y>0);
            m.Start();
            Assert.IsTrue(m.Attack(boss));
            for(int i=0;i<90 && hero.Energy<hero.MaxEnergy;i++) game.Advance(.05f);
            Assert.AreEqual(hero.MaxEnergy,hero.Energy);
            Assert.AreEqual("强化射击",GameObject.Find("Next arrow").GetComponentInChildren<Text>().text);
            var boost = GameObject.Find("Blue foot glow").transform.Find("Empowered shot");
            Assert.IsTrue(boost.gameObject.activeInHierarchy);
            Assert.AreSame(GameObject.Find("Target ring").GetComponent<MeshFilter>().sharedMesh,
                boost.GetComponent<MeshFilter>().sharedMesh);
            m.StopAttack();
            game.Cast(Ability.E,boss.Position);
            game.Advance(.34f);
            Assert.AreEqual("强化双箭",GameObject.Find("Next arrow").GetComponentInChildren<Text>().text);
            Assert.IsTrue(m.Attack(boss));
            game.Advance(.05f);
            Assert.AreEqual(0,hero.Energy);
            Assert.IsNull(GameObject.Find("Next arrow"));
            Assert.IsFalse(boost.gameObject.activeInHierarchy);
            Assert.IsTrue(m.Effects.Any(e=>e.Owner==hero && e.Kind==EffectKind.Shot));
            var body=GameObject.Find("Blue Hero").transform.Find("Body");
            Assert.Greater(body.localPosition.magnitude,.08f);
            float previous=1;
            float afterFirst=boss.Hp;
            for(int i=0;i<7;i++)
            {
                game.Advance(1f/30);
                float reach=body.localPosition.magnitude;
                Assert.LessOrEqual(reach,previous+.001f,"The second impact must not restart the draw");
                previous=reach;
            }
            Assert.Less(boss.Hp,afterFirst);
            Assert.Less(previous,.055f);
        }

        [UnityTest] public IEnumerator GaleOverlappingVolleysFreezeAndClearOnRestart()
        {
            game.RestartWith(HeroId.Gale,HeroId.Gale);
            yield return Reloaded(HeroId.Gale);
            game.enabled=false;
            var match=game.Simulation;
            var center=(match.Player.Position+match.Bot.Position)*.5f;
            game.Cast(Ability.R,center);
            Assert.IsTrue(match.Bot.Cast(Ability.R,center+new Vec2(1,0)));
            game.Advance(.22f);
            Assert.AreEqual(2,match.Effects.Count(e=>e.Kind==EffectKind.Volley));
            var batch=GameObject.Find("Combat effects");
            var mesh=batch.GetComponent<MeshFilter>().sharedMesh;
            var vertices=mesh.vertices;
            var colors=mesh.colors32;
            Assert.IsTrue(colors.Any(c=>c.r>230 && c.g<110));
            Assert.IsTrue(colors.Any(c=>c.g>200 && c.r<100));
            if(System.Environment.GetEnvironmentVariable("STARFALL_RECORD")=="1")
            {
                var cam=game.FollowCamera;
                var rt=RenderTexture.GetTemporary(1560,720,24);
                var mask=cam.cullingMask;
                var layer=batch.layer;
                float ratio=cam.aspect;
                try
                {
                    cam.targetTexture=rt;
                    cam.aspect=1560f/720;
                    Save(cam,rt,"gale/overlap");
                    batch.layer=30;
                    cam.cullingMask=1<<30;
                    Save(cam,rt,"gale/overlap-fx");
                }
                finally
                {
                    cam.cullingMask=mask;
                    batch.layer=layer;
                    cam.targetTexture=null;
                    cam.aspect=ratio;
                    RenderTexture.ReleaseTemporary(rt);
                }
            }
            game.Pause();
            game.Advance(.5f);
            CollectionAssert.AreEqual(vertices,mesh.vertices);
            game.Resume();
            int peak=vertices.Length;
            for(int i=0;i<38;i++)
            {
                game.Advance(.05f);
                peak=Mathf.Max(peak,mesh.vertexCount);
            }
            Assert.That(peak,Is.InRange(1,8192));
            Debug.Log("Gale overlapping effect vertices: "+peak);
            game.Restart();
            yield return Reloaded(HeroId.Gale);
            Assert.IsFalse(game.Simulation.Effects.Any());
            Assert.AreEqual(0,GameObject.Find("Combat effects").GetComponent<MeshFilter>().sharedMesh.vertexCount);
        }

        [UnityTest] public IEnumerator GaleCombatKeepsOneMeshThroughTheFinalStorm()
        {
            yield return PickHero(HeroId.Gale);
            game.enabled=false;
            var match=game.Simulation;
            var hero=match.Player;
            var target=match.Bot;
            var mesh=GameObject.Find("Combat effects").GetComponent<MeshFilter>();
            var original=mesh.sharedMesh;
            var cam=game.FollowCamera;
            var canvas=game.Hud.GetComponent<Canvas>();
            bool record=System.Environment.GetEnvironmentVariable("STARFALL_RECORD")=="1";
            var rt=record ? RenderTexture.GetTemporary(1560,720,24) : null;
            int rounds=0,storm=0,draw=0,shots=0,peak=0;
            match.Cue+=cue=>{
                if (cue.Owner!=hero) return;
                switch (cue.Kind)
                {
                    case EffectKind.Volley: rounds++; break;
                    case EffectKind.Windstorm: storm++; break;
                    case EffectKind.FullDraw: draw++; break;
                    case EffectKind.WindShot:
                    case EffectKind.Shot: shots++; break;
                }
            };
            try
            {
                if (record)
                {
                    cam.targetTexture=rt;
                    cam.aspect=1560f/720;
                    canvas.renderMode=RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera=cam;
                    canvas.planeDistance=2;
                    canvas.GetComponent<CanvasScaler>().enabled=false;
                    canvas.scaleFactor=1;
                    yield return null;
                }
                var q=RectTransformUtility.WorldToScreenPoint(record ? cam : null,GameObject.Find("Ability Q").transform.position);
                for(int frame=0;frame<100;frame++)
                {
                    if(frame==2) game.Cast(Ability.W,target.Position,target);
                    if(frame==9) game.Cast(Ability.E,hero.Position+new Vec2(4,-1));
                    if(frame==18) game.Attack();
                    if(frame==24) { match.StopAttack(); game.Router.Begin(Ability.Q,12,q); }
                    if(frame==55) game.Router.Release(12,q);
                    if(frame==60) game.Cast(Ability.R,target.Position);
                    game.Advance(.05f);
                    peak=Mathf.Max(peak,original.vertexCount);
                    if(record) Save(cam,rt,"gale/combat/"+frame.ToString("D3"));
                }
                Assert.AreEqual(2,shots);
                Assert.AreEqual(1,draw);
                Assert.AreEqual(MobileHero.VolleyCount-1,rounds);
                Assert.AreEqual(1,storm);
                Assert.AreSame(original,mesh.sharedMesh);
                Assert.That(peak,Is.InRange(1,8192));
                Debug.Log("Gale peak effect vertices: "+peak);
            }
            finally
            {
                if (record)
                {
                    cam.targetTexture=null;
                    RenderTexture.ReleaseTemporary(rt);
                }
            }
        }

        [UnityTest] public IEnumerator RenderGaleControlsOnPhoneAndTablet()
        {
            if (SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null) Assert.Ignore("Requires a graphics device");
            foreach(var size in new[]{new Vector2Int(1560,720),new Vector2Int(1200,900)})
            {
                game.RestartWith(HeroId.Gale,HeroId.Starbud);
                yield return Reloaded(HeroId.Gale);
                game.enabled=false;
                var p=game.Simulation.Player;
                var bot=game.Simulation.Bot;
                var cam=game.FollowCamera;
                var canvas=game.Hud.GetComponent<Canvas>();
                var rt=RenderTexture.GetTemporary(size.x,size.y,24);
                try
                {
                    cam.targetTexture=rt;
                    cam.aspect=(float)size.x/size.y;
                    canvas.renderMode=RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera=cam;
                    canvas.planeDistance=2;
                    canvas.GetComponent<CanvasScaler>().enabled=false;
                    canvas.scaleFactor=Mathf.Min(size.x/1160f,size.y/720f);
                    yield return null;
                    game.Advance(.1f);
                    var path="gale/hud-"+size.x+"-";
                    Vector2 ButtonAt(Ability a) => RectTransformUtility.WorldToScreenPoint(cam,GameObject.Find("Ability "+a).transform.position);
                    var w=ButtonAt(Ability.W);
                    game.Router.Begin(Ability.W,1,w);
                    game.Router.Release(1,w);
                    game.Advance(.1f);
                    Assert.IsTrue(game.Router.WaitingForPick);
                    Save(cam,rt,path+"pick");
                    game.SelectAt(cam.WorldToScreenPoint(new Vector3(bot.Position.X,1,bot.Position.Y)));
                    Assert.AreSame(bot,p.Marked);
                    var e=ButtonAt(Ability.E);
                    game.Router.Begin(Ability.E,2,e);
                    game.Router.Release(2,e+Vector2.right*80*game.Hud.Scale);
                    game.Advance(.36f);
                    Assert.IsNotNull(GameObject.Find("Next arrow"));
                    Assert.IsNotNull(GameObject.Find("Wind mark"));
                    Save(cam,rt,path+"double");
                    var q=ButtonAt(Ability.Q);
                    game.Router.Begin(Ability.Q,3,q);
                    for(int i=0;i<16;i++) game.Advance(.1f);
                    Assert.AreEqual(1,p.Charge);
                    Save(cam,rt,path+"charge");
                    game.Router.Cancel();
                    var r=ButtonAt(Ability.R);
                    game.Router.Begin(Ability.R,4,r);
                    game.Router.Release(4,r);
                    game.Advance(.1f);
                    Assert.IsTrue(game.Router.WaitingForPick);
                    Save(cam,rt,path+"area");
                    game.Router.Cancel();
                    game.Advance(.05f);
                    Save(cam,rt,path+"cancel");
                    game.Cast(Ability.R,bot.Position);
                    game.Advance(.21f);
                    Assert.IsTrue(game.Simulation.Effects.Any(f=>f.Kind==EffectKind.Volley));
                    Save(cam,rt,path+"rain");
                }
                finally
                {
                    cam.targetTexture=null;
                    RenderTexture.ReleaseTemporary(rt);
                }
            }
        }

        [UnityTest] public IEnumerator RenderPhoneAndTablet()
        {
            if (SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null) Assert.Ignore("Requires a graphics device");
            var canvas=game.Hud.GetComponent<Canvas>();
            var cam=game.FollowCamera;
            canvas.renderMode=RenderMode.ScreenSpaceCamera;
            canvas.worldCamera=cam;
            canvas.planeDistance=2;
            foreach(var size in new[]{new Vector2Int(1560,720),new Vector2Int(1200,900)})
            {
                var rt=RenderTexture.GetTemporary(size.x,size.y,24);
                cam.targetTexture=rt;
                cam.aspect=(float)size.x/size.y;
                var scaler=canvas.GetComponent<CanvasScaler>();
                scaler.enabled=false;
                canvas.scaleFactor=Mathf.Min(size.x/1160f,size.y/720f);
                yield return null;
                yield return null;
                Save(cam,rt,"mobile-"+size.x);
                var cover=game.Hud.ShowCover();
                Canvas.ForceUpdateCanvases();
                var bounds=cover.rectTransform.rect;
                Assert.AreEqual((float)cover.texture.width/cover.texture.height,bounds.width/bounds.height,.001f);
                Assert.GreaterOrEqual(bounds.width*canvas.scaleFactor,size.x-1);
                Assert.GreaterOrEqual(bounds.height*canvas.scaleFactor,size.y-1);
                Save(cam,rt,"gemini-v2-integration/loading-"+size.x);
                cover.gameObject.SetActive(false);
                Object.Destroy(cover.gameObject);
                game.ChooseHero();
                yield return null;
                GameObject.Find(size.x==1560?"Pick Ember":"Pick Dusk").GetComponent<Button>().onClick.Invoke();
                Save(cam,rt,"heroes/roster-"+size.x);
                game.Hud.BackFromHeroes();
                var dash=RectTransformUtility.WorldToScreenPoint(cam,GameObject.Find("Ability E").transform.position);
                game.Router.Begin(Ability.E,18,dash);
                game.Router.Aim(18,dash+new Vector2(15,182)*game.Hud.Scale);
                yield return null;
                var arrow=GameObject.Find("Dash direction").GetComponent<LineRenderer>();
                Assert.IsTrue(arrow.enabled && !game.Router.Cancelling);
                Assert.That(GameObject.Find("Aim path").GetComponent<LineRenderer>().startColor.a,Is.InRange(.7f,.9f));
                Assert.AreEqual(game.Router.Destination().Y,arrow.GetPosition(1).z,.001f);
                var guide=GameObject.Find("Skill guide").GetComponent<RectTransform>();
                var lowerEdge=cam.WorldToScreenPoint(guide.TransformPoint(new Vector3(0,guide.rect.yMin,0)));
                var tip=cam.WorldToScreenPoint(arrow.transform.TransformPoint(arrow.GetPosition(1)));
                Assert.Less(tip.y+8*game.Hud.Scale,lowerEdge.y,"The guide must leave the upward dash arrow clear");
                Assert.IsNull(GameObject.Find("Scoreboard"));
                Save(cam,rt,"heroes/dash-"+size.x);
                var cancel=RectTransformUtility.WorldToScreenPoint(cam,GameObject.Find("Cancel aim").transform.position);
                game.Router.Aim(18,cancel);
                yield return null;
                Assert.IsTrue(game.Router.Cancelling);
                Save(cam,rt,"heroes/cancel-"+size.x);
                game.Router.Release(18,cancel);
                Assert.IsFalse(game.Simulation.Started);
                yield return null;
                Assert.IsFalse(arrow.enabled);
                Assert.IsNotNull(GameObject.Find("Scoreboard"));
                if(size.x==1560)
                {
                    game.Pause(true);
                    yield return null;
                    var items=GameObject.FindObjectsOfType<Image>().Where(img=>img.name=="Item art")
                        .Select(img=>img.sprite.texture.name);
                    CollectionAssert.AreEquivalent(Enumerable.Range(0,5).Select(i=>"Shop_Items_"+i),items);
                    Save(cam,rt,"mobile-shop");
                    game.Resume();
                    Vector2 start=RectTransformUtility.WorldToScreenPoint(cam,GameObject.Find("Ability R").transform.position);
                    game.Router.Begin(Ability.R,17,start);
                    game.Router.Aim(17,start+new Vector2(-98,30));
                    yield return null;
                    Save(cam,rt,"mobile-aim");
                    game.Router.Cancel();
                }
                cam.targetTexture=null;
                RenderTexture.ReleaseTemporary(rt);
            }
        }
        [UnityTest] public IEnumerator RenderCombat()
        {
            if (SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null) Assert.Ignore("Requires a graphics device");
            var canvas=game.Hud.GetComponent<Canvas>();
            var cam=game.FollowCamera;
            var rt=RenderTexture.GetTemporary(1560,720,24);
            cam.targetTexture=rt;
            cam.aspect=1560f/720;
            canvas.renderMode=RenderMode.ScreenSpaceCamera;
            canvas.worldCamera=cam;
            canvas.planeDistance=2;
            canvas.GetComponent<CanvasScaler>().enabled=false;
            canvas.scaleFactor=1;
            yield return null;
            game.enabled=false;
            var match=game.Simulation;
            bool record=System.Environment.GetEnvironmentVariable("STARFALL_RECORD")=="1";
            var move=new PointerEventData(EventSystem.current) {pointerId=77,position=new Vector2(175,150)};
            if (record) Directory.CreateDirectory("../output/combat");
            try
            {
                for(int frame=0;frame<96;frame++)
                {
                    if (frame==1)
                    {
                        game.Stick.OnPointerDown(move);
                        move.position+=new Vector2(54,-8);
                        game.Stick.OnDrag(move);
                    }
                    if (frame==5) game.Cast(Ability.Q,match.Bot.Position);
                    if (frame==11) game.Stick.OnPointerUp(move);
                    if (frame==15) game.Cast(Ability.W,match.Bot.Position);
                    if (frame==29) game.Cast(Ability.E,new Vec2(3.7f,3.4f));
                    if (frame==42) game.Cast(Ability.R,match.Bot.Position);
                    if (frame==57) game.Attack();
                    for(int step=0;step<3;step++) game.Advance(1f/60);
                    string key=frame switch {7=>"bolt",20=>"anchor",30=>"dash",48=>"storm",54=>"impact",_=>null};
                    if (key!=null) Save(cam,rt,"mobile-"+key);
                    if (record) Save(cam,rt,"combat/"+frame.ToString("D3"));
                }
                Assert.Greater(match.Player.Cooldowns[Ability.R],0);
                Assert.IsFalse(match.Effects.Any(e=>e.Owner==match.Player && e.Kind==EffectKind.Starfall));
            }
            finally
            {
                cam.targetTexture=null;
                RenderTexture.ReleaseTemporary(rt);
            }
        }

        static void Save(Camera cam,RenderTexture rt,string name)
        {
            var shot=Capture(cam,rt);
            try { WriteFrame(shot,name); }
            finally { Object.Destroy(shot); }
        }

        static Texture2D Capture(Camera cam,RenderTexture rt)
        {
            Canvas.ForceUpdateCanvases();
            var request=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};
            RenderPipeline.SubmitRenderRequest(cam,request);
            var prev=RenderTexture.active;
            RenderTexture.active=rt;
            var shot=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
            shot.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
            shot.Apply();
            RenderTexture.active=prev;
            return shot;
        }

        static void WriteFrame(Texture2D shot,string name)
        {
            Directory.CreateDirectory(Path.GetDirectoryName("../output/"+name));
            File.WriteAllBytes("../output/"+name+".png",shot.EncodeToPNG());
        }
    }
}
