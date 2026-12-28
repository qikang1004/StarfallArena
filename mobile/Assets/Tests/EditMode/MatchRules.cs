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
