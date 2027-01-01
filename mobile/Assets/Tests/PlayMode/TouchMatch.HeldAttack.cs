using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Starfall.Mobile.Core;
using UnityEngine;
using UnityEngine.TestTools;

namespace Starfall.Mobile.Tests
{
    public partial class TouchMatch
    {
        [UnityTest] public IEnumerator HeldAttackKeepsTheSameTicksWhileMoving()
        {
            // Each block is 0.1 seconds, exactly three simulation ticks. The uneven
            // schedule deliberately crosses two ticks in a single render frame.
            float[][] schedules = {
                Enumerable.Repeat(1f/30,3).ToArray(), Enumerable.Repeat(1f/60,6).ToArray(),
                Enumerable.Repeat(1f/120,12).ToArray(), new[] { 1f/60,1f/60,1f/15 }
            };
            foreach (var hero in new[] { HeroId.Starbud, HeroId.Gale })
            foreach (bool moving in new[] { true, false })
            {
                List<string> expected = null;
                float[] state = null;
                foreach (var schedule in schedules)
                {
                    game.RestartWith(hero,HeroId.Starbud);
                    yield return Reloaded(hero);
                    game.enabled = false;
                    var match = game.Simulation;
                    var player = match.Player;
                    var bot = match.Bot;
                    var ids = new Dictionary<Unit,int>();
                    var hits = new List<(int Tick, int Victim, float Damage, float Absorbed)>();
                    match.Hit += hit => {
                        if (hit.Attacker != player || hit.Source != DamageSource.Attack) return;
                        foreach (var unit in match.Units)
                            if (!ids.ContainsKey(unit)) ids.Add(unit,ids.Count);
                        hits.Add((Mathf.RoundToInt(match.Time*30),ids[hit.Victim],hit.Damage,hit.Absorbed));
                    };
                    var move = Touch("Move",51);
                    var origin = move.position;
                    var press = Touch("Attack",52);
                    game.Stick.OnPointerDown(move);
                    game.Hud.Attack.OnPointerDown(press);
                    for (int block=0;block<48;block++)
                    {
                        float dx = !moving ? 0 : block < 8 ? 1 : block < 21 ? -1 : block < 34 ? 1 : 0;
                        move.position = origin + Vector2.right*(80*dx*game.Hud.Scale);
                        game.Stick.OnDrag(move);
                        foreach (float dt in schedule) game.Advance(dt);
                    }
                    game.Hud.Attack.OnPointerUp(press);
                    game.Stick.OnPointerUp(move);
                    Assert.IsFalse(game.Hud.Attack.Held);
                    Assert.AreEqual(4.8f,match.Time,.0001f);
                    Assert.GreaterOrEqual(hits.Count,3);
                    var result = new[] { player.Hp,bot.Hp,player.Position.X,player.Position.Y,bot.Position.X,bot.Position.Y };
                    var hitOrder = hits.Select(hit => $"{hit.Tick}@{hit.Victim}").ToList();
                    Debug.Log($"Held trace {hero} moving={moving} frame times={string.Join(",",schedule)} {string.Join(",",hitOrder)}");
                    if (expected == null)
                    {
                        expected = hitOrder;
                        state = result.Concat(hits.SelectMany(hit => new[] { hit.Damage,hit.Absorbed })).ToArray();
                    }
                    else
                    {
                        CollectionAssert.AreEqual(expected,hitOrder,hero+" attack ticks and victims");
                        var actual = result.Concat(hits.SelectMany(hit => new[] { hit.Damage,hit.Absorbed })).ToArray();
                        for (int i=0;i<actual.Length;i++) Assert.AreEqual(state[i],actual[i],.0001f);
                    }
                }
            }
        }

