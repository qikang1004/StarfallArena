using UnityEngine;

namespace Starfall.Mobile.View
{
    public sealed partial class ArenaArt
    {
        const int Brass = 0xED9F41, Sunlight = 0xFFE29A;
        const int Stone = 0xD3C9BA, StoneEdge = 0xFFF0CA, Slate = 0x535D78;

        // Triangular reflections run across the facets, with a deep colour at the socket.
        static void Crystal(Batch b, Vector3 foot, Vector3 axis, float radius, bool red = false)
        {
            int deep = red ? 0xA21B48 : 0x20439A, body = red ? 0xF22A4B : 0x2678EE;
            int light = red ? 0xFF895F : 0x4FD8FF, shine = red ? 0xFFDBAE : 0xCEFFFF;
            var rotation = Quaternion.FromToRotation(Vector3.up,axis.normalized);
            var tip = foot + axis;
            const int sides = 6;
            for (int i = 0; i < sides; i++)
            {
                var u = rotation * Radial(Tau*i/sides) * radius;
                var v = rotation * Radial(Tau*(i+1)/sides) * radius;
                var a = foot + axis*.24f + u*.81f;
                var c = foot + axis*.24f + v*.81f;
                var d = foot + axis*(i%2 == 0 ? .68f : .59f) + u;
                var e = foot + axis*(i%2 == 0 ? .59f : .68f) + v;
                b.Face(foot,a,c,deep);
                b.Face(a,d,c,i%2 == 0 ? body : deep);
                b.Face(d,e,c,i%3 == 0 ? body : light);
                var gleam = Vector3.Lerp((d+e)*.5f,tip,.38f) + (u+v)*.042f;
                b.Face(d,tip,gleam,i%3 == 0 ? shine : light);
                b.Face(gleam,tip,e,i%2 == 0 ? light : body);
                b.Face(d,gleam,e,i%3 == 1 ? shine : body);
            }
        }

        // An open, chamfered gold orbit. Its pitch exposes the front clasp at the game angle.
        static void Orbit(Batch b, float y, float radius, float depth, float pitch)
        {
            const int sides = 24;
            Vector3 Point(int i, float r, float h)
            {
                var v = Radial(i*Tau/sides);
                return V(v.x*r*radius,y+pitch*v.z+h,v.z*r*depth);
            }
            for (int i = 0; i < sides; i++)
            {
                int j = i+1;
                b.Quad(Point(i,1,-.09f),Point(i,1,0),Point(j,1,0),Point(j,1,-.09f),Bronze);
                b.Quad(Point(i,1,0),Point(i,.96f,.05f),Point(j,.96f,.05f),Point(j,1,0),Brass);
                b.Quad(Point(i,.96f,.05f),Point(i,.83f,.05f),Point(j,.83f,.05f),Point(j,.96f,.05f),
                    i%6 < 2 ? Cream : Sunlight);
                b.Quad(Point(i,.83f,.05f),Point(i,.83f,-.09f),Point(j,.83f,-.09f),Point(j,.83f,.05f),Brass);
                b.Quad(Point(i,.83f,-.09f),Point(i,1,-.09f),Point(j,1,-.09f),Point(j,.83f,-.09f),Bronze);
            }
        }

        static void Pennant(Batch b, Vector3 mount, int side, int color, int dark)
        {
            b.Drum(mount - Vector3.up*.15f,.18f,.163f,.2f,Brass,8);
            b.Drum(mount + Vector3.up*.025f,.063f,.197f,.156f,Sunlight,8);
            var point = mount + V(side*.079f,-1.02f,-.15f);
            for (int i = 0; i < 4; i++)
            {
                var a = Radial(i*Tau/4);
                var c = Radial((i+1)*Tau/4);
                var p = mount + V(0,-.115f,0);
                var q = mount + V(side*.025f,-.72f,-.13f);
                var u = V(a.x*.167f,0,a.z*.079f);
                var v = V(c.x*.167f,0,c.z*.079f);
                int enamel = i%2 == 0 ? color : dark;
                var hem = q-Vector3.up*.065f;
                b.Quad(q+u,p+u,p+v,q+v,enamel);
                b.Quad(hem+u*.91f,q+u,q+v,hem+v*.91f,Sunlight);
                b.Face(point,hem+u*.91f,hem+v*.91f,enamel);
            }
        }

