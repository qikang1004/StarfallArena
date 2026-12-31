using Starfall.Mobile.Core;
using UnityEngine;

namespace Starfall.Mobile.View
{
    // Pose only the painting. Neither the ground contact nor the hit-test root moves with it.
    internal sealed class SpritePose
    {
        const float Boundary = .42f, Hysteresis = .08f;
        internal const int RunFrameCount = 6;
        static readonly int FlashId = Shader.PropertyToID("_Flash");
        static readonly int TintId = Shader.PropertyToID("_Tint");
        readonly MaterialPropertyBlock properties = new MaterialPropertyBlock();
        readonly Renderer skin;
        readonly MeshFilter filter;
        readonly SpriteFrame[] frames, runFrames;
        readonly Color baseTint;
        readonly float initialFacing;
        float facing;
        int selectedFrame;
        bool tinted, hasDirection;
        public Transform Body { get; }
        public SpriteView View { get; private set; }
        public bool CanRun => runFrames != null;

        public SpritePose(Transform body, Team team, SpriteFrame[] frames, SpriteFrame[] runFrames)
        {
            Body = body;
            this.frames = frames;
            this.runFrames = runFrames;
            skin = body.GetComponent<Renderer>();
            filter = body.GetComponent<MeshFilter>();
            baseTint = skin.sharedMaterial.GetColor(TintId);
            initialFacing = facing = team == Team.Blue ? 1 : -1;
            if (frames.Length > 1) Body.localScale = new Vector3(frames[0].ArtworkSign*facing,1,1);
        }

        public void Reset()
        {
            facing = initialFacing;
            hasDirection = false;
            View = SpriteView.Front;
            Set(Vector3.zero,Vector3.zero,0,1,1);
            Shade(0);
        }

        SpriteFrame Select(int runFrame)
        {
            int view = (int)View;
            int runIndex = runFrame >= 0 ? view*RunFrameCount+runFrame : -1;
            int key = runIndex < 0 ? view : frames.Length+runIndex;
            var frame = runIndex < 0 ? frames[view] : runFrames[runIndex];
            if (key != selectedFrame)
            {
                selectedFrame = key;
                skin.sharedMaterial = frame.Surface;
                if (filter.sharedMesh != frame.Mesh) filter.sharedMesh = frame.Mesh;
            }
            return frame;
        }

        void Face(Vector3 direction)
        {
            if (frames.Length == 1) return;
            float length = Mathf.Sqrt(direction.x*direction.x + direction.z*direction.z);
            if (length < .001f) return;
            float z = direction.z/length;
            // Keep the last horizontal sign around vertical, even when the stick drifts across zero.
            if (Mathf.Abs(direction.x) > length*Hysteresis) facing = Mathf.Sign(direction.x);
            // First heading uses the nominal cut. After that, leave Side at .50 and return at .34.
            var diagonal = z > 0 ? SpriteView.Back : SpriteView.Front;
            float cut = Boundary;
            if (hasDirection && View == SpriteView.Side) cut += Hysteresis;
            else if (hasDirection && View == diagonal) cut -= Hysteresis;
            hasDirection = true;
            View = Mathf.Abs(z) > cut ? diagonal : SpriteView.Side;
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

        public void Set(Vector3 direction, Vector3 offset, float lean, float width, float height,
            float roll = 0, int runFrame = -1)
        {
            Face(direction);
            var frame = Select(runFrame);
            var rotation = Quaternion.AngleAxis(-facing*(lean+roll),Vector3.forward);
            if (roll != 0)
            {
                var pivot = Vector3.up*1.03f;
                offset += pivot-rotation*pivot;
            }
            Body.localRotation = ArenaArt.CameraPlane*rotation;
            Body.localPosition = ArenaArt.CameraPlane*offset;
            Body.localScale = new Vector3(frame.ArtworkSign*facing*width,height,1);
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
        Vector3 aim;
        float clock, stride, running, action, duration, recoil, death, spawn, moving, runDistance;
        bool dead, initialized;

        internal HeroMotion(Transform root, SpritePose pose, Team team, HeroId id)
        {
            Root = root;
            this.pose = pose;
            if (id == HeroId.Gale) gale = new GaleRig(pose);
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
            System.Collections.Generic.IReadOnlyList<SkillEffect> effects, float distance = -1)
        {
            if (initialized && dt <= 0) return death < 1;
            initialized = true;
            bool fallen = !hero.IsAlive;
            if (dead != fallen)
            {
                dead = fallen;
                death = action = running = moving = recoil = stride = runDistance = 0;
                aim = Vector3.zero;
                skill = null;
                spawn = dead ? 0 : .4f;
                if (!dead) pose.Reset();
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
            if (movement.sqrMagnitude > .01f) moving = .04f;
            else moving = Mathf.Max(0,moving-dt);
            running = Mathf.MoveTowards(running,moving > 0 && !hero.Rolling ? 1 : 0,dt*12);
            bool paintedRun = pose.CanRun && running > .23f && !hero.Rolling && !hero.Charging;
            int runFrame = -1;
            if (paintedRun)
            {
                const float frameDistance = .34f;
                float travel = distance >= 0 ? distance : movement.magnitude*hero.MoveSpeed*dt;
                runDistance = (runDistance+travel)%(frameDistance*SpritePose.RunFrameCount);
                runFrame = (int)(runDistance/frameDistance);
                // The painted stance already supplies the change in height during each step.
            }
            else if (running <= .23f) runDistance = 0;
            // Charging uses the idle bow grip. Keep the procedural stride under that pose.
            float strideWeight = paintedRun ? 0 : running;
            stride += dt*strideWeight*(10+hero.MoveSpeed);
            float step = Mathf.Abs(Mathf.Sin(stride))*strideWeight;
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
            // The stride can ease out after stopping. Only a fresh movement may override the last aim.
            var facing = strike > 0 && aim.sqrMagnitude > .01f ? aim : movement;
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
            float lean = (4+step*2)*strideWeight + 5*strike - 5*hurt - 4*draw;
            var offset = SpritePose.Project(aim)*(.215f*strike);
            offset.y += .085f*step + lift + .29f*bounce;
            float roll = 0;
            if (hero.Rolling)
            {
                roll = 360*Mathf.SmoothStep(0,1,hero.RollProgress);
                offset.y += .24f*Mathf.Sin(hero.RollProgress*Mathf.PI);
            }
            pose.Set(facing,offset,lean,scale*(1-stretch*.42f),scale*(1+stretch),roll,runFrame);
            pose.Shade(.83f*hurt,empowered:gale != null && (hero.DoubleShotTime > 0 || hero.Energy >= hero.MaxEnergy));
            gale?.Pose(facing,draw);
            action = Mathf.Max(0,action-dt);
            spawn = Mathf.Max(0,spawn-dt);
            return true;
        }
    }
}
