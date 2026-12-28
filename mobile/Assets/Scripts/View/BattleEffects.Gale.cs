using Starfall.Mobile.Core;
using UnityEngine;
using static Starfall.Mobile.View.SpellMesh;

namespace Starfall.Mobile.View
{
    public sealed partial class BattleEffects
    {
        static readonly Color Sky = new Color32(92,213,255,255);

        // Draw the point, shaft and two fletchings in the camera plane so an arrow
        // stays legible even when its world direction is nearly vertical on screen.
        void WindArrow(Vector3 tip,Vector3 direction,float size,Color tint,float alpha=1)
        {
            var along=Vector3.ProjectOnPlane(direction,Front).normalized*size;
            var side=Vector3.Cross(Front,along);
            var shaft=tip-along*.94f;
            var core=Fade(Lemon,alpha);
            mesh.Ribbon(shaft,tip,.069f*size,core);
            for(int sign=-1;sign<=1;sign+=2)
            {
                var wing=side*sign;
                mesh.Streak(tip,tip-along*.43f+wing*.18f,.135f*size,Fade(tint,alpha));
                mesh.Ribbon(tip,tip-along*.28f+wing*.13f,.057f*size,core);
                mesh.Streak(shaft-along*.15f+wing*.14f,shaft+along*.24f,.103f*size,Fade(tint,alpha));
            }
        }

        void DrawBow(MobileHero hero,Color light,float time)
        {
            float charge=hero.Charge;
            var tip=view.MotionOf(hero).ArrowTip+Foreground;
            var pivot=At(hero.Position,.15f);
            Color energy=charge>=1 ? Gold : Sky;
            mesh.Arc(pivot,1.11f,1.23f,0,Tau*charge,light,energy);
            for(int i=0;i<3;i++)
            {
                float start=i*Tau/3+time*(3+charge);
                float radius=1.55f-.27f*charge;
                mesh.Arc(pivot,radius-.13f,radius,start,start+1.2f,Fade(light,0),light);
                Vector3 prev=tip+Direction(ScreenUp,start)*1.21f;
                for(int j=1;j<=8;j++)
                {
                    float f=j/8f;
                    var pos=tip+Direction(ScreenUp,start+f*1.93f)*(1.21f-f);
                    mesh.Streak(prev,pos,.05f+.09f*f,Fade(i==1 ? Sky : light,f),.5f);
                    prev=pos;
                }
            }
            float glow=.35f+charge*.43f;
            mesh.Halo(tip,glow,light);
            mesh.Star(tip,glow*.52f,time*3,Lemon,energy,4);
        }

        void WindMark(Unit target,Color light,float time)
        {
            // Keep the emblem above the health bar, including on short minions.
            var top=view.MarkPosition(target)+Front*.42f;
            var center=top+ScreenUp*(.045f*Mathf.Sin(time*5));
            mesh.Halo(center,.61f,Fade(light,.58f));
            mesh.Band(center,.2f,.31f,light,Fade(Sky,.42f));
            mesh.Star(center,.244f,Mathf.PI*.5f,Lemon,Gold,2);
            for(int s=-1;s<=1;s+=2)
            {
                var wing=Vector3.right*s;
                for(int j=0;j<3;j++)
                {
                    var a=center+wing*(.64f-j*.116f)+ScreenUp*(.33f-j*.19f);
                    var b=center+wing*.18f-ScreenUp*(.018f+j*.085f);
                    mesh.Streak(a,b,.14f,j==0 ? Lemon : light);
                }
            }
        }

        void WindTrail(Vector3 from,Vector3 to,float alpha)
        {
            var across=Vector3.Cross(Vector3.up,to-from).normalized;
            for(int i=-1;i<=1;i++)
            {
                var drift=across*i;
                var tail=from+drift*.27f;
                for(int j=1;j<=8;j++)
                {
                    float f=j/8f;
                    var p=Vector3.Lerp(from,to,f)+drift*(.27f+.52f*Mathf.Sin(f*Mathf.PI));
                    p.y+=.24f*Mathf.Sin(f*Mathf.PI);
                    mesh.Ribbon(tail,p,i==0 ? .29f : .13f,Fade(i==0 ? Sky : Mint,alpha*f*.83f),true);
                    if (i!=0 && (j==3 || j==6)) mesh.Streak(p+drift*.41f+(from-to)*.09f,p,.21f,Fade(Lemon,alpha));
                    tail=p;
                }
            }
        }

