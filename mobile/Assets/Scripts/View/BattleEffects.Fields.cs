using Starfall.Mobile.Core;
using UnityEngine;
using static Starfall.Mobile.View.SpellMesh;

namespace Starfall.Mobile.View
{
    public sealed partial class BattleEffects
    {
        static readonly Color Mint = new Color(.41f,1,.72f);
        const float Tau = 2*Mathf.PI;

        // Read persistent state directly. Hits cannot evict a field, and pause/expiry need no extra clock.
        void LiveFields()
        {
            var active=simulation.Effects;
            for(int i=0;i<active.Count;i++)
            {
                var e=active[i];
                if(e.Finished || !e.Owner.IsAlive) continue;
                var (light,dark)=Palette(e.Owner);
                switch(e.Kind)
                {
                    case EffectKind.Starfall: Constellation(e,light,dark); break;
                    case EffectKind.Fire: Corridor(e,light,dark,true); break;
                    case EffectKind.Current: Corridor(e,light,dark,false); break;
                    case EffectKind.Spring:
                    case EffectKind.Water:
                    case EffectKind.Whirlpool: Water(e,light,dark); break;
                    case EffectKind.Volley: Volley(e,light,dark); break;
                    case EffectKind.Root:
                    case EffectKind.Hunt:
                    case EffectKind.Quake: Lock(e,light,dark); break;
                    case EffectKind.Blades:
                    case EffectKind.Fox:
                    case EffectKind.Orb:
                    case EffectKind.Rock: Missile(e,light,dark); break;
                    case EffectKind.Shot:
                    case EffectKind.Arrow: FlyingArrow(e,light,dark); break;
                }
            }
            // Draw the next damage boundaries after every field's fill and tracking
            // range. Both still use the ground submesh, beneath actors and bars.
            for(int i=0;i<active.Count;i++)
            {
                var e=active[i];
                if(e.Finished || !e.Owner.IsAlive) continue;
                if(e.Kind==EffectKind.Starfall)
                    LandingRing(At(e.Focus,.17f),e.Count==3 ? e.Radius : MobileHero.StarImpactRadius,Gold,e.Owner.Team,5);
                else if(e.Kind==EffectKind.Volley)
                    LandingRing(At(e.Focus,.16f),MobileHero.VolleyRadius,Jade,e.Owner.Team,6);
            }
            var units=simulation.Units;
            for(int i=0;i<units.Count;i++)
            {
                var u=units[i];
                if(!u.IsAlive) continue;
                if(u is MobileHero champion) HeroState(champion);
                if((u.Position-listener).LengthSquared>400) continue;
                if(u.IsRooted || u.Burning || u.IsPulled) Status(u);
                if(u is SummonedUnit summon && summon.Kind!=UnitKind.Wall) Summon(summon);
            }
        }

        void Cross(Vector3 center,float radius,Color tint)
        {
            mesh.Ribbon(center-Vector3.right*radius,center+Vector3.right*radius,radius*.62f,tint);
            mesh.Ribbon(center-ScreenUp*radius,center+ScreenUp*radius,radius*.62f,tint);
        }

        void GroundRing(Vector3 center,float r,Color light,Color dark,Team team)
        {
            mesh.Band(center,0,r,Fade(dark,.08f),Fade(dark,.32f),StrokePlane.Ground);
            mesh.Band(center,r-.24f,r+.05f,Fade(dark,0),dark,StrokePlane.Ground);
            mesh.Band(center,r-.1f,r,Lemon,light,StrokePlane.Ground);
            if(team==Team.Red) mesh.Band(center,r+.05f,r+.15f,Tint(team),Fade(Tint(team),.35f),StrokePlane.Ground);
        }

        void LandingRing(Vector3 center,float radius,Color accent,Team team,int marks)
        {
            bool hostile=team==Team.Red;
            Color edge=hostile ? Shade(team) : accent;
            mesh.Band(center,radius-.22f,radius-.12f,Fade(Pine,.35f),Pine,StrokePlane.Ground);
            mesh.Band(center,radius-.12f,radius,edge,Lemon,StrokePlane.Ground);
            if(!hostile) return;
            for(int i=0;i<marks;i++)
            {
                var radial=Direction(Vector3.forward,i*Tau/marks);
                var across=Vector3.Cross(Vector3.up,radial)*.17f;
                var root=center+radial*(radius-.09f);
                var tip=center+radial*(radius-.38f);
                mesh.Ribbon(root-across,tip,.09f,edge,StrokePlane.Ground);
                mesh.Ribbon(root+across,tip,.09f,edge,StrokePlane.Ground);
            }
        }

