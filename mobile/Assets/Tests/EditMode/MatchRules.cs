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
            var units=AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Starfall_Sprite25D.mat");
            Assert.That(AssetDatabase.GetDependencies("Assets/Scenes/Main.unity"),Does.Contain(AssetDatabase.GetAssetPath(units)));
            Assert.AreEqual("Starfall/Sprite25D",units.shader.name);
            Assert.IsFalse(ShaderUtil.ShaderHasError(units.shader));
            Assert.AreEqual(1,units.passCount);
            Assert.AreEqual((int)UnityEngine.Rendering.RenderQueue.Transparent-5,units.renderQueue);
            foreach (string prop in new[] { "_MainTex", "_Flash", "_Tint" }) Assert.IsTrue(units.HasProperty(prop),prop);
            Assert.AreEqual(Color.white,units.GetColor("_Tint"));
            var mode=new UnityEngine.Rendering.ShaderTagId("LightMode");
            Assert.AreEqual("UniversalForward",units.shader.FindPassTagValue(units.FindPass("Sprite25D"),mode).name);
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/StarfallSC.ttf"));
            var heroes=Resources.Load<Texture2D>("HeroAtlas");
            Assert.IsNotNull(heroes);
            Assert.AreEqual(1024,heroes.width);
            Assert.AreEqual(1024,heroes.height);
            Assert.IsFalse(PlayerSettings.allowedAutorotateToPortrait);
            Assert.That(PlayerSettings.Android.targetArchitectures.HasFlag(AndroidArchitecture.ARM64));
        }

        [Test] public void UnitPaintingsKeepSmoothAlphaAndAndroidCompression()
        {
            foreach (var name in new[] { "hero_starbud","hero_flamehorn","hero_ember","hero_gale","hero_tide",
                "hero_moss","hero_dusk","minion_blue","minion_red","creep_mushroom","tower_blue","tower_red","core_blue","core_red" })
                AssertUnitPainting(name);
        }

        [TestCase("back")]
        [TestCase("side")]
        public void DirectionalPaintingsKeepSmoothAlphaAndAndroidCompression(string direction)
        {
            foreach (var name in new[] { "hero_starbud","hero_flamehorn","hero_ember","hero_gale","hero_tide",
                "hero_moss","hero_dusk","minion_blue","minion_red","creep_mushroom" })
                AssertUnitPainting(name+"_"+direction);
        }

        [Test] public void GeminiPaintingsAreCompleteAndKeepTheirTransparency()
        {
            foreach (string view in new[] {"","_side","_back"})
            {
                foreach (string unit in new[] {"boss_startide","minion_blue_ranged","minion_red_ranged"})
                    AssertUnitPainting(unit+view);
            }
            foreach (var sheet in new[] {"Rocks","Bushes","Trees","Riverbank","Bridge","River_Plants"})
                for (int slot=0;slot<4;slot++)
                    AssertUnitPainting($"Environment_{sheet}_A_{slot}","EnvSprites");
            foreach (var sheet in new[] {"Summons_A","core_blue_parts","core_red_parts","tower_blue_parts","tower_red_parts"})
                for (int slot=0;slot<4;slot++)
                    AssertUnitPainting($"{sheet}_{slot}","StructureParts");
            foreach (string hero in new[] {"starbud","flamehorn","ember","gale","tide","moss","dusk"})
            {
                int androidSize = hero == "starbud" || hero == "gale" ? 512 : 256;
                foreach (string view in new[] {"","_side","_back"})
                    for (int frame=0;frame<6;frame++)
                        AssertUnitPainting($"hero_{hero}{view}_run_{frame}","RunCycles",512,androidSize);
                AssertUnitPainting("Portrait_"+hero,"Portraits",256);
                for (int slot=0;slot<4;slot++) AssertUnitPainting($"VFX_{hero}_{slot}","VFX",256);
            }
            for (int item=0;item<5;item++) AssertUnitPainting("Shop_Items_"+item,"ShopIcons",256);
            Assert.IsNull(Resources.Load<Texture2D>("ShopIcons/Shop_Items_5"));
            var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Strokes.mat");
            Assert.IsFalse(ShaderUtil.ShaderHasError(material.shader));
            var brushes = Resources.Load<Texture2D>("VFX/BrushAtlas");
            Assert.AreSame(brushes,material.GetTexture("_BrushAtlas"));
            Assert.AreEqual(2048,brushes.width);
            Assert.AreEqual(1024,brushes.height);
            Assert.AreEqual(1,brushes.mipmapCount);
            var cover = Resources.Load<Texture2D>("Loading/StarlitValley");
            Assert.AreEqual(16f/9, (float)cover.width/cover.height,.005f);
        }

        static void AssertUnitPainting(string name, string folder = "UnitSprites", int size = 512, int androidSize = 512)
        {
            var texture = Resources.Load<Texture2D>(folder+"/"+name);
            Assert.IsNotNull(texture,name);
            int imported = EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android ? Mathf.Min(size,androidSize) : size;
            Assert.AreEqual(imported,texture.width,name);
            Assert.AreEqual(imported,texture.height,name);
            Assert.AreEqual(size==512,texture.mipmapCount>1,name);
            var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(texture));
            importer.GetSourceTextureWidthAndHeight(out int width,out int height);
            Assert.AreEqual(size,width,name);
            Assert.AreEqual(size,height,name);
            Assert.IsTrue(importer.sRGBTexture && importer.alphaIsTransparency && importer.DoesSourceTextureHaveAlpha(),name);
            Assert.AreEqual(TextureImporterAlphaSource.FromInput,importer.alphaSource,name);
            Assert.AreEqual(TextureWrapMode.Clamp,importer.wrapModeU,name);
            Assert.AreEqual(TextureWrapMode.Clamp,importer.wrapModeV,name);
            Assert.AreEqual(FilterMode.Trilinear,importer.filterMode,name);
            var android = importer.GetPlatformTextureSettings("Android");
            Assert.IsTrue(android.overridden,name);
            Assert.AreEqual(androidSize,android.maxTextureSize,name);
            Assert.AreEqual(TextureImporterFormat.ETC2_RGBA8,android.format,name);
        }

        [Test] public void DirectionalReferenceAtlasesStayOutsideResourcesAndSceneDependencies()
        {
            var scenes = EditorBuildSettings.scenes.Where(scene=>scene.enabled).Select(scene=>scene.path).ToArray();
            var dependencies = AssetDatabase.GetDependencies(scenes);
            foreach (var name in new[] { "HeroesMain_Back","HeroesMain_Side","HeroesAndMinions_Back","HeroesAndMinions_Side" })
            {
                string file = name+"_2048x2048";
                string path = "Assets/Art/RefSupplement/"+file+".png";
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Texture2D>(path),file);
                Assert.IsNull(Resources.Load<Texture2D>(file),file);
                Assert.That(dependencies,Does.Not.Contain(path));
            }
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
            Assert.AreEqual("b7da3ec6cb1d30540963ee66aa0b5d45",AssetDatabase.AssetPathToGUID(path));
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
                for (int row = 0; row < 256; row++)
                for (int i = 0; i < image.width; i++)
                {
                    int pad = row*image.width+i, edge = 256*image.width+i;
                    if (!pixels[pad].Equals(pixels[edge]) ||
                        !pixels[pixels.Length-1-pad].Equals(pixels[pixels.Length-1-edge]))
                        Assert.Fail($"Ground edge mismatch at padding row {row}, column {i}");
                }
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
            }
            finally { Object.DestroyImmediate(image); }
        }

        [Test] public void BattleLoadsOnlyTheFiveRuntimeSupplements()
        {
            const string folder = "Assets/Art/RefSupplement/";
            var garden = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Starfall.mat");
            var foliage = Resources.Load<Material>("GardenFoliage");
            var river = Resources.Load<Material>("GardenRiverProps");
            Assert.IsNotNull(foliage);
            Assert.IsNotNull(river);
            Assert.AreNotSame(foliage,river);
            var feet = Resources.Load<Material>("UnitFootRings");
            Assert.IsNotNull(feet);
            Assert.AreEqual("Starfall/UnitFootRings",feet.shader.name);
            Assert.IsFalse(ShaderUtil.ShaderHasError(feet.shader));
            Assert.AreEqual((int)UnityEngine.Rendering.RenderQueue.Transparent-10,feet.renderQueue);
            var paths = new[] { "Assets/Scenes/Main.unity", AssetDatabase.GetAssetPath(feet), AssetDatabase.GetAssetPath(foliage),
                AssetDatabase.GetAssetPath(river) };
            var expected = new[] { "WaterAlbedo_1024x1024", "WaterCausticsMask_1024x1024",
                "FoliageAtlas_2048x2048", "RiverPropsAtlas_2048x2048", "UnitFootRings_1024x1024" };
            CollectionAssert.AreEquivalent(expected.Select(n => folder+n+".png"),
                AssetDatabase.GetDependencies(paths).Where(p => p.StartsWith(folder)));
            Assert.AreEqual(expected[0],garden.GetTexture("_WaterAlbedo").name);
            Assert.AreEqual(expected[1],garden.GetTexture("_WaterCaustics").name);
            Assert.AreEqual(expected[2],foliage.mainTexture.name);
            Assert.AreEqual(expected[3],river.mainTexture.name);
            Assert.AreEqual(expected[4],feet.mainTexture.name);
            foreach (var mat in new[] { foliage, river })
            {
                Assert.AreEqual("Starfall/GardenCutout",mat.shader.name);
                Assert.IsFalse(ShaderUtil.ShaderHasError(mat.shader));
                Assert.AreEqual((int)UnityEngine.Rendering.RenderQueue.AlphaTest,mat.renderQueue);
            }
            foreach (var name in expected)
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(folder+name+".png");
                bool water = name.StartsWith("Water");
                bool mask = name == expected[1];
                Assert.AreEqual(!mask,importer.sRGBTexture,name);
                Assert.AreEqual(!water,importer.alphaIsTransparency,name);
                Assert.AreEqual(water ? TextureWrapMode.Repeat : TextureWrapMode.Clamp,importer.wrapModeU,name);
                Assert.AreEqual(importer.wrapModeU,importer.wrapModeV,name);
                Assert.IsTrue(importer.mipmapEnabled,name);
                var android = importer.GetPlatformTextureSettings("Android");
                Assert.IsTrue(android.overridden,name);
                Assert.AreEqual(1024,android.maxTextureSize,name);
                Assert.AreEqual(mask ? TextureImporterFormat.EAC_R : water ? TextureImporterFormat.ETC2_RGB4 :
                    TextureImporterFormat.ETC2_RGBA8,android.format,name);
            }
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
