using Starfall.Mobile.Core;
using UnityEngine;
using static Starfall.Mobile.View.SpellMesh;

namespace Starfall.Mobile.View
{
    public sealed partial class BattleEffects
    {
        enum Sound { Tap, Strike, Death, Bolt, Ward, Dash, Storm, Pulse, Block, Passive, Bow, Gust, FullDraw, Windstorm }
        enum Painting { Projectile, Trail, Burst, Fragments }
        struct Effect
        {
            public Sound cue;
            public EffectKind kind;
            public MobileHero caster;
            public bool windHit;
            public Vector3 start, end;
            public Color color, shade;
            public float age, life, size;
        }

        const int SpellSlots = 24, HitSlots = 24;
        static readonly Color Gold = new Color(1,.78f,.09f);
        static readonly Color Lemon = new Color(1,1,.72f);
        static readonly Color Amber = new Color(1,.38f,.035f);
        static readonly Vector3 Foreground = Front*1.65f;
        readonly Effect[] effects = new Effect[SpellSlots+HitSlots];
        readonly SpellMesh mesh;
        readonly AudioSource source;
        readonly MatchSimulation simulation;
        readonly BattleView view;
        static AudioClip[] sounds;
        readonly float[] cooldown = new float[(int)Sound.Windstorm+1];
        int spellSlot, hitSlot;
        Vec2 listener;

        public BattleEffects(Transform parent, Material transparent, AudioSource source, MatchSimulation simulation, BattleView view)
        {
            this.simulation=simulation;
            this.view=view;
            this.source = source;
            mesh = new SpellMesh(parent,transparent,view.GroundStrokes);
            if (source && (sounds == null || !sounds[0]))
                sounds = new[] { Tone("Tap",280,112,.09f), Tone("Strike",710,265,.13f),
                    Tone("Death",442,82,.46f), Tone("Bolt",650,1480,.22f),
                    Tone("Ward",523,784,.48f), Tone("Dash",220,865,.18f),
                    Tone("Storm",330,990,.56f), Tone("Pulse",285,61,.28f),
                    Tone("Block",1070,820,.12f), Tone("Passive",880,1760,.26f),
                    Tone("Bow",1280,384,.14f), Tone("Gust",416,2180,.31f),
                    Tone("Full draw",1120,1740,.23f), Tone("Windstorm",680,86,.49f) };
        }

        public void Dispose() => mesh.Dispose();

        static Vector3 At(Vec2 point, float height) => new Vector3(point.X,height,point.Y);
        static Vector3 Center(Unit unit) => At(unit.Position,unit.Kind == UnitKind.Minion ? .64f :
            unit.Structure ? 2.2f : 1.1f);
        static Color Tint(Team team) => team == Team.Blue ? new Color(.13f,.93f,1) :
            team == Team.Red ? new Color(1,.33f,.15f) : new Color(.84f,.52f,1);
        static Color Shade(Team team) => team == Team.Blue ? new Color(.12f,.25f,.94f) :
            team == Team.Red ? new Color(.86f,.035f,.21f) : new Color(.5f,.18f,.8f);

        static (Color light, Color dark) Palette(MobileHero caster) => caster.Id switch
        {
            HeroId.Ember => (new Color32(255,125,50,255), new Color32(187,31,58,255)),
            HeroId.Tide => (new Color32(64,216,255,255), new Color32(32,78,197,255)),
            HeroId.Gale => (new Color32(72,229,172,255), new Color32(13,99,95,255)),
            HeroId.Moss => (new Color32(186,216,91,255), new Color32(58,94,46,255)),
            HeroId.Dusk => (new Color32(171,132,255,255), new Color32(85,27,149,255)),
            _ => (Tint(caster.Team), Shade(caster.Team))
        };

