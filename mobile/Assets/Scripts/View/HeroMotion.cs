using Starfall.Mobile.Core;
using UnityEngine;

namespace Starfall.Mobile.View
{
    // Pose only the painting. Neither the ground contact nor the hit-test root moves with it.
    internal sealed class SpritePose
    {
        static readonly int FlashId = Shader.PropertyToID("_Flash");
        static readonly int TintId = Shader.PropertyToID("_Tint");
        readonly MaterialPropertyBlock properties = new MaterialPropertyBlock();
        readonly Renderer skin;
        readonly Color baseTint;
        readonly float artworkSign;
        readonly float initialFacing;
        float facing;
        bool tinted;
        public Transform Body { get; }

        public SpritePose(Transform body, Team team)
        {
            Body = body;
            skin = body.GetComponent<Renderer>();
            baseTint = skin.sharedMaterial.GetColor(TintId);
            initialFacing = facing = team == Team.Blue ? 1 : -1;
            artworkSign = body.localScale.x * facing;
        }

        public void Reset()
        {
            facing = initialFacing;
            Shade(0);
        }

        public void Shade(float flash, float opacity = 1, bool empowered = false)
        {
            if (flash <= 0 && opacity >= 1 && !empowered)
            {
                if (tinted) skin.SetPropertyBlock(null);
                tinted = false;
                return;
            }
            properties.SetFloat(FlashId,Mathf.Clamp01(flash));
            var tint = empowered ? new Color(1,.96f,.83f) : baseTint;
            tint.a = opacity;
            properties.SetColor(TintId,tint);
            skin.SetPropertyBlock(properties);
            tinted = true;
        }

        public void Set(Vector3 direction, Vector3 offset, float lean, float width, float height, float roll = 0)
        {
            if (Mathf.Abs(direction.x) > .01f) facing = Mathf.Sign(direction.x);
            var rotation = Quaternion.AngleAxis(-facing*(lean+roll),Vector3.forward);
            if (roll != 0)
            {
                var pivot = Vector3.up*1.03f;
                offset += pivot-rotation*pivot;
            }
            Body.localRotation = ArenaArt.CameraPlane*rotation;
            Body.localPosition = ArenaArt.CameraPlane*offset;
            Body.localScale = new Vector3(artworkSign*facing*width,height,1);
        }

        // Orthographic projection of a ground vector into the local plane of the painting.
        public static Vector3 Project(Vector3 direction) => new Vector3(direction.x,direction.z*.819152f,0);
    }

    public sealed class HeroMotion
    {
        public Transform Root { get; }
        public Vector3 BowGrip => gale?.BowGrip ?? Root.position;
        public Vector3 ArrowTip => gale?.ArrowTip ?? Root.position;
        readonly GaleRig gale;
        readonly SpritePose pose;
        Ability? skill;
        Vector3 aim, lastMove;
        float clock, stride, running, action, duration, recoil, death, spawn, moving;
        bool dead, initialized;

        internal HeroMotion(Transform root, Transform body, Team team, HeroId id)
        {
            Root = root;
            pose = new SpritePose(body,team);
            if (id == HeroId.Gale) gale = new GaleRig(body);
            clock = team == Team.Red ? 1.4f : 0;
        }

        public void Cast(Ability ability, Vector3 direction)
        {
            skill = ability;
            aim = direction.normalized;
            duration = action = ability switch
            {
                Ability.W => .45f, Ability.E => gale != null ? MobileHero.RollDuration : .32f, Ability.R => .64f, _ => .36f
            };
        }

        public void Attack(Vector3 direction)
        {
            if (gale == null && skill.HasValue && action > 0) return;
            skill = null;
            aim = direction.normalized;
            duration = action = .29f;
        }

        public void Hit() => recoil = .16f;

