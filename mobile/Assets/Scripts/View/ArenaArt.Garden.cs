using UnityEngine;

namespace Starfall.Mobile.View
{
    public sealed partial class ArenaArt
    {
#if UNITY_EDITOR
        // Standalone copies keep their CPU data for authoring. Contact shadows depend on the
        // arena's world coordinates and belong only to the runtime structures.
        public static System.Collections.Generic.IEnumerable<Mesh> EnvironmentMeshes()
        {
            foreach (bool red in new[] { false, true })
            foreach (bool home in new[] { false, true })
            {
                var b = new Batch();
                Fortress(b,red,home,false);
                yield return b.Finish((red ? "Red" : "Blue") + (home ? "Core" : "Tower"),false);
            }
            var bridge = new Batch();
            Bridge(bridge,Vector3.up*.045f);
            yield return bridge.Finish("CrystalBridge",false);
            var bush = new Batch();
            GardenBush(bush,Vector3.zero,1);
            yield return bush.Finish("GardenBush",false);
            var rock = new Batch();
            MossRock(rock,Vector3.zero,1);
            yield return rock.Finish("MossRock",false);
            var bank = new Batch();
            Riverbank(bank,Vector3.zero,1);
            yield return bank.Finish("CrystalRiverbank",false);
        }
#endif

        // A plump folded leaf has a bright midrib, a dark root and a torn silhouette.
        static void Leaves(Batch b, Vector3 p, float r, float turn, int count)
        {
            for (int i = 0; i < count; i++)
            {
                var d = Radial(turn + Tau*i/count);
                var side = Vector3.Cross(d,Vector3.up)*r*.235f;
                var middle = p + (d*.46f + Vector3.up*(i%2 == 0 ? .39f : .51f))*r;
                var ridge = middle + Vector3.up*(r*.14f);
                var tip = p + (d*(i%3 == 0 ? 1.08f : .84f) + Vector3.up*(i%2 == 0 ? .32f : .68f))*r;
                b.Face(p,middle+side,ridge,0x26733C);
                b.Face(middle+side,tip,ridge,i%2 == 0 ? 0x66A832 : 0x7CBF3B);
                b.Face(tip,middle-side,ridge,i%3 == 0 ? 0xC6E65C : 0xA4D941);
                b.Face(middle-side,p,ridge,0x4C9B37);
            }
        }

        static void GardenBush(Batch b, Vector3 p, int side)
        {
            b.Disc(p,1.26f,.75f,0x265F4B);
            for (int i = -2; i <= 2; i++)
            {
                float r = .63f - Mathf.Abs(i)*.105f;
                var c = p+V(i*.42f*side,.11f,i%2 == 0 ? .074f : -.085f);
                b.Orb(c+Vector3.up*(r*.28f),r*1.05f,r*.57f,r, i%2 == 0 ? 0x95D53B : 0x5DB333,7,4,0x155E48);
                Leaves(b,c+Vector3.up*(r*.42f),r,i*1.34f,8);
                Leaves(b,c+V(.04f,.02f,-r*.76f),r*.62f,i,6);
            }
            b.Orb(p+V(-.32f*side,.069f,-.64f),.28f,.14f,.19f,Stone,6,3,Slate);
            for (int j = 0; j < 3; j++)
            {
                var bud = p+V((.61f+.17f*j)*side,.28f+(j%2)*.09f,-.54f+.17f*j);
                b.Orb(bud,.119f,.143f,.115f,j == 1 ? 0x97DFFF : 0x8991FF,6,3,0x4D4FB9);
            }
            Landscape.Flower(b,p+V(-.62f*side,.38f,-.34f),0xFFF5AD);
        }

        // Uneven shoulders and slanted split planes keep the bank distinct from rounded shrubs.
        static void Boulder(Batch b, Vector3 p, Vector3 size, float rotation, bool moss)
        {
            const int edges = 7;
            Vector3 Rim(int i, float level, float width)
            {
                var v = Radial(rotation+i*Tau/edges);
                float k = width*(i%3 == 0 ? 1.08f : .95f);
                return p + Vector3.Scale(size,V(v.x*k+.12f*level,
                    level*(.92f+.13f*v.x+.067f*v.z),v.z*k));
            }
            for (int i = 0; i < edges; i++)
            {
                int j = (i+1)%edges;
                var a = Rim(i,-.04f,1);
                var c = Rim(j,-.04f,1);
                var d = Rim(i,i%2 == 0 ? .61f : .74f,.88f);
                var e = Rim(j,j%2 == 0 ? .61f : .74f,.88f);
                var top = Rim(i,1,.57f);
                var next = Rim(j,1,.57f);
                b.Face(a,d,c,i%2 == 0 ? 0x787985 : 0x616981);
                b.Face(c,d,e,i%3 == 0 ? 0x918D90 : 0xABA29B);
                b.Quad(d,top,next,e,i%3 == 0 ? 0xC4AE91 : Stone);
                b.Face(top,p+Vector3.up*size.y,next,i%2 == 0 ? 0xE0D5BD : 0xD1C0A3);
                if (!moss) continue;
                var lip = Rim(i,1.061f,.64f);
                var edge = Rim(j,1.061f,.64f);
                b.Face(lip,p+Vector3.up*size.y*1.07f,edge,i%3 == 1 ? 0xA1CD41 : 0x8DB840);
                var drip = Rim(i,i%3 == 0 ? .41f : .77f,1);
                var end = Rim(j,j%3 == 0 ? .41f : .77f,1);
                if (i != 4 && i != 5) b.Quad(drip,lip,edge,end,i%2 == 0 ? 0x5A982F : 0x74B236);
            }
        }

