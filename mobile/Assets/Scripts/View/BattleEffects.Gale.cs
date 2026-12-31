using Starfall.Mobile.Core;
using UnityEngine;
using static Starfall.Mobile.View.SpellMesh;

namespace Starfall.Mobile.View
{
    public sealed partial class BattleEffects
    {
        static readonly Color Sky = new Color32(92,213,255,255);
        static readonly Color Jade = new Color32(25,237,193,255);
        static readonly Color Pine = new Color32(8,63,80,255);
        static readonly Color Honey = new Color32(255,182,46,255);

        void Feather(Vector3 root,Vector3 tip,float width,Color tint,int side=1)
        {
            var axis=Vector3.ProjectOnPlane(tip-root,Front)*.5f;
            mesh.Stamp(Brush.Feather,root+axis,axis,Vector3.Cross(Front,axis).normalized*(width*side),tint);
        }

        void GaleState(MobileHero hero,Color light,Color dark,float time)
        {
            var motion=view.MotionOf(hero);
            if(hero.Charging) DrawBow(hero,motion,time);
            if(hero.Rolling) WindTrail(At(hero.RollOrigin,.35f),At(hero.Position,.35f),1);
            if(hero.Energy==hero.MaxEnergy && !hero.Charging)
            {
                // The charged basic attack follows the posed bow, even while moving.
                var grip=motion.BowGrip+Foreground;
                Glow(grip,.68f,Fade(Honey,.55f));
                Flash(grip,.34f+.065f*Mathf.Sin(6*time),time,Gold);
            }
            if(hero.DoubleShotTime>0)
            {
                var center=Center(hero)+Foreground;
                for(int side=-1;side<=1;side+=2)
                {
                    Vector3 flank=Vector3.right*side;
                    var root=center+flank*.78f-ScreenUp*(.42f+.07f*Mathf.Sin(6*time));
                    Feather(root,root+flank*.69f+ScreenUp*.68f,.21f,Sky,side);
                }
            }
            if(hero.Marked!=null && hero.Marked.IsAlive) WindMark(hero,light,dark,time);
        }

        void DrawBow(MobileHero hero,HeroMotion motion,float time)
        {
            float charge=hero.Charge;
            var tip=motion.ArrowTip+Foreground;
            var pivot=motion.Root.position+Vector3.up*.15f;
            Color energy=charge>=1 ? Honey : Jade;
            var axis=(motion.ArrowTip-motion.BowGrip).normalized;
            var tail=tip-axis*(.85f+.48f*charge);
            mesh.Ribbon(tail,tip,.045f,energy);
            mesh.Streak(tip-axis*.25f,tip,.12f,Lemon,1);
            float sweep=Tau*charge;
            mesh.Arc(pivot,1.16f,1.30f,0,sweep,Pine,energy,underUnits:true);
            mesh.Arc(pivot,1.25f,1.29f,0,sweep,energy,Lemon,underUnits:true);

            // Each wisp narrows and accelerates towards the moving arrowhead.
            for(int i=0;i<3;i++)
            {
                float phase=Mathf.Repeat(time*1.42f+i*.37f,1);
                float angle=i*Tau/3+time*2.8f;
                var outward=Direction(ScreenUp,angle);
                var tangent=Vector3.Cross(Front,outward);
                float r=1.08f+charge*.49f;
                var from=tip+outward*r;
                var bend=tip+tangent*r*.97f+outward*r*.5f;
                var tint=i==1 ? Sky : energy;
                mesh.Stream(from,bend,tip,.32f+.19f*charge,Fade(tint,.63f));
                var p=Vector3.Lerp(Vector3.Lerp(from,bend,phase),Vector3.Lerp(bend,tip,phase),phase);
                var v=Vector3.Lerp(bend-from,tip-bend,phase).normalized;
                Feather(p-v*.46f,p+v*.15f,.13f,Fade(i==0 ? Lemon : tint,Mathf.Sin(phase*Mathf.PI)));
            }
            float glow=.46f+.31f*charge+.055f*Mathf.Sin(9*time);
            Glow(tip,glow,Fade(energy,.89f));
            Flash(tip,glow*.82f,.24f,Lemon);
        }