        public void Hit(CombatHit hit)
        {
            var attacker = hit.Attacker;
            var victim = hit.Victim;
            bool small = attacker.Kind == UnitKind.Minion || attacker.Kind == UnitKind.Monster;
            if (small && victim.IsAlive && (victim.Position-listener).LengthSquared > 225) return;
            bool passive = hit.Source == DamageSource.Passive;
            bool bolt = hit.Source == DamageSource.Bolt;
            bool attack = hit.Source == DamageSource.Attack;
            bool arrow = attack && attacker is MobileHero archer && archer.Id == HeroId.Gale;
            Sound cue = !victim.IsAlive ? Sound.Death : passive ? Sound.Passive : small ? Sound.Tap : Sound.Strike;
            Vector3 end = Center(victim);
            float size = !victim.IsAlive ? victim.Kind == UnitKind.Minion ? .72f : 1.55f :
                hit.Damage == 0 ? .07f : bolt || passive ? 1.06f : Mathf.Clamp(.29f+hit.Damage*.002f,.29f,.72f);
            var (light,dark) = (!attack || arrow) && attacker is MobileHero hero && hero.Id != HeroId.Starbud
                ? Palette(hero) : (passive ? Gold : Tint(attacker.Team), passive ? Amber : Shade(attacker.Team));
            effects[SpellSlots+hitSlot] = new Effect {
                cue = cue, start = attack && !arrow || passive ? Center(attacker) : end, end = end,
                caster = attacker as MobileHero,
                windHit = hit.Damage>0 && victim.IsAlive && attacker is MobileHero wind && wind.Id==HeroId.Gale,
                color = light, shade = dark,
                life = !victim.IsAlive ? .56f : bolt || passive ? .34f : .23f, size = size };
            hitSlot = (hitSlot+1)%HitSlots;
            if (attack && !arrow || bolt || passive || !victim.IsAlive)
                Play(cue,victim.Position,victim.IsAlive ? small : victim.Kind == UnitKind.Minion);
        }

        public void Spell(Unit caster, Ability ability, Vec2 endpoint)
        {
            var hero=(MobileHero)caster;
            var sound=hero.Skill(ability).Mobility ? Sound.Dash : ability==Ability.R ? Sound.Storm :
                ability==Ability.W ? Sound.Ward : Sound.Bolt;
            Play(sound,hero.Position);
        }

        // These are short impact trails, never authoritative projectiles, timers or target records.
        public void Cue(SkillCue cue)
        {
            // One bow release may be parried or land twice. Only the launch starts the pose.
            if (cue.Kind == EffectKind.WindShot || cue.Kind == EffectKind.Gust)
                view.MotionOf(cue.Owner).Attack(At(cue.End-cue.Start,0));
            // A second arrow can be parried. Only CombatHit confirms an impact.
            if (cue.Kind == EffectKind.Shot)
            {
                Play(Sound.Bow,cue.Start);
                return;
            }
            var colors = Palette(cue.Owner);
            float height = cue.Kind switch
            {
                EffectKind.Slash => .54f,
                EffectKind.Detonate or EffectKind.Quake or EffectKind.Root or EffectKind.Volley or EffectKind.Windstorm => .14f,
                EffectKind.Roll => .35f,
                _ => 1.1f
            };
            effects[spellSlot] = new Effect {
                kind=cue.Kind==EffectKind.Detonate && cue.Owner.Id==HeroId.Dusk ? EffectKind.Hunt : cue.Kind,
                caster=cue.Owner, start=At(cue.Start,height),
                end=cue.Owner.Id==HeroId.Gale && cue.Target!=null ? Center(cue.Target) : At(cue.End,height),
                color=colors.light, shade=colors.dark, size=cue.Radius,
                life=cue.Kind switch {
                    EffectKind.Slash => .29f, EffectKind.Bounce => .23f,
                    EffectKind.Heal => .55f, EffectKind.WindShot => .18f,
                    EffectKind.Gust or EffectKind.FullDraw or EffectKind.Roll => .26f,
                    EffectKind.Volley => .21f, EffectKind.Windstorm => .61f, _ => .38f }
            };
            spellSlot=(spellSlot+1)%SpellSlots;
            switch(cue.Kind)
            {
                case EffectKind.WindShot: Play(Sound.Bow,cue.Start); break;
                case EffectKind.Gust: Play(Sound.Gust,cue.Start); break;
                case EffectKind.FullDraw: Play(Sound.FullDraw,cue.Start); break;
                case EffectKind.Windstorm: Play(Sound.Windstorm,cue.End); break;
                case EffectKind.Counter: Play(Sound.Block,cue.Start); break;
                case EffectKind.Heal: Play(Sound.Ward,cue.End,true); break;
                case EffectKind.Detonate:
                case EffectKind.Quake:
                case EffectKind.Volley: Play(Sound.Pulse,cue.End); break;
                case EffectKind.Slash: Play(Sound.Strike,cue.Start); break;
            }
        }

