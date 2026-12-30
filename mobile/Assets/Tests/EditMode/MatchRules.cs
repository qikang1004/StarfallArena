using System.Linq;
using NUnit.Framework;
using Starfall.Mobile.Core;
using UnityEditor;
using UnityEngine;

namespace Starfall.Mobile.Tests
{
    public class MatchRules
    {
        [Test] public void SceneAndAssetsAreIncluded()
        {
            Assert.That(EditorBuildSettings.scenes.Any(s=>s.enabled && s.path=="Assets/Scenes/Main.unity"));
            var garden=AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Starfall.mat");
            Assert.IsNotNull(garden);
            Assert.IsFalse(garden.enableInstancing,"Keep the GLES-compatible SRP batch path for the shared arena material");
            Assert.AreEqual("Starfall/Garden",garden.shader.name);
            Assert.IsFalse(ShaderUtil.ShaderHasError(garden.shader));
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/StarfallSC.ttf"));
            var heroes=Resources.Load<Texture2D>("HeroAtlas");
            Assert.IsNotNull(heroes);
            Assert.AreEqual(1024,heroes.width);
            Assert.AreEqual(1024,heroes.height);
            Assert.IsFalse(PlayerSettings.allowedAutorotateToPortrait);
            Assert.That(PlayerSettings.Android.targetArchitectures.HasFlag(AndroidArchitecture.ARM64));
        }

        [Test] public void HeroDeathDoesNotEndMatch()
        {
            var m = new MatchSimulation();
            m.Start();
            m.Player.TakeDamage(10000);
            m.Step(6,default);
            Assert.IsFalse(m.Player.IsAlive);
            Assert.IsNull(m.Winner);
            m.Step(1,default);
            Assert.IsTrue(m.Player.IsAlive);
            Assert.AreEqual(-25,m.Player.Position.X);
        }

        [Test] public void GardenFloorKeepsWaterMaskAndAndroidCompression()
        {
            const string path = "Assets/Art/GardenFloor.png";
            var floor = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Starfall.mat");
            Assert.AreSame(floor, material.GetTexture("_GardenMap"));
            Assert.AreEqual(2048, floor.width);
            Assert.AreEqual(2048, floor.height);
            Assert.Greater(floor.mipmapCount, 1);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            Assert.AreEqual(TextureImporterAlphaSource.FromInput, importer.alphaSource);
            Assert.IsFalse(importer.alphaIsTransparency, "Alpha controls river flow, not transparency");
            var android = importer.GetPlatformTextureSettings("Android");
            Assert.IsTrue(android.overridden);
            Assert.AreEqual(TextureImporterFormat.ETC2_RGBA8, android.format);
        }

        [Test] public void GardenPaintKeepsCrossingsDryAndRiverOpen()
        {
            // Read the source PNG to test the mask without enabling CPU readback on devices.
            var image = new Texture2D(2,2);
            try
            {
                Assert.IsTrue(image.LoadImage(System.IO.File.ReadAllBytes("Assets/Art/GardenFloor.png")));
                var pixels = image.GetPixels32();
                Color32 At(int x, int z) => pixels[(image.height/2 + z)*image.width + image.width/2 + x];
                const int scale = 32;
                foreach (int lane in new[] { -14, 0, 14 })
                {
                    for (int z = -2*scale; z < 2*scale; z++)
                    for (int x = -3*scale; x < 3*scale; x++)
                        if (At(x,lane*scale+z).a != 255)
                            Assert.Fail($"Moving water on bridge at pixel offset {x}, {lane*scale+z}");
                }
                foreach (int side in new[] { -1, 1 })
                {
                    Assert.AreEqual(255,At(0,side*9*scale).a,"River camp");
                    for (int z = 3*scale; z <= 20*scale; z++)
                    {
                        if (Mathf.Abs(z-9*scale) < 2.5f*scale || Mathf.Abs(z-14*scale) < 2.5f*scale)
                            continue;
                        for (int x = -scale; x <= scale; x++)
                            if (At(x,side*z).a != 63)
                                Assert.Fail($"Blocked river at pixel offset {x}, {side*z}");
                    }
                }
                Assert.IsFalse(AssetDatabase.GetDependencies("Assets/Scenes/Main.unity")
                    .Any(path => path.StartsWith("Assets/Art/RefSupplement/")),
                    "Only the baked map should be referenced by the scene");
            }
            finally { Object.DestroyImmediate(image); }
        }

        [Test] public void AllLanesSpawnAndAnIdlePlayerLosesTheirCrystal()
        {
            var m = new MatchSimulation();
            Assert.AreEqual(18,m.Units.Count(x=>x.Kind==UnitKind.Minion));
            Assert.AreEqual(6,m.Units.Count(x=>x.Kind==UnitKind.Tower));
            m.Start();
            m.Step(600,default);
            Assert.AreEqual(Team.Red,m.Winner);
            Assert.IsFalse(m.Units.Single(u=>u.Kind==UnitKind.Base && u.Team==Team.Blue).IsAlive);
        }
    }
}