        void FullDraw(Vector3 point,float f)
        {
            float radius=.22f+1.07f*(1-(1-f)*(1-f));
            mesh.Band(point,radius-.12f,radius,Fade(Honey,0),Fade(Lemon,1-f));
            Flash(point,1.42f*(1-f),.24f+f*.5f,Gold);
        }

        void WindMark(MobileHero hero,Color light,Color dark,float time)
        {
            var target=hero.Marked;
            var ring=At(target.Position,.12f);
            float r=target.Radius+.47f;
            float age=hero.Skill(Ability.W).MarkDuration-hero.MarkTime;
            float open=Mathf.SmoothStep(0,1,age/.23f);
            var center=view.MarkPosition(target)+Front*.42f+ScreenUp*(.1f+.04f*Mathf.Sin(time*5));
            Color edge=hero.Team==Team.Red ? Tint(Team.Red) : light;
            mesh.Band(ring,r-.09f,r,edge,dark,StrokePlane.Ground);
            Glow(center,.61f,Fade(edge,.48f));
            for(int s=-1;s<=1;s+=2)
            {
                var wing=Vector3.right*s;
                var joint=center+wing*.10f;
                for(int j=0;j<3;j++)
                {
                    var tip=center+wing*((.96f-.17f*j)*(.34f+.66f*open))
                        +ScreenUp*(.61f-.27f*j-.53f*(1-open));
                    Feather(joint-ScreenUp*(.06f*j),tip,.18f, j==0 ? Lemon : edge,s);
                }
                float angle=(s==1 ? 0 : Mathf.PI)+time*1.57f;
                mesh.Arc(ring,r+.06f,r+.18f,angle-.64f,angle+.64f,Fade(edge,.16f),edge,underUnits:true);
            }
            mesh.Star(center,.32f,Mathf.PI*.5f,Gold,Pine,2);
            Flash(center,.23f,.2f,Lemon);
        }

        void WindTrail(Vector3 from,Vector3 to,float alpha)
        {
            var path=to-from;
            var across=Vector3.Cross(Vector3.up,path).normalized;
            float spread=Mathf.Min(1,path.magnitude*.56f);
            var middle=(from+to)*.5f;
            mesh.Stream(from,middle,to,1.44f,Fade(Sky,.48f*alpha));
            for(int s=-1;s<=1;s+=2)
            {
                var side=across*(s*spread);
                var bend=middle+side*1.48f+Vector3.up*.36f;
                mesh.Stream(from+side*.14f,bend,to,.82f,Fade(s<0 ? Jade : Sky,.93f*alpha));
                for(int j=0;j<3;j++)
                {
                    float t=.13f+.26f*j;
                    var p=from+path*t+side*(.45f+.51f*Mathf.Sin(Mathf.PI*t)+.4f*(1-alpha));
                    Feather(p-path.normalized*.48f,p+side*.32f,.14f,Fade(j==1 ? Lemon : Jade,alpha),s);
                }
            }
        }

        // Arrows use the camera plane. The lead point remains on the simulated projectile.
        void WindArrow(Vector3 tip,Vector3 direction,float size,Color tint,float alpha=1)
        {
            var along=Vector3.ProjectOnPlane(direction,Front).normalized*size;
            var side=Vector3.Cross(Front,along);
            var shaft=tip-along*.94f;
            var core=Fade(Lemon,alpha);
            mesh.Ribbon(shaft,tip,.096f*size,Fade(Pine,alpha*.82f));
            mesh.Ribbon(shaft,tip,.052f*size,core);
            for(int s=-1;s<=1;s+=2)
            {
                var wing=side*s;
                var end=tip-along*.48f+wing*.24f;
                Feather(end,tip,.19f*size,Fade(tint,alpha),s);
                mesh.Streak(end,tip,.082f*size,core);
                Feather(shaft+wing*.16f,shaft+along*.31f,.097f*size,Fade(tint,alpha),s);
            }
        }

