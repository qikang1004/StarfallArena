using Starfall.Mobile.Core;
using UnityEngine;

namespace Starfall.Mobile.View
{
    public sealed class HeroMotion
    {
        public Transform Root { get; }
        public Vector3 BowGrip => gale?.BowGrip ?? Root.position;
        public Vector3 ArrowTip => gale?.ArrowTip ?? Root.position;
        readonly GaleRig gale;
        readonly Transform body, head, eyes, crest, leftArm, rightArm, leftFoot, rightFoot;
        readonly Renderer[] skins;
        readonly MaterialPropertyBlock flash = new MaterialPropertyBlock();
        static readonly int FlashId = Shader.PropertyToID("_Flash");
        Ability? skill;
        Vector3 aim;
        float clock, stride, running, yaw, action, duration, recoil, death, spawn, ready;
        bool dead, initialized;

        internal HeroMotion(Transform root, Transform body, Transform head, Transform eyes, Transform crest,
            Transform leftArm, Transform rightArm, Transform leftFoot, Transform rightFoot, bool red, GaleRig gale = null)
        {
            Root = root;
            this.body = body;
            this.head = head;
            this.eyes = eyes;
            this.crest = crest;
            this.leftArm = leftArm;
            this.rightArm = rightArm;
            this.leftFoot = leftFoot;
            this.rightFoot = rightFoot;
            this.gale = gale;
            skins = body.GetComponentsInChildren<Renderer>();
            clock = red ? 1.4f : 0;
            yaw = red ? 10 : -10;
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
            // Gale can shoot immediately after marking. Charging and rolling already block firing in Core.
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
                death = action = running = ready = 0;
                spawn = dead ? 0 : .4f;
            }
            if (dead && death >= 1) return false;
            if (dead) death = Mathf.Min(1,death + dt / .55f);
            if (recoil > 0)
            {
                recoil = Mathf.Max(0,recoil - dt);
                flash.SetFloat(FlashId,recoil * 3.5f);
                foreach (var skin in skins) skin.SetPropertyBlock(recoil > 0 ? flash : null);
            }
            clock += dt;
            float hurt = recoil / .16f;
            bool rolling = hero.Rolling;
            float gait = gale == null ? 1 : gale.Gait(Root.position,dt,hero.MoveSpeed);
            running = Mathf.MoveTowards(running,!dead && !rolling && movement.sqrMagnitude > .01f ? gait : 0,dt*12);
            stride += dt * (gale == null ? running : Mathf.Sqrt(running)) * (12 + hero.MoveSpeed);
            float swing = Mathf.Sin(stride) * running;
            float breath = Mathf.Sin(clock * 3.8f);
            float progress = action > 0 ? 1 - action / duration : 1;
            float pose = Mathf.SmoothStep(1,0,Mathf.InverseLerp(.24f,1,progress)) *
                Mathf.Lerp(.55f,1,Mathf.Clamp01(progress * 6));
            float cast = skill == Ability.Q ? pose : 0;
            float punch = skill == null ? pose : 0;
            bool mobileE = hero.Skill(Ability.E).Mobility;
            float dash = skill == Ability.E && mobileE ? pose : 0;
            float guard = hero.ParryTime>0 ? 1 : skill == Ability.W ? pose : 0;
            float summon = skill == Ability.R || skill == Ability.E && !mobileE ? pose : 0;
            float lift = summon * Mathf.Sin(progress * Mathf.PI);
            float leap = 0, slash = 0, hunt = 0;
            if (!dead)
                for(int i=0;i<effects.Count;i++)
                {
                    var e=effects[i];
                    if(e.Owner!=hero || e.Finished) continue;
                    switch(e.Kind)
                    {
                        case EffectKind.Quake:
                            leap=Mathf.Sin(Mathf.PI*e.Age/e.Duration);
                            break;
                        case EffectKind.Slash:
                            slash=Mathf.Sin(Mathf.PI*e.Age/.34f);
                            aim=new Vector3(hero.LastDirection.X,0,hero.LastDirection.Y);
                            break;
                        case EffectKind.Hunt:
                            hunt=e.Age/e.Duration;
                            break;
                    }
                }
            bool aimingSkill = aiming.sqrMagnitude > .01f && !dead;
            ready = Mathf.MoveTowards(ready,aimingSkill ? 1 : 0,dt*13);
            Vector3 facing = aimingSkill ? aiming.normalized : (pose > 0 || slash!=0) && aim.sqrMagnitude > .01f ? aim : movement;
            if (gale != null && hero.Charging && !aimingSkill)
            {
                var aimAt = hero.CanHit(hero.Target) ? (hero.Target.Position-hero.Position).Normalized : hero.LastDirection;
                facing = new Vector3(aimAt.X,0,aimAt.Y);
            }
            float turn = facing.sqrMagnitude > .01f ? -facing.x * 54 : Mathf.Sign(yaw)*10;
            yaw = Mathf.Lerp(yaw,turn,1-Mathf.Exp(-dt*(pose > 0 ? 30 : 16)));
            float lean = (punch * 16 + cast * 22 - guard * 6 + dash * 31 + slash * 21 + hunt * 13) * (aim.x >= 0 ? -1 : 1);
            float jump = spawn / .4f;
            float bounce = Mathf.Sin(jump * Mathf.PI);
            float squash = .02f * breath + .055f * Mathf.Abs(swing) - .15f * hurt - .15f * dash + .1f * lift - .21f*hunt;
            float scale = (1-Mathf.SmoothStep(0,1,death)) * (1-.74f*jump*jump+.2f*bounce);
            body.localScale = new Vector3(1-squash*.42f,1+squash,1-squash*.42f) * scale;
            body.localPosition = new Vector3(.045f*swing,.1f*Mathf.Abs(swing)+.45f*lift+.18f*dash+
                .34f*bounce+.52f*Mathf.Sin(death*Mathf.PI)+1.52f*leap,-.08f*cast);
            body.localRotation = Quaternion.Euler(-7*running-10*dash+12*hurt-20*hunt,yaw+31*slash,lean+5*swing+death*91);
            if (rolling)
            {
                // Roll around the waist, preserving the authoritative root and its ground shadow.
                float fraction = hero.RollProgress;
                var axis=Vector3.Cross(Vector3.up,aim);
                var roll=Quaternion.AngleAxis(360*Mathf.SmoothStep(0,1,fraction),axis);
                var waist=Vector3.up*1.1f;
                body.localPosition += waist-roll*waist+Vector3.up*(.24f*Mathf.Sin(fraction*Mathf.PI));
                body.localRotation=roll*body.localRotation;
            }
            head.localRotation = Quaternion.Euler(43+2.7f*breath+8*running-9*hurt+8*summon+9*facing.z,
                -yaw*.56f,-lean*.49f-4*swing+2*Mathf.Sin(clock*2));
            float blink = Mathf.Clamp01(Mathf.Abs(clock % 3.6f - 3.42f) / .088f);
            eyes.localScale = new Vector3(1,Mathf.Max(.08f,blink*(1-.58f*hurt)*(1-death)),1);
            crest.localRotation = Quaternion.Euler(-running*19+7*breath,0,9*breath+14*swing-lean*.65f-22*hurt);
            if (gale != null)
            {
                var direction = facing.sqrMagnitude>.001f ? facing.normalized : Vector3.right;
                gale.Pose(hero,leftArm,rightArm,direction,breath,swing,guard,lift,punch+cast,ready,progress,rolling);
            }
            else
            {
                float open = 7 + 6*breath + 54*guard + 91*summon + 19*dash+30*ready;
                float reach = 54*punch + 70*cast;
                float left = aim.x < 0 ? reach : 0;
                float right = aim.x < 0 ? 0 : reach;
                leftArm.localRotation = Quaternion.Euler(41*swing-42*dash+left,0,-open-left*.56f);
                rightArm.localRotation = Quaternion.Euler(-41*swing-42*dash+right,57*slash,open+right*.56f+39*slash);
            }
            leftFoot.localRotation = Quaternion.Euler(-44*swing-28*dash-18*lift,0,-8*guard);
            rightFoot.localRotation = Quaternion.Euler(44*swing-36*dash+25*lift,0,8*guard);
            action = Mathf.Max(0,action-dt);
            spawn = Mathf.Max(0,spawn-dt);
            return death < 1;
        }
    }
}