        public void Tick(Vec2 playerPosition, float recallTime, float dt)
        {
            listener = playerPosition;
            if (dt <= 0) return;
            for (int index = 0; index < cooldown.Length; index++) cooldown[index] = Mathf.Max(0,cooldown[index]-dt);
            LiveFields();
            for (int index = 0; index < effects.Length; index++)
            {
                ref Effect effect = ref effects[index];
                if (effect.life == 0) continue;
                if (effect.age >= effect.life)
                {
                    effect = default;
                    continue;
                }
                float progress = effect.age/effect.life;
                if (index >= SpellSlots)
                {
                    if (effect.windHit) WindHit(effect,progress);
                    else Impact(effect,progress);
                    if (effect.caster != null && effect.size >= .1f) PaintedHit(effect,progress);
                }
                else
                {
                    // Capture the posed bow once. Later movement must not drag a resolved shot.
                    if (effect.age==0 && (effect.kind==EffectKind.WindShot || effect.kind==EffectKind.Gust))
                        effect.start=view.MotionOf(effect.caster).BowGrip;
                    DrawCue(effect,progress);
                }
                effect.age += dt;
            }
            if (recallTime > 0) Recall(recallTime);
            mesh.Draw();
        }

        void DrawCue(Effect effect,float progress)
        {
            float remaining=1-progress;
            switch(effect.kind)
            {
                case EffectKind.Blink:
                case EffectKind.Pursuit:
                case EffectKind.Swap:
                    Dash(effect,progress);
                    break;
                case EffectKind.WindShot:
                case EffectKind.Gust:
                    ShotTrail(effect,progress);
                    break;
                case EffectKind.FullDraw:
                    if(effect.caster.Charging && effect.caster.Charge>=1)
                        FullDraw(view.MotionOf(effect.caster).ArrowTip+Foreground,progress);
                    break;
                case EffectKind.Roll:
                    WindTrail(effect.start,effect.end,remaining);
                    PaintedTrail(effect.caster, effect.start, effect.end, .68f, remaining);
                    break;
                case EffectKind.Bounce:
                    Bolt(effect,progress);
                    break;
                case EffectKind.Counter:
                    Comet(effect.start,effect.end,.58f*remaining,Fade(Gold,remaining),effect.shade);
                    PaintedTrail(effect.caster, effect.start, effect.end, .45f, remaining);
                    Sparks(effect.start+Foreground,1.86f,progress,12,Gold);
                    Sparks(effect.end+Foreground,1.12f,progress,7,effect.color);
                    break;
                case EffectKind.Parry:
                    mesh.Band(effect.start+Foreground,1.2f,1.25f+progress*.42f,Fade(Gold,remaining),Fade(Lemon,0));
                    Paint(effect.caster, Painting.Burst, effect.start+Foreground, Vector3.right, .96f, .96f, .65f*remaining);
                    break;
                case EffectKind.Heal:
                    Cross(effect.end+Foreground+ScreenUp*progress,.25f+.1f*remaining,Fade(Mint,remaining));
                    break;
                case EffectKind.Slash:
                    Slash(effect,progress);
                    break;
                case EffectKind.Volley:
                case EffectKind.Windstorm:
                    RainImpact(effect,progress);
                    break;
                case EffectKind.Hunt:
                    Dash(effect,progress);
                    PaintedBurst(effect.caster, effect.end+Foreground, 1.2f, progress);
                    for(int side=-1;side<=1;side+=2)
                    {
                        var d=(ScreenUp+Vector3.right*side)*remaining;
                        mesh.Ribbon(effect.end+Foreground-d,effect.end+Foreground+d,.19f*remaining,Fade(Lemon,remaining));
                    }
                    break;
                default:
                    Shockwave(effect,progress);
                    break;
            }
        }