        void FlyingArrow(SkillEffect e,Color light,Color dark)
        {
            bool second=e.Kind==EffectKind.Shot;
            var dir=At(e.End-e.Start,0).normalized;
            var head=At(e.Position,1.13f)+Foreground;
            if(second) head+=Vector3.Cross(Front,dir)*(.52f*Mathf.Sin(Mathf.PI*e.Age/e.Duration));
            float distance=Vec2.Distance(e.Position,e.Start);
            var back=head-dir*Mathf.Min(distance,second ? 2.6f : 4.6f);
            float width=second ? .27f : e.Enhanced ? .74f : .52f;
            var tint=second ? Sky : e.Enhanced ? Honey : light;
            mesh.Stream(back,(head+back)*.5f,head,width*2.1f,Fade(tint,.86f));
            Comet(back,head,width*.66f,tint,dark);
            if(!second)
            {
                var side=Vector3.Cross(Front,dir).normalized*e.Radius;
                float spin=Mathf.Sin(e.Age*26);
                for(int s=-1;s<=1;s+=2)
                {
                    var wing=side*s;
                    mesh.Stream(back-wing*spin,(back+head)*.5f+wing*(1.45f+.68f*spin),head,
                        width*.85f,s<0 ? Jade : tint);
                    if(e.Enhanced)
                        Feather(head-dir*1.86f+wing*1.42f,head-dir*.3f,.34f,s<0 ? Lemon : Sky,s);
                }
            }
            Glow(head-dir*.23f,width*1.22f,Fade(tint,.66f));
            WindArrow(head,dir,second ? .88f : 1.4f,tint);
            PaintedTrail(e.Owner,back,head,width*1.31f,.86f);
            float brushSize = second ? .79f : 1.18f;
            Paint(e.Owner,Painting.Projectile,head,dir,brushSize,brushSize,.98f);
        }

        void ShotTrail(Effect effect,float f)
        {
            bool strong=effect.kind==EffectKind.Gust;
            float alpha=1-f;
            var head=effect.end+Foreground;
            var from=Vector3.Lerp(effect.start+Foreground,head,f*f);
            var path=head-from;
            var middle=(from+head)*.5f;
            var tint=strong ? Honey : Jade;
            mesh.Stream(from,middle,head,(strong ? 1.1f : .58f)*alpha,Fade(tint,.86f*alpha));
            if(strong)
            {
                var side=Vector3.Cross(Front,path).normalized;
                for(int s=-1;s<=1;s+=2)
                    mesh.Stream(from,middle+side*(s*1.08f),head,.49f*alpha,Fade(s<0 ? Jade : Honey,alpha));
            }
            WindArrow(head,path,strong ? 1.19f : .76f,tint,alpha);
            PaintedTrail(effect.caster,from,head,strong ? .65f : .41f,alpha);
            float brushSize = strong ? 1.07f : .73f;
            Paint(effect.caster,Painting.Projectile,head,path,brushSize,brushSize,alpha);
        }

        void WindHit(Effect effect,float f)
        {
            float left=1-f;
            var center=effect.end+Foreground;
            float size=effect.size;
            Glow(center,size*1.28f*left,Fade(Jade,.72f*left));
            Flash(center,size*(.42f+left),.78f+f*.31f,Fade(Lemon,left));
            for(int i=0;i<4;i++)
            {
                var d=Direction(ScreenUp,i*2.4f+.46f);
                var p=center+d*(size*(1.24f-left*left));
                Feather(p-d*(left*.58f),p,.16f*left,Fade(i%2==0 ? Honey : Sky,left));
            }
        }

        static Vector3 Landing(Vector3 focus,float radius,int i)
            => i==6 ? focus : focus+Direction(Vector3.forward,i*Tau/6)*(radius*.72f);