        void FlyingArrow(SkillEffect e,Color light,Color dark)
        {
            bool second=e.Kind==EffectKind.Shot;
            var dir=At(e.End-e.Start,0).normalized;
            float distance=Vec2.Distance(e.Position,e.Start);
            var head=At(e.Position,1.13f)+Foreground;
            if(second) head+=Vector3.Cross(Front,dir)*(.52f*Mathf.Sin(Mathf.PI*e.Age/e.Duration));
            var back=head-dir*Mathf.Min(distance,second ? 2.6f : 3.8f);
            float width=second ? .21f : e.Enhanced ? .63f : .42f;
            Comet(back,head,width,second ? Sky : light,dark);
            if(!second)
            {
                var side=Vector3.Cross(Vector3.up,dir)*e.Radius;
                for(int i=-1;i<=1;i+=2)
                    mesh.Streak(back+side*i,head+side*(.43f*i),.14f,e.Enhanced ? Gold : Sky);
            }
            mesh.Halo(head,width*1.6f,light);
            WindArrow(head,dir,second ? .81f : 1.34f,e.Enhanced ? Gold : Sky);
        }

        void ShotTrail(Effect effect,float f)
        {
            bool strong=effect.kind==EffectKind.Gust;
            float alpha=1-f;
            var head=effect.end+Foreground;
            var from=Vector3.Lerp(effect.start+Foreground,head,f*f);
            var path=head-from;
            Comet(from,head,(strong ? .52f : .22f)*alpha,Fade(effect.color,alpha),effect.shade);
            if(strong)
            {
                var side=Vector3.Cross(Front,path).normalized;
                for(int s=-1;s<=1;s+=2)
                {
                    var prev=from;
                    for(int i=1;i<=16;i++)
                    {
                        float t=i/16f;
                        var p=from+path*t+side*(s*.55f*Mathf.Sin(t*Tau)*Mathf.Sin(t*Mathf.PI));
                        mesh.Ribbon(prev,p,.1f*alpha,Fade(s<0 ? Gold : Sky,alpha));
                        prev=p;
                    }
                }
            }
            WindArrow(head,path,strong ? 1.27f : .8f,strong ? Gold : Sky,alpha);
        }

        void RainImpact(Effect effect,float f)
        {
            Shockwave(effect,f);
            float remaining=1-f;
            for(int i=0;i<7;i++)
            {
                var spot=effect.end+Direction(Vector3.forward,i*Tau/6)*(i==6 ? 0 : effect.size*.72f);
                mesh.Streak(spot+Vector3.up*(remaining*.94f),spot,.17f*remaining,Fade(Sky,remaining));
                mesh.Star(spot,.24f*remaining,1.57f,Lemon,effect.color,4);
            }
            if(effect.kind!=EffectKind.Windstorm) return;
            for(int i=0;i<3;i++)
            {
                float angle=i*Tau/3+f*5;
                var prev=effect.end+Direction(Vector3.forward,angle)*effect.size*.32f;
                for(int j=1;j<=22;j++)
                {
                    float t=j/22f;
                    var p=effect.end+Direction(Vector3.forward,angle+t*4.8f)*(effect.size*(.32f+.68f*t))
                        +Vector3.up*(t*(1.45f+1.39f*f));
                    mesh.Ribbon(prev,p,.05f+.22f*t,Fade(i==1 ? Sky : effect.color,remaining*(1-.52f*t)));
                    if(j%6==0) mesh.Star(p,.18f*remaining,angle,Lemon,Gold,4);
                    prev=p;
                }
            }
        }
    }
}