        static int BrushRow(MobileHero hero)
        {
            // Order matches HEROES in bake_gemini_v2.py. Red Starbud is Flamehorn.
            return hero.Id switch
            {
                HeroId.Starbud => hero.Team == Team.Red ? 1 : 0,
                HeroId.Ember => 2,
                HeroId.Gale => 3,
                HeroId.Tide => 4,
                HeroId.Moss => 5,
                HeroId.Dusk => 6,
                _ => 0
            };
        }

        void Paint(MobileHero hero, Painting painting, Vector3 center, Vector3 direction,
            float halfLength, float halfWidth, float opacity)
        {
            var along = Vector3.ProjectOnPlane(direction,Front).normalized;
            if (along == Vector3.zero) along = Vector3.right;
            var across = Vector3.Cross(along,Front);
            mesh.PaintedStamp(BrushRow(hero)*4+(int)painting,center,
                along*halfLength,across*halfWidth,Fade(Color.white,opacity));
        }

        void PaintedTrail(MobileHero hero, Vector3 tail, Vector3 head, float width, float opacity)
        {
            var path = Vector3.ProjectOnPlane(head-tail,Front);
            float length = path.magnitude;
            if (length < .05f) return;
            float extent = Mathf.Min(length*.7f,3.4f);
            Paint(hero,Painting.Trail,head-path/length*(extent*.59f)+Front*.16f,path,
                extent,width,opacity);
        }

        void PaintedBurst(MobileHero hero, Vector3 center, float size, float progress)
        {
            float fade = 1-progress;
            float swell = size*(.78f+.36f*progress);
            Paint(hero,Painting.Burst,center,Vector3.right,swell,swell,.91f*fade*fade);
            float spread = size*(.63f+.92f*progress);
            Paint(hero,Painting.Fragments,center+ScreenUp*(size*progress*.31f),
                Direction(ScreenUp,progress*.7f),spread,spread,fade*Mathf.Min(1,progress*7+.22f));
        }

        void PaintedHit(Effect effect,float progress)
        {
            var center = effect.end+Foreground;
            if (effect.start != effect.end && effect.age < .15f)
            {
                float travel = effect.age/.15f;
                var tail = Vector3.Lerp(effect.start,effect.end,travel*travel)+Foreground;
                PaintedTrail(effect.caster,tail,center,.36f,1-travel);
                var path = effect.end-effect.start;
                float size = .72f*(1-.47f*travel);
                Paint(effect.caster,Painting.Projectile,center,path,size,size,1-travel);
            }
            PaintedBurst(effect.caster,center,effect.size*1.19f,progress);
        }

        void Recall(float remaining)
        {
            var center = At(listener,.12f);
            float fraction = Mathf.Clamp01(remaining/MatchSimulation.RecallDuration);
            var color = Tint(Team.Blue);
            mesh.Band(center,1.31f,1.46f,Color.white,color,StrokePlane.Ground);
            mesh.Band(center,1.46f,1.95f,Fade(color,.72f),Fade(color,0),StrokePlane.Ground);
            mesh.Band(center,1.48f+fraction,1.56f+fraction,Gold,Lemon,StrokePlane.Ground);
            for (int index = 0; index < 5; index++)
            {
                float rise = 1-(remaining+index*.2f)%1;
                var tip = center+Direction(Vector3.forward,index*1.257f+remaining*3)*1.32f+Vector3.up*(rise*3);
                mesh.Streak(tip-Vector3.up*.94f,tip,.15f,Fade(color,1-rise));
                mesh.Star(tip,.16f*(1-rise),rise*4,Lemon,color,4);
            }
        }

        void Comet(Vector3 tail, Vector3 head, float width, Color color, Color shade)
        {
            mesh.Streak(tail,head,width*1.6f,Fade(shade,color.a*.78f),.29f);
            mesh.Streak(tail,head,width,color,.14f);
            mesh.Streak(Vector3.Lerp(tail,head,.15f),head,width*.42f,Fade(Color.white,color.a));
        }