        void Constellation(SkillEffect e,Color light,Color dark)
        {
            var center=At(e.End,.13f);
            GroundRing(center,e.Radius,light,dark,e.Owner.Team);
            for(int i=0;i<5;i++)
            {
                float angle=i*Tau/5+e.Age*.42f;
                var entry=center+Direction(Vector3.forward,angle)*(e.Radius-.18f);
                var to=center+Direction(Vector3.forward,angle+Tau*.4f)*(e.Radius-.18f);
                mesh.Ribbon(entry,to,.04f,Fade(Gold,.76f),StrokePlane.Ground);
                mesh.Star(entry,.23f,1.57f,Lemon,Gold,underUnits:true);
            }
            var aim=At(e.Focus,.17f);
            float left=Mathf.Clamp01((e.Next-e.Age)/.44f);
            // Each incoming star accelerates into the focus announced by the simulation.
            var offset=new Vector3(1.54f,6.3f,1.1f);
            float fall=1-left, alpha=Mathf.Clamp01(fall*5);
            var star=aim+offset*(1-fall*fall);
            var tail=star+offset*(.18f+.53f*fall);
            float scale=e.Count==3 ? 1.21f : .86f;
            mesh.Stream(tail,(tail+star)*.5f,star,1.24f*scale,Fade(light,alpha));
            Comet(tail,star,.58f*scale,Fade(light,alpha),dark);
            Glow(star,1.27f*scale,Fade(light,alpha));
            mesh.Star(star,.78f*scale,1.57f+left*4,Fade(Gold,alpha),Fade(dark,alpha));
            mesh.Star(star,.64f*scale,1.57f+left*4,Fade(Lemon,alpha),Fade(Amber,alpha));
            PaintedTrail(e.Owner,tail,star,.81f*scale,alpha);
            Paint(e.Owner,Painting.Projectile,star,-offset,1.06f*scale,1.06f*scale,alpha);
        }

        void Corridor(SkillEffect e,Color light,Color dark,bool fire)
        {
            var a=At(e.Start,.12f);
            var b=At(e.End,.12f);
            var dir=(b-a).normalized;
            var axis=Vector3.Cross(Vector3.up,dir);
            float r=e.Radius;
            float bearing=Mathf.Atan2(dir.z,dir.x);
            mesh.Ribbon(a,b,r*2,Fade(dark,.37f),StrokePlane.Ground);
            for(int i=-1;i<=1;i+=2)
            {
                var side=axis*(i*r);
                mesh.Ribbon(a+side,b+side,.09f,light,StrokePlane.Ground);
                float f=bearing+(i==1 ? 0 : Mathf.PI);
                mesh.Arc(i==1 ? b : a,0,r,f-Mathf.PI/2,f+Mathf.PI/2,Fade(dark,.37f),Fade(light,.46f),underUnits:true);
            }
            for(int j=0;j<15;j++)
            {
                float phase=Mathf.Repeat(j*.353f+e.Age*(fire ? .82f : 1.22f),1);
                float flank=(j%3-1)*.59f+Mathf.Sin(j*3+e.Age*4)*.12f;
                var tip=Vector3.Lerp(a,b,fire ? (j+.5f)/15 : phase)+axis*(r*flank);
                if(fire)
                {
                    var ember=tip+ScreenUp*(phase*.93f);
                    mesh.Streak(ember+ScreenUp*.42f,tip,.49f,Fade(light,1-phase));
                    mesh.Star(ember,.14f*(1-phase),1.45f,Lemon,Amber,4);
                }
                else
                {
                    mesh.Streak(tip-dir*1.12f,tip,.24f,light);
                    for(int k=-1;k<=1;k+=2) mesh.Ribbon(tip-dir*.29f+axis*(k*.19f),tip,.072f,Lemon,StrokePlane.HorizontalEffect);
                }
            }
            for (int i=0;i<3;i++)
            {
                float phase = Mathf.Repeat(e.Age*(fire ? .58f : 1.08f) + i/3f,1);
                var tip = Vector3.Lerp(a,b,fire ? (i+.5f)/3 : phase)+Vector3.up*.27f;
                var heading = fire ? ScreenUp : dir;
                float opacity = Mathf.Sin(Mathf.PI*phase)*.61f;
                Paint(e.Owner,Painting.Trail,tip,heading,Mathf.Min(.93f,r),Mathf.Min(.62f,r*.58f),opacity);
            }
        }

