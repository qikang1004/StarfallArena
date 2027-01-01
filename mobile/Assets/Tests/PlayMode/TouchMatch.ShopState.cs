using System.Collections;
using NUnit.Framework;
using Starfall.Mobile.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Starfall.Mobile.Tests
{
    public partial class TouchMatch
    {
        [UnityTest] public IEnumerator ShopShowsPurchaseStateAndKeepsControlsInSafeArea()
        {
            game.Pause(true);
            yield return null;
            var match = game.Simulation;
            var player = match.Player;
            Assert.IsTrue(match.Paused);
            Assert.AreEqual(0, match.Time);
            Assert.AreEqual("可购买", ShopCardState("法术之书").text);
            Click("法术之书");
            Assert.AreEqual(80, player.Gold);
            Assert.AreEqual(110, player.Power);
            Assert.AreEqual(1, player.Items.Count);
            Assert.AreEqual("再得 270 金币", ShopCardState("攻击之剑").text);
            Assert.AreEqual("350 金币", ShopCardText("攻击之剑", "Item price").text);
            Click("攻击之剑");
            Assert.AreEqual(80, player.Gold);
            Assert.AreEqual(1, player.Items.Count);
            Click("返回战场");
            Assert.IsFalse(match.Paused);
            Assert.IsFalse(match.Started);

            game.Restart();
            yield return Reloaded(HeroId.Starbud);
            Assert.AreEqual(500, game.Simulation.Player.Gold);
            Assert.Zero(game.Simulation.Player.Items.Count);

            foreach (var size in new[] { new Vector2Int(2340, 1080), new Vector2Int(1024, 768) })
            {
                game.RestartWith(HeroId.Gale, HeroId.Starbud);
                yield return Reloaded(HeroId.Gale);
                yield return CheckShopAtSize(size);
                Assert.IsFalse(game.Simulation.Started);
            }
        }

        IEnumerator CheckShopAtSize(Vector2Int size)
        {
            var player = game.Simulation.Player;
            Assert.AreEqual(500, player.Gold);
            Assert.Zero(player.Items.Count);
            var canvas = game.Hud.GetComponent<Canvas>();
            var cam = game.FollowCamera;
            var scaler = canvas.GetComponent<CanvasScaler>();
            var oldMode = canvas.renderMode;
            var oldCamera = canvas.worldCamera;
            float oldScale = canvas.scaleFactor, oldPlane = canvas.planeDistance, oldAspect = cam.aspect;
            var oldTarget = cam.targetTexture;
            bool oldScalerEnabled = scaler.enabled, oldCameraEnabled = cam.enabled;
            bool record = SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null &&
                System.Environment.GetEnvironmentVariable("STARFALL_RECORD") == "1";
            var target = RenderTexture.GetTemporary(size.x, size.y, 24);
            cam.enabled = false;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 2;
            scaler.enabled = false;
            try
            {
                cam.targetTexture = target;
                cam.aspect = (float)size.x / size.y;
                canvas.scaleFactor = Mathf.Min(size.x / 1160f, size.y / 720f);
                game.Pause(true);
                yield return null;
                Canvas.ForceUpdateCanvases();

                var panel = GameObject.Find("Equipment store").GetComponent<RectTransform>();
                var corners = new Vector3[4];
                panel.GetWorldCorners(corners);
                // Allow representative asymmetric landscape insets in both viewports.
                foreach (var corner in corners)
                {
                    var point = cam.WorldToViewportPoint(corner);
                    Assert.That(point.x, Is.InRange(.1f, .94f), $"shop width at {size}");
                    Assert.That(point.y, Is.InRange(.05f, .91f), $"shop height at {size}");
                }

                void CheckFrame(string state)
                {
                    foreach (var label in panel.GetComponentsInChildren<Text>()) CheckShopTextFits(label);
                    if (record) Save(cam, target, $"shop-state/{state}-{size.x}");
                }

                Assert.AreEqual("可购买", ShopCardState("攻击之剑").text);
                CheckFrame("opening");
                GameObject.Find("法术之书").GetComponent<Button>().onClick.Invoke();
                Assert.AreEqual("再得 270 金币", ShopCardState("攻击之剑").text);
                CheckFrame("shortfall");
                player.Reward(440, 0);
                GameObject.Find("疾风之靴").GetComponent<Button>().onClick.Invoke();
                Assert.AreEqual("已购一双", ShopCardState("疾风之靴").text);
                CheckFrame("limited");
                player.Reward(4 * MatchSimulation.Price(Item.Charm) - player.Gold, 0);
                var charm = GameObject.Find("魔法护符").GetComponent<Button>();
                for (int i = 0; i < 4; i++) charm.onClick.Invoke();
                Assert.AreEqual(6, player.Items.Count);
                Assert.AreEqual(0, player.Gold);
                foreach (var button in panel.GetComponentsInChildren<Button>())
                {
                    var state = button.transform.Find("Item state");
                    if (state != null) Assert.AreEqual("装备栏已满", state.GetComponent<Text>().text);
                }
                CheckFrame("full");
                game.Resume();
            }
            finally
            {
                cam.targetTexture = oldTarget;
                cam.aspect = oldAspect;
                cam.enabled = oldCameraEnabled;
                canvas.renderMode = oldMode;
                canvas.worldCamera = oldCamera;
                canvas.planeDistance = oldPlane;
                canvas.scaleFactor = oldScale;
                scaler.enabled = oldScalerEnabled;
                RenderTexture.ReleaseTemporary(target);
                Canvas.ForceUpdateCanvases();
            }
        }

        static Text ShopCardState(string card) => ShopCardText(card, "Item state");
        static Text ShopCardText(string card, string label) => GameObject.Find(card).transform.Find(label).GetComponent<Text>();

        static void CheckShopTextFits(Text label)
        {
            foreach (char character in label.text)
                Assert.IsTrue(label.font.HasCharacter(character), $"Missing glyph in {label.text}: {character}");
            Assert.LessOrEqual(label.preferredWidth, label.rectTransform.rect.width, label.text);
        }
    }
}