        void Glow(Vector3 center,float radius,Color tint)
            => mesh.Stamp(Brush.Glow,center,Vector3.right*radius,ScreenUp*radius,tint);

        void Flash(Vector3 point,float radius,float turn,Color tint)
        {
            var axis=Direction(ScreenUp,turn)*radius;
            mesh.Stamp(Brush.Flare,point,axis,Vector3.Cross(Front,axis)*.78f,tint);
        }

        void Slash(Effect effect,float progress)
        {
            var path=effect.end-effect.start;
            float bearing=Mathf.Atan2(path.z,path.x);
            float spread=MobileHero.SlashHalfAngle*Mathf.Deg2Rad;
            float lo=bearing-spread, hi=bearing+spread, r=effect.size;
            // The whole sector deals damage at contact. Only the brush glint sweeps the rim.
            float fade=1-progress, heat=fade*fade;
            var origin = new Vector3(effect.start.x,.12f,effect.start.z);
            mesh.Arc(origin,0,r,lo,hi,Fade(effect.shade,.035f*fade),Fade(effect.color,.43f*heat));
            mesh.Arc(origin,r-.64f*fade,r,lo,hi,Fade(effect.shade,0),Fade(Gold,fade));
            mesh.Arc(origin,r-.10f*fade,r,lo,hi,Fade(Lemon,fade),Fade(Color.white,fade));
            float head=Mathf.Lerp(lo,hi,1-heat*heat);
            for(int i=0;i<6;i++)
            {
                float a=Mathf.Max(lo,head-(i+1)*.21f), b=Mathf.Max(lo,head-i*.21f);
                if(b<=a) break;
                float width=(1-i/6f)*fade;
                mesh.Arc(origin,r-.78f*width,r-.04f*width,a,b,Fade(effect.color,0),Fade(Lemon,width));
            }
            var point=origin+Direction(Vector3.forward,head)*r;
            Flash(point,.85f*fade,head,Fade(Gold,fade));
            Paint(effect.caster,Painting.Projectile,point+Front*.32f,
                Direction(ScreenUp,head),.74f,.74f,.92f*fade);
        }

        void Sparks(Vector3 center, float radius, float progress, int count, Color color)
        {
            // Fixed per-spark phases keep the fan continuous through pause and changes in FPS.
            for(int i=0;i<count;i++)
            {
                float delay=(i*7%5)*.026f;
                float t=Mathf.Clamp01((progress-delay)/(.78f+(i%3)*.055f));
                if (t<=0 || t>=1) continue;
                float left=1-t, reach=radius*(.49f+.082f*(i*5%7));
                var axis=Direction(ScreenUp,i*2.4f+.33f);
                var tip=center+axis*(reach*(1-left*left*left))-ScreenUp*(t*t*radius*.23f);
                var tint=i%3==0 ? Gold : color;
                float alpha=Mathf.Min(1,t*11)*left;
                mesh.Streak(tip-axis*(reach*(.13f+.44f*left)*left),tip,.132f*left,Fade(tint,alpha));
                if(i%3==0) mesh.Star(tip,.14f*left*radius,t*2,Fade(Lemon,alpha),Fade(tint,alpha),4);
            }
        }

        void Impact(Effect effect, float progress)
        {
            bool death = effect.cue == Sound.Death;
            float remain = 1-progress;
            Vector3 center = effect.end+Foreground+Vector3.up*(death ? progress*.98f : .1f);
            if (effect.start != effect.end && effect.age < .15f)
            {
                float travel = effect.age/.15f;
                Comet(Vector3.Lerp(effect.start,effect.end,travel*travel),effect.end,effect.cue == Sound.Tap ? .09f : .21f,
                    Fade(effect.color,1-travel),effect.shade);
            }
            if (effect.size < .1f) return;
            float size = effect.size*remain;
            if (effect.cue == Sound.Tap)
            {
                mesh.Star(center,.73f*size,progress*2,Fade(Lemon,remain),Fade(Gold,remain),4);
                return;
            }
            float heat=Mathf.Clamp01(1-effect.age/.105f);
            var ground=new Vector3(effect.end.x,.08f,effect.end.z);
            mesh.Stamp(Brush.Glow,ground,Vector3.right*size*1.65f,Vector3.forward*size*1.65f,
                Fade(effect.color,.64f*remain*remain));
            Glow(center,size*1.42f,Fade(effect.color,.65f*remain));
            Flash(center,effect.size*(.65f+heat),.46f,Fade(Lemon,heat));
            if(death) mesh.Star(center,.78f*size,progress*2,Fade(Lemon,remain),Fade(Gold,remain));
            Sparks(center,effect.size,progress,death ? 10 : 6,effect.color);
        }