        static void Outcrop(Batch b, Vector3 p, float size, int side)
        {
            Crystal(b,p,V(-.17f*side,.96f,.08f)*size,.235f*size);
            Crystal(b,p+V(.14f*side,0,-.06f)*size,V(.265f*side,.62f,.064f)*size,.155f*size);
            Crystal(b,p+V(-.21f*side,0,-.05f)*size,V(-.27f*side,.47f,-.09f)*size,.128f*size);
        }

        static void MossRock(Batch b, Vector3 p, int side)
        {
            b.Disc(p,1.58f,.94f,0x315C49);
            Boulder(b,p+V(.13f*side,0,.17f),V(1.04f,1.02f,.81f),.16f,true);
            Boulder(b,p+V(-.82f*side,0,-.31f),V(.76f,.48f,.58f),.42f,false);
            Boulder(b,p+V(1.02f*side,0,-.11f),V(.51f,.57f,.54f),-.25f,true);
            Outcrop(b,p+V(-.94f*side,.36f,-.27f),.69f,side);
            Leaves(b,p+V(.06f*side,.85f,.25f),.51f,.7f,8);
            Leaves(b,p+V(.24f*side,.04f,-.58f),.67f,0,9);
            Leaves(b,p+V(-1.21f*side,.031f,.08f),.55f,.63f,7);
            Landscape.Flower(b,p+V(.53f*side,.27f,-.85f),0xFFF6D1);
        }

        static void Riverbank(Batch b, Vector3 p, int side)
        {
            b.Disc(p,1.27f,1.09f,0x346D59);
            Boulder(b,p+V(.24f*side,0,.21f),V(.94f,.74f,.88f),.58f,false);
            Boulder(b,p+V(-.65f*side,0,.14f),V(.71f,.44f,.84f),-.26f,true);
            Boulder(b,p+V(.45f*side,0,-.54f),V(.61f,.33f,.51f),.12f,true);
            Outcrop(b,p+V(-.47f*side,.34f,.13f),.87f,side);
            for (int i = 0; i < 6; i++)
            {
                var v = Radial(Tau*i/6+.13f);
                var q = p+V(v.x*1.09f,.024f,v.z*.86f);
                Leaves(b,q,i%2 == 0 ? .61f : .45f,i,7);
                if (i%2 == 0) Landscape.Flower(b,q+V(0,.19f,-.08f),0xFFF3AE);
                else b.Orb(q+v*.34f,.25f,.155f,.19f,0xCAC5B2,6,3,Slate);
            }
        }

        static void Bridge(Batch b, Vector3 p, bool paintedRails = false)
        {
            // The same 13 planks and two thresholds as bake_garden.py. The top sits
            // between the projected floor and the units' contact shadows.
            for (int i = -6; i <= 6; i++)
            {
                float x = i*.49f;
                float left = i == -6 ? -3.31f : x-.239f;
                float right = i == 6 ? 3.31f : x+.239f;
                var a = p+V(left,-.035f,-2.12f);
                var c = p+V(left,-.035f,2.12f);
                var d = p+V(right,-.035f,2.12f);
                var e = p+V(right,-.035f,-2.12f);
                var shade = new Color32(255,255,255,64);
                int start = b.Vertex(a,Vector3.up,shade);
                b.Vertex(c,Vector3.up,shade);
                b.Vertex(d,Vector3.up,shade);
                b.Vertex(e,Vector3.up,shade);
                b.Tri(start,start+1,start+2);
                b.Tri(start,start+2,start+3);
                var h = Vector3.up*.26f;
                b.Quad(a-h,a,e,e-h,0x86442B);
                b.Quad(d-h,d,c,c-h,0x86442B);
                b.Quad(c-h,c,a,a-h,0x653C38);
                b.Quad(e-h,e,d,d-h,0x653C38);
                b.Quad(a-h,e-h,d-h,c-h,0x522F2C);
            }
            if (paintedRails) return;
            for (int s = -1; s <= 1; s += 2)
            {
                var mid = p+V(0,.078f,2.03f*s);
                var span = Vector3.right*2.73f;
                b.Stem(mid-span,mid+span,.162f,.162f,0x955434,8);
                var rail = mid+Vector3.up*.15f;
                b.Stem(rail-span,rail+span,.074f,.074f,Brass,6);
                for (int j = -2; j <= 2; j++)
                {
                    var clamp = mid+Vector3.right*(1.02f*j);
                    b.Stem(clamp-Vector3.right*.076f,clamp+Vector3.right*.076f,.19f,.19f,Sunlight,8);
                }
                b.Drum(rail,.099f,.28f,.219f,Bronze,4);
                b.Drum(rail+Vector3.up*.092f,.035f,.225f,.21f,Sunlight,4);
                b.Drum(rail+Vector3.up*.124f,.086f,.139f,0,0x48B5F5,4);
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    var post = p+V(2.79f*sign,0,2.02f*s);
                    b.Drum(post-Vector3.up*.45f,.49f,.486f,.427f,Slate,8);
                    b.Drum(post+Vector3.up*.031f,.134f,.449f,.403f,Stone,8);
                    b.Drum(post+Vector3.up*.161f,.24f,.356f,.281f,0x496592,8);
                    b.Drum(post+Vector3.up*.393f,.112f,.314f,.383f,Bronze,8);
                    b.Drum(post+Vector3.up*.5f,.071f,.382f,.316f,Sunlight,8);
                    b.Disc(post+Vector3.up*.578f,.248f,.248f,0x1F5189,8);
                    Crystal(b,post+Vector3.up*.531f,V(0,.642f,0),.227f);
                    Leaves(b,post+V(.13f*sign,.024f,.312f*s),.47f,sign,7);
                }
            }
        }
    }
}