        static void Fortress(Batch b, bool red, bool home, bool shadow = true)
        {
            int enamel = red ? 0xEA3744 : 0x326CE1, dark = red ? 0x982139 : 0x293F8F;
            int light = red ? 0xFF875E : 0x60CAFF;
            float r = home ? 1.54f : 1.1f;
            if (shadow) b.Shadow(r*1.45f);
            b.Drum(Vector3.zero,.18f,r,r*.94f,Slate,12);
            b.Drum(V(0,.17f,0),.09f,r*.95f,r*.90f,StoneEdge,12);
            b.Drum(V(0,.25f,0),.105f,r*.88f,r*.82f,dark,12);
            b.Drum(V(0,.35f,0),.055f,r*.82f,r*.78f,Brass,12);
            b.Drum(V(0,.40f,0),.16f,r*.71f,r*.56f,Stone,12);
            b.Drum(V(0,.55f,0),.077f,r*.60f,r*.59f,Sunlight,12);

            // Splayed enamel buttresses leave stone visible between the vertical ribs.
            float deck = home ? .92f : 1.28f;
            b.Drum(V(0,.61f,0),deck-.61f,r*.51f,r*.32f,dark,12);
            for (int i = 0; i < 8; i++)
            {
                var d = Radial(i*Tau/8);
                var foot = d*(.74f*r) + Vector3.up*.22f;
                var shoulder = d*(.34f*r) + Vector3.up*deck;
                b.Stem(foot,shoulder,.154f*r,.084f*r,i%2 == 0 ? enamel : StoneEdge,5);
                b.Stem(foot+d*.15f*r,shoulder+d*.076f*r,.049f*r,.026f*r,Brass,5);
                if (i%2 == 0)
                {
                    var socket = d*(r*.91f) + V(0,.12f,0);
                    b.Drum(socket,.159f,r*.184f,r*.141f,Stone,6);
                    b.Drum(socket+V(0,.15f,0),.056f,r*.142f,r*.124f,Sunlight,6);
                    if (home) Crystal(b,socket+V(0,.17f,0),d*.20f+V(0,.82f,0),.167f,red);
                    else b.Drum(socket+V(0,.20f,0),.131f,.101f,0,enamel,4);
                }
                else Leaves(b,d*(r*.97f)+V(0,.04f,0),.37f*r,i,6);
            }
            var crest = V(0,.41f,-r*.86f);
            b.Orb(crest,.19f*r,.28f,.112f,Brass,4,4,Bronze);
            b.Orb(crest+V(0,.012f,-.045f),.135f*r,.203f,.094f,Sunlight,4,4,Brass);
            b.Orb(crest+V(0,.022f,-.09f),.085f*r,.126f,.071f,light,4,4,enamel);
            b.Drum(V(0,deck-.086f,0),.18f,.355f*r,.59f*r,Bronze,12);
            b.Drum(V(0,deck+.09f,0),.073f,.59f*r,.56f*r,Sunlight,12);
            b.Drum(V(0,deck+.158f,0),.056f,.512f*r,.507f*r,enamel,12);
            b.Disc(V(0,deck+.22f,0),.422f*r,.422f*r,light,12);

            float crown = home ? 2.12f : 2.23f;
            float radius = home ? 1.44f : 1.06f;
            Crystal(b,V(0,deck+.19f,0),Vector3.up*(home ? 2.42f : 1.68f),home ? .76f : .455f,red);
            Orbit(b,crown,radius,home ? .99f : .674f,.115f);
            if (home) Orbit(b,1.57f,1.23f,.94f,-.18f);
            for (int side = -1; side <= 1; side += 2)
            {
                var p = V(side*radius*.93f,crown,0);
                Pennant(b,p,side,enamel,dark);
                var fin = V(side*radius*.77f,crown+.44f,.12f);
                Plume(b,p,p+V(-.07f*side,.31f,0),fin,.10f,Sunlight,Bronze,Vector3.back);
                if (home)
                {
                    var start = V(.64f*side,.61f,-.19f);
                    Plume(b,start,V(1.86f*side,1.11f,0),V(1.78f*side,2.08f,.22f),.26f,StoneEdge,Brass,Vector3.back);
                    Plume(b,start,V(1.56f*side,1.23f,-.23f),V(1.95f*side,1.46f,0),.154f,light,dark,Vector3.back);
                }
            }
            b.FaceCamera(V(0,crown-.10f,home ? -1.01f : -.69f),32);
            b.Orb(Vector3.zero,.227f,.222f,.097f,Bronze,8,4);
            b.Star(V(0,0,-.079f),.225f);
        }
    }
}