        void Water(SkillEffect e,Color light,Color dark)
        {
            bool healing=e.Kind==EffectKind.Spring, vortex=e.Kind==EffectKind.Whirlpool;
            var center=At(e.End,.145f);
            float r=e.Radius;
            GroundRing(center,r,healing ? Mint : light,dark,e.Owner.Team);
            if(vortex)
            {
                for(int j=0;j<4;j++)
                {
                    float angle=j*Tau/4-e.Age*4.35f;
                    var before=center;
                    for(int i=0;i<17;i++)
                    {
                        float t=(i+1)/17f;
                        var p=center+Direction(Vector3.forward,angle+t*3.4f)*(t*r*.94f);
                        p.y+=.28f*(1-t);
                        mesh.Ribbon(before,p,.055f+.3f*t,Fade(light,1-t*.66f),StrokePlane.HorizontalEffect);
                        if(i==12) mesh.Halo(p,.19f,Lemon);
                        before=p;
                    }
                }
                mesh.Band(center,.15f,.55f,dark,Lemon,StrokePlane.HorizontalEffect);
                Paint(e.Owner,Painting.Burst,center+ScreenUp*.25f,Direction(ScreenUp,-e.Age*4.35f),
                    Mathf.Min(r,1.24f),Mathf.Min(r,1.24f),.49f);
                return;
            }
            for(int i=0;i<6;i++)
            {
                float phase=Mathf.Repeat(e.Age*1.34f+i*.37f,1);
                var bubble=center+Direction(Vector3.forward,i*Tau/6+.37f*e.Age)*(r*.71f)+ScreenUp*(phase*.79f);
                if(healing) Cross(bubble,.21f,Fade(Mint,1-phase*.65f));
                else mesh.Band(bubble,.1f,.16f,Fade(Lemon,1-phase),light);
            }
            float ripple=r*Mathf.Repeat(e.Age*1.7f,1);
            mesh.Band(center,Mathf.Max(0,ripple-.12f),ripple,Fade(light,0),Fade(Lemon,.72f),StrokePlane.Ground);
        }

        void Lock(SkillEffect e,Color light,Color dark)
        {
            float progress=Mathf.Clamp01(e.Age/e.Duration);
            bool hunt=e.Kind==EffectKind.Hunt;
            var center=At(hunt && e.Target!=null ? e.Target.Position : e.End,.13f);
            GroundRing(center,e.Radius,light,dark,e.Owner.Team);
            float r=e.Radius*(1-progress);
            mesh.Band(center,Mathf.Max(0,r-.16f),r,Lemon,light,StrokePlane.Ground);
            if(hunt)
            {
                var pivot=center+Foreground*2+Vector3.up;
                for(int i=0;i<4;i++)
                {
                    var dir=Direction(ScreenUp,.7854f+i*Tau/4);
                    mesh.Streak(pivot+dir*(r+1.21f),pivot+dir*(r+.27f),.4f,light);
                }
            }
        }