        void Volley(SkillEffect e,Color light,Color dark)
        {
            var area=At(e.End,.11f);
            var focus=At(e.Focus,.16f);
            const float r=MobileHero.VolleyRadius;
            bool final=e.Count==MobileHero.VolleyCount-1;
            bool hostile=e.Owner.Team==Team.Red;
            Color rim=hostile ? Tint(Team.Red) : light;
            Color tint=final ? Honey : hostile ? rim : Jade;
            // Keep tracking range quiet. Only the inner ring is the next damage area.
            mesh.Band(area,e.Radius-.08f,e.Radius,Fade(dark,.74f),rim,StrokePlane.Ground);
            for(int i=0;i<8;i++)
            {
                float a=i*Tau/8+e.Age*.33f;
                mesh.Arc(area,e.Radius-.24f,e.Radius-.09f,a,a+.39f,Fade(rim,0),Fade(rim,.74f),underUnits:true);
            }
            float left=Mathf.Clamp01((e.Next-e.Age)/(e.Count==0 ? MobileHero.FirstVolley : MobileHero.VolleyInterval));
            mesh.Band(focus,0,r,Fade(dark,.04f),Fade(dark,.46f),StrokePlane.Ground);
            mesh.Band(focus,r-.14f,r,tint,hostile ? Shade(Team.Red) : Lemon,StrokePlane.Ground);
            mesh.Band(focus,r-.12f-r*.28f*left,r-.1f,Fade(tint,0),Fade(tint,.65f),StrokePlane.Ground);
            var fall=new Vector3(.76f,4.8f,1.58f);
            for(int i=0;i<7;i++)
            {
                var place=Landing(focus,r,i);
                float scale=i==6 ? 1.42f : .88f;
                var tip=place+fall*(left*(1.48f-.48f*left));
                float alpha=Mathf.Clamp01((1-left)*5);
                var tail=tip+fall*(.39f*scale);
                mesh.Stream(tail,(tail+tip)*.5f,tip,scale*(final ? .68f : .47f),Fade(tint,alpha*.77f));
                WindArrow(tip,-fall,.96f*scale,tint,alpha);
                if (i==6)
                    Paint(e.Owner,Painting.Projectile,tip,-fall,scale,scale,alpha);
            }
        }

        void RainImpact(Effect effect,float f)
        {
            bool final=effect.kind==EffectKind.Windstorm;
            var center=effect.end;
            float left=1-f, r=effect.size;
            float sweep=r*(1-left*left);
            var tint=final ? Honey : effect.caster.Team==Team.Red ? Tint(Team.Red) : Jade;
            mesh.Band(center,Mathf.Max(0,sweep-.48f*left),sweep,Fade(tint,0),Fade(Lemon,left),StrokePlane.HorizontalEffect);
            for(int i=0;i<7;i++)
            {
                var spot=Landing(center,r,i);
                Glow(spot,.78f*left,Fade(tint,.75f*left));
                mesh.Streak(spot,spot+Vector3.up*(left*1.62f),.19f*left,Fade(Lemon,left));
            }
            PaintedBurst(effect.caster,center+Front*.58f,final ? 1.96f : 1.33f,f);
            if(!final) return;
            for(int i=0;i<3;i++)
            {
                float angle=i*Tau/3+f*3.5f;
                var outwards=Direction(Vector3.forward,angle);
                var side=Vector3.Cross(Vector3.up,outwards);
                var tail=center-outwards*r*.75f;
                var crest=center+side*r*1.83f+Vector3.up*(1.26f+f);
                var tip=center+outwards*r*.88f+Vector3.up*(1.16f+f*2.25f);
                mesh.Stream(tail,crest,tip,1.24f*left,Fade(i==1 ? Honey : Jade,left));
                Feather(tip-side*.81f,tip+side*.32f+Vector3.up*.67f,.34f,Fade(Lemon,left));
            }
        }
    }
}