        public bool Animate(MobileHero hero, Vector3 movement, Vector3 aiming, float dt,
            System.Collections.Generic.IReadOnlyList<SkillEffect> effects)
        {
            if (initialized && dt <= 0) return death < 1;
            initialized = true;
            bool fallen = !hero.IsAlive;
            if (dead != fallen)
            {
                dead = fallen;
                death = action = running = moving = recoil = stride = 0;
                aim = lastMove = Vector3.zero;
                skill = null;
                spawn = dead ? 0 : .4f;
                pose.Reset();
            }
            if (dead)
            {
                if (death >= 1) return false;
                death = Mathf.Min(1,death + dt/.55f);
                float remaining = Mathf.SmoothStep(1,0,death);
                pose.Set(Vector3.zero,Vector3.up*(.22f*Mathf.Sin(death*Mathf.PI)),death*28,remaining,remaining);
                pose.Shade(0,remaining);
                return death < 1;
            }
            clock += dt;
            // A 30 Hz opponent can be stationary between two rendered steps.
            if (movement.sqrMagnitude > .01f)
            {
                moving = .04f;
                lastMove = movement;
            }
            else moving = Mathf.Max(0,moving-dt);
            running = Mathf.MoveTowards(running,moving > 0 && !hero.Rolling ? 1 : 0,dt*12);
            stride += dt*running*(10+hero.MoveSpeed);
            float step = Mathf.Abs(Mathf.Sin(stride))*running;
            float breath = (.015f+.015f*Mathf.Sin(clock*3.8f))*(1-running);
            float progress = action > 0 ? 1-action/duration : 1;
            float strike = Mathf.SmoothStep(1,0,Mathf.InverseLerp(.18f,1,progress)) *
                Mathf.Lerp(.55f,1,Mathf.Clamp01(progress*6));
            float lift = 0, crouch = 0;
            for (int i=0;i<effects.Count;i++)
            {
                var e = effects[i];
                if (e.Owner != hero || e.Finished) continue;
                switch (e.Kind)
                {
                    case EffectKind.Quake: lift = 1.52f*Mathf.Sin(Mathf.PI*e.Age/e.Duration); break;
                    case EffectKind.Hunt: crouch = .21f*e.Age/e.Duration; break;
                    case EffectKind.Slash:
                        aim = new Vector3(hero.LastDirection.X,0,hero.LastDirection.Y);
                        strike = Mathf.Max(strike,Mathf.Sin(Mathf.PI*e.Age/.34f));
                        break;
                }
            }
            var facing = strike > 0 && aim.sqrMagnitude > .01f ? aim : running > 0 ? lastMove : Vector3.zero;
            if (aiming.sqrMagnitude > .01f) facing = aiming.normalized;
            else if (hero.Charging)
            {
                var target = hero.CanHit(hero.Target) ? (hero.Target.Position-hero.Position).Normalized : hero.LastDirection;
                facing = new Vector3(target.X,0,target.Y);
            }
            recoil = Mathf.Max(0,recoil-dt);
            float hurt = recoil/.16f;
            float draw = hero.Charging ? hero.Charge : 0;
            float jump = spawn/.4f, bounce = Mathf.Sin(jump*Mathf.PI);
            float scale = (1-.74f*jump*jump+.2f*bounce)*(1+.065f*strike);
            float stretch = breath + step*.035f - hurt*.12f - crouch - draw*.05f
                + .055f*strike*Mathf.Sin(progress*2*Mathf.PI);
            float lean = (4+step*2)*running + 5*strike - 5*hurt - 4*draw;
            var offset = SpritePose.Project(aim)*(.215f*strike);
            offset.y += .085f*step + lift + .29f*bounce;
            float roll = 0;
            if (hero.Rolling)
            {
                roll = 360*Mathf.SmoothStep(0,1,hero.RollProgress);
                offset.y += .24f*Mathf.Sin(hero.RollProgress*Mathf.PI);
            }
            pose.Set(facing,offset,lean,scale*(1-stretch*.42f),scale*(1+stretch),roll);
            pose.Shade(.83f*hurt,empowered:gale != null && (hero.DoubleShotTime > 0 || hero.Energy >= hero.MaxEnergy));
            gale?.Pose(facing,draw);
            action = Mathf.Max(0,action-dt);
            spawn = Mathf.Max(0,spawn-dt);
            return true;
        }
    }
}
