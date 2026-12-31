using System.Collections;
using Starfall.Mobile.Core;
using Starfall.Mobile.UI;
using Starfall.Mobile.View;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Starfall.Mobile.Input
{
    public sealed class MatchDriver : MonoBehaviour
    {
        public Camera FollowCamera;
        public Material Garden, Strokes, UnitSprites;
        public MobileInputRouter Router;
        public MobileHud Hud;
        public VirtualJoystick Stick => Hud.Stick;
        public MatchSimulation Simulation { get; private set; }
        public AudioSource Audio { get; private set; }
        public bool Ready => Simulation != null && !Simulation.Winner.HasValue && !Simulation.Paused && Simulation.Player.IsAlive;
        public Unit Target => Simulation.Player.CanHit(selected) ? selected : Simulation.BestTarget();
        public Unit Locked => selected ?? Simulation.Player.Target;
        public Vec2 MovementAxis => GroundDirection(Stick.Value) * Stick.Value.magnitude;
        public Vec2 RenderPosition => Simulation.PredictPlayerPosition(MovementAxis);
        public Vec2 Facing => GroundDirection(Stick.LastDirection);
        Unit selected;
        BattleView view;
        BattleEffects effects;
        bool finished;
        // Consumed once by the replacement scene. An unrelated scene load starts with Starbud.
        static HeroId nextHero, nextOpponent;

        static bool loaded;
        public bool Loading { get; private set; }

        IEnumerator Start()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Loading = !loaded;
            var cover = Loading ? Hud.ShowCover() : null;
            if (cover) yield return null; // Present the painting before synchronous world creation.
            Simulation = new MatchSimulation(nextHero,nextOpponent);
            nextHero = nextOpponent = HeroId.Starbud;
            Router.Driver = this;
            Audio = GetComponent<AudioSource>();
            Audio.mute = PlayerPrefs.GetInt("starfall.mute", 0) == 1;
            Hud.Initialize(this);
            view = new BattleView(this);
            effects = new BattleEffects(transform, Strokes, Audio, Simulation, view);
            Simulation.Hit += OnHit;
            Simulation.Spell += view.Cast;
            Simulation.Spell += effects.Spell;
            Simulation.Cue += effects.Cue;
            view.Render(0);
            Hud.Refresh(0);
            if (cover)
            {
                cover.transform.SetAsLastSibling();
                yield return null;
                for (float t = 0; t < .42f; t += Time.unscaledDeltaTime)
                {
                    cover.color = new Color(1,1,1,1-Mathf.SmoothStep(0,1,t/.42f));
                    yield return null;
                }
                var texture = cover.texture;
                cover.texture = null;
                cover.gameObject.SetActive(false);
                Destroy(cover.gameObject);
                Resources.UnloadAsset(texture);
            }
            loaded = true;
            Loading = false;
        }

        void Update()
        {
            if (Loading || Simulation == null) return;
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            {
                if (Hud.ChoosingHero) Hud.BackFromHeroes();
                else if (finished) return;
                else if (Router.Pending.HasValue) Router.Cancel();
                else if (Simulation.Paused) Resume();
                else Pause();
            }
        }

        // EventSystem processes UI in Update. Sample and render afterwards so touches
        // do not wait an extra frame depending on the order of MonoBehaviour.Update.
        void LateUpdate() => Advance(Mathf.Min(.15f,Time.unscaledDeltaTime));

        public void Advance(float dt)
        {
            if (Loading || Simulation == null || finished || Simulation.Paused || dt <= 0) return;
            var axis = Stick.Value;
            var player = Simulation.Player;
            if (axis.sqrMagnitude > 0 && player.IsAlive) Simulation.Start();
            if (!player.CanHit(selected) || !player.IsAlive) selected = null;
            if (Ready && Hud.Attack.Held)
            {
                var target = Target;
                if (target != null && player.Near(target.Position, player.Range + target.Radius))
                    Simulation.Fire(player, target);
                else if (axis == Vector2.zero && player.Target == null && target != null) Simulation.Attack(target);
            }
            Simulation.Step(dt, MovementAxis);
            Router.CheckInterrupted();
            if (!player.IsAlive)
            {
                ClearInput();
                Stick.ResetFacing();
            }
            view.Render(dt);
            effects.Tick(RenderPosition, player.RecallTime, dt);
            // The normal counter throttle must not leave a dead crystal at 1% forever.
            Hud.Refresh(Simulation.Winner.HasValue ? 0 : dt);
            if (Simulation.Winner.HasValue)
            {
                finished = true;
                ClearInput();
                Hud.Result();
            }
        }

        public static Vec2 GroundDirection(Vector2 screen) =>
            new Vec2(screen.x, screen.y / Mathf.Sin(55 * Mathf.Deg2Rad)).Normalized;

        public Unit AbilityTarget(Ability ability)
        {
            var p = Simulation.Player;
            var spec = p.Skill(ability);
            if (spec.Aim == AimMode.Self) return null;
            if (spec.Aim == AimMode.Homing) return p.FindTarget(ability,p.Position);
            float range = p.SkillRange(ability);
            bool Reachable(Unit u)
            {
                if (!p.CanHit(u)) return false;
                if (p.Id == HeroId.Gale && ability == Ability.R)
                {
                    var center = p.CastLimit(ability,u.Position);
                    return u.Near(p.VolleyFocus(center), MobileHero.VolleyRadius + u.Radius*.4f);
                }
                float edge = spec.Aim == AimMode.Ground ? spec.Radius + u.Radius*.4f : 0;
                return p.Near(u.Position, range + edge);
            }
            // Target spells must respect their own eligibility (e.g. a hero-only execution).
            if (spec.Aim == AimMode.Target)
            {
                if (Reachable(selected) && p.FindTarget(ability,selected.Position,selected) == selected) return selected;
                if (Reachable(Simulation.Bot)) return Simulation.Bot;
                if (p.Id == HeroId.Dusk) return null;
            }
            if (Reachable(selected)) return selected;
            Unit best = null;
            float distance = float.MaxValue;
            int priority = int.MaxValue;
            var units = Simulation.Units;
            for (int i=0;i<units.Count;i++)
            {
                var unit=units[i];
                if (!Reachable(unit)) continue;
                // A selected target wins above. Otherwise favor a reachable enemy hero.
                int rank = unit.Kind == UnitKind.Hero ? 0 : unit.Team == Team.Neutral ? 2 : 1;
                float score = (unit.Position-p.Position).LengthSquared;
                if (rank > priority || rank == priority && score >= distance) continue;
                best = unit;
                distance = score;
                priority = rank;
            }
            return best;
        }

        internal Unit Pick(Vector2 screen) => view.Pick(screen);

        public void SelectAt(Vector2 screen)
        {
            if (!Ready) return;
            if (Router.Pending.HasValue) { Router.PickTarget(view.Pick(screen)); return; }
            selected = view.Pick(screen);
            if (selected == null) { Simulation.StopAttack(); return; }
            if (selected.Protected)
            {
                selected = null;
                Hud.Toast("先摧毁一座敌方防御塔");
                return;
            }
            Attack();
        }

        public void Attack()
        {
            if (!Ready || Simulation.Player.Rolling) return;
            if (Router.WaitingForPick) Router.Cancel();
            Simulation.Start();
            if (!Simulation.Attack(Target)) Hud.Toast("附近没有目标，点选敌人可追击");
        }

        public bool CanCast(Ability slot)
        {
            if (!Ready || Simulation.Player.Rolling || Simulation.Player.Rank(slot) == 0) return false;
            var p = Simulation.Player;
            if (p.CanPay(slot)) return true;
            if (p.IsRooted && p.RequiresMovement(slot)) Hud.Toast("禁锢中，无法位移");
            else if (p.Cooldowns[slot] > 0) Hud.Toast("技能冷却中");
            else Hud.Toast("法力不足");
            return false;
        }

        public void Cast(Ability slot, Vec2 aim, Unit target = null)
        {
            if (!CanCast(slot)) return;
            var p = Simulation.Player;
            var mode = p.Skill(slot).Aim;
            if (mode == AimMode.Target || mode == AimMode.Homing)
            {
                target = p.FindTarget(slot,aim,target);
                if (target == null) { Hud.Toast("没有可锁定的目标"); return; }
                aim = target.Position;
            }
            if (p.Blocked(slot, p.CastLimit(slot, aim)))
            {
                Hud.Toast("路径受阻，请调整落点");
                return;
            }
            bool returning = p.CanReturn && slot == Ability.E;
            Simulation.Start();
            if (Simulation.Cast(slot,aim,target))
            {
                if (p.Id == HeroId.Gale && slot == Ability.W) selected = target;
                Hud.Toast(returning ? "返回星门" : Hud.SkillName(slot), .7f);
            }
        }

        public void Recall()
        {
            if (!Ready) return;
            ClearInput();
            selected = null;
            Simulation.Start();
            Simulation.Recall();
        }

        void OnHit(CombatHit hit)
        {
            effects.Hit(hit);
            view.Impact(hit);
            var victim = hit.Victim;
            if (victim.IsAlive) return;
            if (victim == Simulation.Bot) Hud.Toast("击败"+Hud.BotName+"！", 1.8f);
            if (victim.Kind == UnitKind.Tower) Hud.Toast(victim.Team == Team.Blue ? "我方防御塔被摧毁" : "敌方防御塔已摧毁，进攻水晶！", 2);
        }

        public void ToggleSound()
        {
            Audio.mute = !Audio.mute;
            PlayerPrefs.SetInt("starfall.mute", Audio.mute ? 1 : 0);
            Hud.SoundState();
        }
        public void Pause(bool shop = false)
        {
            if (Simulation == null || finished) return;
            Simulation.Paused = true;
            ClearInput();
            view.Render(0);
            Hud.Open(shop);
        }
        public void Resume()
        {
            if (finished) return;
            Hud.Close();
            Simulation.Paused = false;
        }
        public void ChooseHero()
        {
            if (Hud.ChoosingHero) return;
            ClearInput();
            Simulation.Paused = true;
            Hud.ShowHeroes();
        }
        public void Restart() => RestartWith(Simulation.Player.Id,Simulation.Bot.Id);
        public void RestartWith(HeroId id,HeroId opponent)
        {
            ClearInput();
            finished = true;
            nextHero = id;
            nextOpponent = opponent;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
        void OnDestroy()
        {
            if (Simulation == null || effects == null) return;
            Simulation.Hit -= OnHit;
            Simulation.Spell -= view.Cast;
            Simulation.Spell -= effects.Spell;
            Simulation.Cue -= effects.Cue;
            effects.Dispose();
            view.Dispose();
        }
        void ClearInput()
        {
            Stick.Clear();
            Hud.Attack.Clear();
            Router.Cancel();
        }
        void OnApplicationFocus(bool focused) { if (!focused) Suspend(); }
        void OnApplicationPause(bool paused) { if (paused) Suspend(); }
        void Suspend()
        {
            if (Simulation == null || finished || Simulation.Paused) return;
            ClearInput();
            if (Simulation.Started) Pause();
        }
    }
}