        void Missile(SkillEffect e,Color light,Color dark)
        {
            var head=At(e.Position,1.13f);
            var dir=At(e.End-e.Start,0).normalized;
            var tip=head+Foreground;
            float angle=Mathf.Atan2(dir.z*.819f,dir.x);
            var across=Direction(ScreenUp,angle+Mathf.PI*.5f);
            var distance=Vec2.Distance(e.Position,e.Start);
            float length=Mathf.Min(1.6f,distance);
            if(e.Kind==EffectKind.Rock)
            {
                float progress=distance/Mathf.Max(.01f,Vec2.Distance(e.Start,e.End));
                tip+=Vector3.up*(2.3f*Mathf.Sin(progress*Mathf.PI));
                PaintedTrail(e.Owner,tip-dir*length,tip,.63f,.86f);
                Paint(e.Owner,Painting.Projectile,tip,dir,.94f,.94f,1);
                mesh.Band(At(e.End,.13f),e.Radius-.11f,e.Radius,light,Lemon,StrokePlane.Ground);
                mesh.Band(tip,0,.5f,new Color(.99f,.83f,.55f),dark);
                for(int i=0;i<6;i++)
                {
                    var edge=Direction(ScreenUp,i*Tau/6+e.Age*11);
                    mesh.Star(tip+edge*.37f,.21f,e.Age*11,light,dark,3);
                }
                return;
            }
            Comet(head-dir*length,head,.37f,light,dark);
            PaintedTrail(e.Owner,tip-dir*length,tip,.59f,.78f);
            mesh.Halo(tip,.91f,Fade(light,.8f));
            switch(e.Kind)
            {
                case EffectKind.Fox:
                    mesh.Band(At(e.End,.14f),e.Radius-.1f,e.Radius,light,Lemon,StrokePlane.Ground);
                    for(int i=-4;i<=4;i++)
                    {
                        var tail=Direction(ScreenUp,angle+i*.25f);
                        mesh.Streak(tip-tail*(1.65f+.62f*Mathf.Cos(i*2+e.Age*14)),tip,.48f,Gold);
                    }
                    mesh.Star(tip,.78f,angle,Lemon,light,3);
                    for(int s=-1;s<=1;s+=2)
                    {
                        mesh.Streak(tip+across*(s*.77f)-dir*.54f,tip,.41f,light);
                        mesh.Star(tip+across*(s*.19f)+Front*.02f,.12f,angle,dark,Amber,2);
                    }
                    break;
                case EffectKind.Orb:
                    mesh.Band(tip,.22f,.43f,Fade(light,.3f),Lemon);
                    mesh.Halo(tip+ScreenUp*.22f-Vector3.right*.12f,.19f,Color.white);
                    break;
                case EffectKind.Blades:
                    for(int s=-1;s<=1;s+=2)
                    {
                        var pivot=tip+across*(s*.31f);
                        for(int i=0;i<7;i++)
                        {
                            float yaw=e.Age*12+(i-3)*.39f;
                            var a=pivot+Direction(ScreenUp,yaw)*(.46f*s);
                            var b=pivot+Direction(ScreenUp,yaw+.39f)*(.46f*s);
                            mesh.Ribbon(a,b,.19f-i*.019f,i<3 ? light : Lemon);
                        }
                    }
                    break;
            }
            Paint(e.Owner,Painting.Projectile,tip,dir,1.03f,1.03f,.94f);
        }