        [UnityTest] public IEnumerator MovingAttackTapSurvivesReleaseBeforeTheNextTick()
        {
            game.enabled = false;
            var match = game.Simulation;
            MoveHeldAttackHero(match.Player,new Vec2(0,3));
            MoveHeldAttackHero(match.Bot,new Vec2(1,3));
            var movement = Touch("Move",54);
            game.Stick.OnPointerDown(movement);
            movement.position += Vector2.up*24*game.Hud.Scale;
            game.Stick.OnDrag(movement);
            Assert.Greater(game.Stick.Value.y,0);
            int hits = 0;
            match.Hit += hit =>
            {
                if (hit.Attacker != match.Player || hit.Source != DamageSource.Attack) return;
                Assert.AreSame(match.Bot,hit.Victim);
                hits++;
            };

            var attack = game.Hud.Attack;
            var press = Touch("Attack",55);
            attack.OnPointerDown(press);
            game.Advance(1f/120);
            Assert.Zero(match.Time,"Press and release must happen within a single simulation tick");
            Assert.Zero(hits,"The attack cannot resolve before the next simulation tick");
            attack.OnPointerUp(press);
            Assert.IsFalse(attack.Held);
            game.Advance(1f/120);
            game.Advance(1f/60);
            Assert.AreEqual(1,hits,"A brief tap must fire once even while moving");

            attack.OnPointerDown(press);
            attack.OnPointerUp(press);
            game.Advance(1);
            Assert.AreEqual(1,hits,"A tap during cooldown must not fire on a later tick");

            attack.OnPointerDown(press);
            attack.OnPointerUp(press);
            game.Advance(1f/120);
            game.Pause();
            game.Resume();
            game.Advance(1f/30);
            Assert.AreEqual(1,hits,"Pause must clear a tap that has not reached the simulation");
            game.Stick.OnPointerUp(movement);
            yield return null;
        }

        static void MoveHeldAttackHero(MobileHero hero,Vec2 destination)
        {
            var delta = destination - hero.Position;
            hero.Move(delta.Normalized,delta.Length/hero.Speed);
        }

        [UnityTest] public IEnumerator HeldAttackWaitsForChargeAndRollBeforeGalesDoubleShot()
        {
            game.RestartWith(HeroId.Gale,HeroId.Starbud);
            yield return Reloaded(HeroId.Gale);
            game.enabled = false;
            var match = game.Simulation;
            var hero = match.Player;
            MoveHeldAttackHero(hero,new Vec2(0,3));
            MoveHeldAttackHero(match.Bot,new Vec2(2,3));
            int main = 0, second = 0;
            match.Cue += cue => {
                if (cue.Owner != hero) return;
                if (cue.Kind == EffectKind.WindShot || cue.Kind == EffectKind.Gust) main++;
                if (cue.Kind == EffectKind.Shot) second++;
            };
            match.Start();
            Assert.IsTrue(hero.BeginCharge());
            var press = Touch("Attack",56);
            game.Hud.Attack.OnPointerDown(press);
            game.Advance(.2f);
            Assert.IsTrue(hero.Charging);
            Assert.Zero(main);
            hero.CancelCharge();
            game.Cast(Ability.E,new Vec2(3,3));
            game.Advance(.2f);
            Assert.IsTrue(hero.Rolling);
            Assert.Zero(main);
            game.Advance(.2f);
            Assert.IsFalse(hero.Rolling);
            Assert.AreEqual(1,main);
            Assert.Zero(second);
            game.Hud.Attack.OnPointerUp(press);
            game.Advance(.2f);
            Assert.AreEqual(1,main);
            Assert.AreEqual(1,second);
        }

        [UnityTest] public IEnumerator HeldAttackReleasesOnInterruptions()
        {
            game.enabled = false;
            var attack = game.Hud.Attack;
            var finger = Touch("Attack",53);
            attack.OnPointerDown(finger);
            Assert.IsTrue(attack.Held);
            game.Pause();
            Assert.IsFalse(attack.Held);
            game.Resume();
            attack.OnPointerDown(finger);
            game.SendMessage("OnApplicationFocus",false);
            Assert.IsFalse(attack.Held);
            game.Resume();
            attack.OnPointerDown(finger);
            game.Simulation.Player.TakeDamage(99999);
            game.Advance(1f/30);
            Assert.IsFalse(attack.Held);
            game.Advance(7);
            Assert.IsTrue(game.Simulation.Player.IsAlive);
            Assert.IsFalse(attack.Held);
            attack.OnPointerDown(finger);
            game.Restart();
            yield return Reloaded(HeroId.Starbud);
            Assert.IsFalse(game.Hud.Attack.Held);
        }
    }
}
