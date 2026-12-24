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
        public Material Garden, Strokes;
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

        void Start()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Simulation = new MatchSimulation();
            Router.Driver = this;
            Audio = GetComponent<AudioSource>();
            Audio.mute = PlayerPrefs.GetInt("starfall.mute", 0) == 1;
            Hud.Initialize(this);
            view = new BattleView(this);
            effects = new BattleEffects(transform, Strokes, Audio);
            Simulation.Hit += OnHit;
            Simulation.Spell += effects.Spell;
            view.Render(0);
            Hud.Refresh(0);
        }

        void Update()
        {
            if (Simulation == null || finished) return;
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            {
                if (Router.Pending.HasValue) Router.Cancel();
                else if (Simulation.Paused) Resume();
                else Pause();
            }
        }

        // EventSystem processes UI in Update. Sample and render afterwards so touches
        // do not wait an extra frame depending on the order of MonoBehaviour.Update.
        void LateUpdate()
        {
            if (Simulation == null || finished) return;
            if (Simulation.Paused) return;
            float dt = Mathf.Min(.15f, Time.unscaledDeltaTime);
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
            if (!player.IsAlive) ClearInput();
            effects.Tick(player.Position, dt);
            view.Render(dt);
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
            float range = MobileHero.RangeFor(ability);
            if (p.CanHit(selected) && p.Near(selected.Position, range + selected.Radius)) return selected;
            Unit best = null;
            float distance = float.MaxValue;
            foreach (var unit in Simulation.Units)
            {
                if (!p.CanHit(unit) || !p.Near(unit.Position, range + unit.Radius)) continue;
                // A selected target wins above. Otherwise favor a reachable enemy hero.
                float score = (unit.Position-p.Position).LengthSquared;
                if (unit.Kind == UnitKind.Hero) score -= (range+2)*(range+2);
                if (score >= distance) continue;
                best = unit;
                distance = score;
            }
            return best;
        }

        public void SelectAt(Vector2 screen)
        {
            if (!Ready || Router.Pending.HasValue) return;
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
            if (!Ready) return;
            Simulation.Start();
            if (!Simulation.Attack(Target)) Hud.Toast("附近没有目标，点选敌人可追击");
        }

        public bool CanCast(Ability slot)
        {
            if (!Ready || Simulation.Player.Rank(slot) == 0) return false;
            var p = Simulation.Player;
            if (p.Cooldowns[slot] > 0) Hud.Toast("技能冷却中");
            else if (p.Mp < MobileHero.CostFor(slot)) Hud.Toast("法力不足");
            else return true;
            return false;
        }

        public void Cast(Ability slot, Vec2 aim)
        {
            if (!CanCast(slot)) return;
            Simulation.Start();
            if (Simulation.Cast(slot, aim)) Hud.Toast(MobileHud.Abilities[(int)slot], .7f);
        }

        public void Recall()
        {
            if (!Ready) return;
            ClearInput();
            selected = null;
            Simulation.Start();
            Simulation.Recall();
        }

        void OnHit(Unit attacker, Unit victim, float damage)
        {
            effects.Hit(attacker, victim, damage);
            view.Impact(attacker, victim, damage);
            if (victim.IsAlive) return;
            if (victim == Simulation.Bot) Hud.Toast("击败焰角！", 1.8f);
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
        public void Restart() => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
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