        void Emblem(Effect effect, Vector3 center, float size, float angle, float opacity = 1)
        {
            Color light = Fade(effect.color,opacity), dark = Fade(effect.shade,opacity), core = Fade(Lemon,opacity);
            switch (effect.caster.Id)
            {
                case HeroId.Ember:
                    mesh.Streak(center+ScreenUp*(size*2),center,size*1.55f,light);
                    mesh.Streak(center+(ScreenUp-Vector3.right)*size,center,size,light);
                    mesh.Star(center,size*.73f,1.57f,core,light,4);
                    break;
                case HeroId.Tide:
                    mesh.Band(center,size*.57f,size,Fade(light,0),light);
                    mesh.Halo(center+(ScreenUp-Vector3.right)*(size*.45f),size*.48f,core);
                    break;
                case HeroId.Gale:
                    var axis = Direction(ScreenUp,angle)*size;
                    var wing = Vector3.Cross(Front,axis)*.75f;
                    mesh.Streak(center-axis*2,center+axis,size*.48f,core);
                    mesh.Streak(center-axis+wing,center+axis,size*.63f,light);
                    mesh.Streak(center-axis-wing,center+axis,size*.63f,light);
                    break;
                case HeroId.Moss:
                    mesh.Star(center,size*1.16f,1.57f,light,dark,2);
                    mesh.Star(center+ScreenUp*(size*.13f),size*.68f,1.57f,core,light,2);
                    break;
                case HeroId.Dusk:
                    mesh.Star(center,size*1.32f,angle,light,dark,2);
                    mesh.Star(center,size,angle+1.57f,core,light,2);
                    break;
                default:
                    mesh.Star(center,size,angle,core,Fade(Amber,opacity));
                    break;
            }
        }

        void Bolt(Effect effect, float progress)
        {
            float remain = 1-progress;
            // Instant bounces and empowered hits are already resolved when their cue arrives.
            Vector3 head = effect.end;
            Vector3 tail = Vector3.Lerp(effect.start,effect.end,progress*progress);
            var middle=(tail+head)*.5f;
            mesh.Stream(tail,middle,head,.98f*remain,Fade(effect.color,remain));
            Comet(tail,head,.46f*remain,Fade(effect.color,remain),effect.shade);
            PaintedTrail(effect.caster,tail+Foreground,head+Foreground,.65f,remain);
            head += Foreground;
            Glow(head,1.12f*remain,Fade(effect.color,remain));
            var path = effect.end-effect.start;
            bool star = effect.caster.Id == HeroId.Starbud;
            if (star) mesh.Star(head,.64f*(1-progress*progress),progress*4,Fade(Gold,remain),Fade(effect.shade,remain));
            Emblem(effect,head,(star ? .51f : .68f)*(1-progress*progress),star ? progress*4 : Mathf.Atan2(path.z*.819f,path.x),remain);
            Paint(effect.caster,Painting.Projectile,head,path,.93f,.93f,remain);
            for (int index = 0; index < 6; index++)
            {
                var side = Direction(ScreenUp,index*2.4f+progress*4)*.38f;
                Vector3 spark = Vector3.Lerp(tail,head,(index+1)/7f)+side;
                mesh.Star(spark,.135f*remain,progress*2,Fade(Color.white,remain),Fade(star ? Gold : effect.color,remain),4);
            }
        }

