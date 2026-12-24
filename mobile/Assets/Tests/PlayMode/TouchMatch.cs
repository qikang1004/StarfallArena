using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Starfall.Mobile.Core;
using Starfall.Mobile.Input;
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
    public class TouchMatch
    {
        MatchDriver game;
        [UnitySetUp] public IEnumerator Setup()
        {
            yield return SceneManager.LoadSceneAsync("Main");
            yield return null;
            game = Object.FindObjectOfType<MatchDriver>();
            Assert.NotNull(game);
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

        [UnityTest] public IEnumerator AimAppearsImmediatelyAndDragOutCancels()
        {
            var q=Touch("Ability Q",34);
            var player=game.Simulation.Player;
            game.Router.Begin(Ability.Q,34,q.position);
            Assert.NotNull(GameObject.Find("Aim stick"),"Aim feedback is visible on touch down");
            game.Router.Aim(34,q.position+Vector2.left*185*game.Hud.Scale);
            Assert.IsTrue(game.Router.Cancelling,"Dragging well beyond the aim ring cancels");
            game.Router.Release(35,q.position);
            Assert.AreEqual(Ability.Q,game.Router.Pending);
            game.Router.Aim(34,q.position+Vector2.left*65*game.Hud.Scale);
            Assert.IsFalse(game.Router.Cancelling,"Dragging back restores aiming");
            game.Router.Release(34,q.position+Vector2.left*185*game.Hud.Scale);
            Assert.IsNull(game.Router.Pending);
            Assert.AreEqual(0,player.Cooldowns[Ability.Q]);
            Assert.AreEqual(player.MaxMp,player.Mp);
            Assert.IsFalse(game.Simulation.Started);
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
            var shield=Touch("Ability W",6);
            GameObject.Find("Ability W").GetComponent<AbilityButton>().OnPointerDown(shield);
            Assert.Greater(m.Player.Shield,0);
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
                Assert.Greater(player.Shield,0);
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
                Assert.AreEqual(player.Position.X+MobileHero.RangeFor(Ability.R),game.Router.Destination().X,.01f);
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
                if(size.x==1560)
                {
                    game.Pause(true);
                    yield return null;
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
        static void Save(Camera cam,RenderTexture rt,string name)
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
            Directory.CreateDirectory("../output");
            File.WriteAllBytes("../output/"+name+".png",shot.EncodeToPNG());
            Object.Destroy(shot);
        }
    }
}