        void HeroState(MobileHero hero)
        {
            var (light,dark)=Palette(hero);
            var center=Center(hero)+Foreground;
            float t=simulation.Time;
            if(hero.CanReturn)
            {
                var portal=At(hero.ReturnPoint,.12f);
                GroundRing(portal,1.05f,light,dark,hero.Team);
                for(int i=0;i<3;i++)
                {
                    float a=t*2.8f+i*Tau/3;
                    mesh.Star(portal+Direction(Vector3.forward,a)*.73f,.25f,a,Lemon,Gold,underUnits:true);
                }
                mesh.Arc(portal,1.12f,1.25f,0,Tau*hero.ReturnTime/hero.Strength(Ability.E),Gold,Lemon,underUnits:true);
            }
            if(hero.Id==HeroId.Gale)
            {
                GaleState(hero,light,dark,t);
                return;
            }
            if(hero.Energy==hero.MaxEnergy && hero.Id!=HeroId.Dusk)
            {
                for(int i=0;i<3;i++)
                {
                    var orbit=Direction(Vector3.forward,t*2+i*Tau/3);
                    mesh.Star(At(hero.Position,.58f)+orbit*1.13f,.16f,t*3,Gold,light,4);
                }
            }
            if(hero.ParryTime>0)
            {
                mesh.Band(center,.85f,1.36f,Fade(dark,0),Fade(light,.48f));
                mesh.Band(center,1.33f,1.41f,Gold,Lemon);
                for(int i=-1;i<=1;i+=2)
                {
                    var blade=Vector3.right*(i*.72f);
                    mesh.Streak(center+blade+ScreenUp*.83f,center-blade-ScreenUp*.64f,.21f,Lemon,.22f);
                }
            }
            var marked=hero.Marked;
            if(marked==null || !marked.IsAlive) return;
            var tag=At(marked.Position,.12f);
            float radius=marked.Radius+.47f;
            mesh.Band(tag,radius-.09f,radius,light,dark,StrokePlane.Ground);
            bool weak=hero.Id==HeroId.Dusk && hero.Energy==hero.MaxEnergy;
            var color=weak ? Gold : light;
            for(int i=0;i<4;i++)
            {
                var direction=Direction(Vector3.forward,i*Tau/4+t*.98f);
                mesh.Streak(tag+direction*(radius+.6f),tag+direction*radius,.27f,color);
            }
            int count=hero.Id==HeroId.Dusk ? hero.Energy : 1;
            var top=Center(marked)+Foreground*1.4f+ScreenUp*(marked is MobileHero ? 1.04f : .51f);
            for(int i=0;i<count;i++)
            {
                var jewel=top+Vector3.right*((i-(count-1)*.5f)*.38f);
                mesh.Star(jewel,.27f,1.57f,color,dark,2);
            }
        }

        void Summon(SummonedUnit u)
        {
            float t=simulation.Time;
            var center=At(u.Position,.14f);
            var (light,dark)=Palette(u.Owner);
            if(u.Kind==UnitKind.Anchor)
            {
                var r=u.Owner.Skill(Ability.W).Radius;
                for(int i=0;i<5;i++)
                {
                    float angle=Tau*i/5+t*.51f;
                    mesh.Arc(center,r-.065f,r,angle,angle+.56f,Fade(Gold,.79f),Fade(Lemon,.84f),underUnits:true);
                }
                mesh.Arc(center,1.17f,1.26f,0,Tau*u.Hp/u.MaxHp,Tint(u.Team),Tint(u.Team),underUnits:true);
                mesh.Arc(center,1.29f,1.34f,0,Tau*u.Remaining/u.Lifetime,Gold,Lemon,underUnits:true);
                mesh.Halo(center+Vector3.up*.84f,.98f,Fade(light,.58f));
            }
            else
            {
                mesh.Band(center,.69f,.91f,dark,light,StrokePlane.Ground);
                for(int i=0;i<4;i++)
                {
                    float phase=Mathf.Repeat(i*.25f+t*.82f,1);
                    var wisp=center+Direction(Vector3.forward,i*1.57f+t)*.71f;
                    mesh.Streak(wisp+ScreenUp*(1+phase),wisp,.36f,Fade(light,1-phase));
                }
            }
        }

        void Status(Unit unit)
        {
            var center=At(unit.Position,.18f);
            float r=unit.Radius+.37f;
            if(unit.IsRooted)
            {
                mesh.Band(center,r-.13f,r,Gold,Mint,StrokePlane.Ground);
                for(int i=0;i<6;i++)
                {
                    var dir=Direction(Vector3.forward,i*Tau/6);
                    mesh.Streak(center+dir*(r*.63f)+ScreenUp*.77f,center+dir*r,.22f,Mint);
                }
            }
            if(unit.IsPulled)
                for(int i=0;i<3;i++)
                {
                    float a=simulation.Time*5+i*Tau/3;
                    mesh.Arc(center,r-.16f,r,a,a+1.2f,Fade(Mint,0),Color.cyan,underUnits:true);
                }
            if(unit.Burning)
            {
                var point=Center(unit)+Foreground+Vector3.right*.56f;
                mesh.Halo(point,.57f,Amber);
                mesh.Star(point,.29f,1.57f,Lemon,Amber,3);
                mesh.Streak(point+ScreenUp*.59f,point,.25f,Gold);
            }
        }
    }
}