        void Dash(Effect effect, float progress)
        {
            float remain = 1-progress;
            var path = effect.end-effect.start;
            Vector3 side = Vector3.Cross(Vector3.up,path).normalized;
            float heading = Mathf.Atan2(path.z*.819f,path.x);
            Vector3 tail = Vector3.Lerp(effect.start,effect.end,progress*progress);
            Comet(tail,effect.end,1.18f*remain,Fade(effect.color,.89f*remain),effect.shade);
            PaintedTrail(effect.caster,tail+Front*.26f,effect.end+Front*.26f,.95f,remain);
            for (int index = -1; index <= 1; index += 2)
            {
                var wing = side * index * (.56f+progress*.45f);
                mesh.Streak(tail+wing*.35f,effect.end+wing,.17f*remain,Fade(Lemon,remain),.36f);
                for (int step = 1; step <= 3; step++)
                {
                    var glint = Vector3.Lerp(effect.start,effect.end,step*.24f)+wing*(step%2 == 1 ? 1 : .68f);
                    if (effect.caster.Id == HeroId.Starbud)
                        mesh.Star(glint,.22f*remain,progress*4+step,Fade(Color.white,remain),Fade(effect.color,remain),4);
                    else Emblem(effect,glint,.28f*remain,heading,remain);
                }
            }
            Vector3 launch = effect.start-Vector3.up;
            mesh.Band(launch,.47f+progress,1.17f+.38f*progress,Fade(effect.shade,0),Fade(effect.color,remain),StrokePlane.HorizontalEffect);
            Sparks(effect.end+Foreground,1.2f,progress,8,effect.color);
        }

        void Shockwave(Effect effect, float progress)
        {
            float remain = 1-progress;
            Vector3 center = effect.end;
            bool star = effect.caster.Id == HeroId.Starbud;
            float reach = effect.size;
            Color energy = star ? Gold : effect.color;
            float heat = Mathf.Clamp01(1-effect.age/.14f);
            // The fixed outer edge marks the actual burst. The travelling wave dies inside it.
            mesh.Band(center,reach-.15f,reach,Fade(effect.shade,remain),Fade(effect.color,remain),StrokePlane.HorizontalEffect);
            mesh.Stamp(Brush.Glow,center,Vector3.right*reach,Vector3.forward*reach,Fade(energy,.87f*remain*remain));
            float front = reach*(1-.82f*remain*remain*remain*remain);
            float width = .16f*reach*remain;
            for (int i=0;i<3;i++)
            {
                float start=i*2.12f+.23f+progress*.47f;
                mesh.Arc(center,front-width,front,start,start+1.68f-i*.23f,
                    Fade(energy,0),Fade(Lemon,remain));
            }
            if(heat>0)
            {
                Flash(center+Foreground,reach*(.47f+.31f*heat),.42f,Fade(energy,heat));
                if(star) mesh.Star(center+Foreground,reach*.29f*heat,1.57f+progress,Fade(Lemon,heat),Fade(Gold,heat));
            }
            Sparks(center+Vector3.up*.24f,reach*.84f,progress,10,effect.color);
            PaintedBurst(effect.caster,center+Front*.36f,Mathf.Min(reach*.92f,1.74f),progress);
        }

        void Play(Sound cue, Vec2 position, bool quiet = false)
        {
            int i = quiet ? (int)Sound.Tap : (int)cue;
            if (!source || source.mute || !source.isActiveAndEnabled || cooldown[i] > 0) return;
            float gain = 1 - Vec2.Distance(listener, position) / (quiet ? 10 : 17);
            if (gain <= 0) return;
            cooldown[i] = quiet ? .17f : .075f;
            source.PlayOneShot(sounds[(int)cue], gain * (quiet ? .16f : .43f));
        }

        static AudioClip Tone(string name, float from, float to, float seconds)
        {
            const int Rate = 22050;
            var samples = new float[(int)(Rate * seconds)];
            float phase = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (samples.Length - 1f);
                float envelope = Mathf.Min(1, i / 110f) * (1-t) * (1-t);
                phase += 2 * Mathf.PI * Mathf.Lerp(from, to, t*(2-t)) / Rate;
                samples[i] = envelope * (.68f*Mathf.Sin(phase) + .24f*Mathf.Sin(phase * (to > from ? 1.5f : 2)));
            }
            var clip = AudioClip.Create(name, samples.Length, 1, Rate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
