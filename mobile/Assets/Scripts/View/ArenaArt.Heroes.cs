using Starfall.Mobile.Core;
using UnityEngine;

namespace Starfall.Mobile.View
{
    public sealed partial class ArenaArt
    {
        static void Anchor(Batch b, bool red)
        {
            int edge = red ? Red : Blue;
            b.Shadow(.63f);
            b.Drum(Vector3.zero,.16f,.5f,.43f,Ink,8);
            b.Drum(V(0,.14f,0),.09f,.47f,.47f,Gold,8);
            b.Drum(V(0,.23f,0),.24f,.38f,.12f,edge,8);
            b.FaceCamera(V(0,.85f,0),50);
            b.Orb(Vector3.zero,.49f,.49f,.105f,edge,14,5,Ink);
            b.Star(V(0,.02f,-.12f),.51f);
        }

        // Built along local X from -1 to 1. Only the length scales to fit the actual wall.
        static void Rampart(Batch b, bool red)
        {
            const float width = SummonedUnit.WallThickness;
            int glow = red ? 0xFF8354 : 0xC0FF6A;
            for (int i=-1; i<=1; i++)
            {
                float x = i*.65f, h = i==0 ? 1.28f : i<0 ? 1.03f : .91f;
                var basePoint=V(x,0,0);
                b.Orb(basePoint+V(0,h*.43f,0),.39f,h*.72f,width,0x9B9986,6,4,0x3E485A);
                b.Orb(basePoint+V(0,h,0),.34f,.2f,width,0xCCD2A9,6,3,0x7C806B);
                b.Orb(basePoint+V(0,h+.12f,0),.26f,.097f,width*.7f,0xA7CE44,6,3,0x577348);
                b.Stem(basePoint+V(-.12f,h*.39f,-width),basePoint+V(.15f,h*.78f,-width),.045f,.014f,glow,4);
            }
            b.Orb(V(0,1.35f,0),.15f,.26f,.17f,glow,5,3,red ? Red : 0x6DB554);
        }

        // One mesh for the decoy. A dark silhouette and lit eyes distinguish it from the real hero.
        static void ShadowDouble(Batch b, bool red)
        {
            b.Shadow(.7f);
            b.Drum(V(0,.18f,-.1f),.6f,.46f,.33f,0x321E65);
            for (int s=-1; s<=1; s+=2)
            {
                b.Orb(V(.24f*s,.13f,-.19f),.2f,.15f,.23f,0x372050);
                b.Stem(V(.34f*s,.7f,-.1f),V(.6f*s,.47f,-.27f),.17f,.13f,0x7B44D1);
                b.Stem(V(.6f*s,.47f,-.27f),V(1.2f*s,.62f,-.61f),.126f,0,red ? Red : 0xC78CFF,4);
            }
            b.FaceCamera(V(0,1.38f,0),43);
            b.Orb(V(0,-.03f,.035f),.76f,.69f,.71f,0x271946,16,8);
            b.Orb(Vector3.zero,.749f,.68f,.71f,0x582C8C,18,10,0x271946);
            b.Orb(V(0,-.07f,-.405f),.648f,.497f,.36f,0x281B50,16,8,0x483676);
            for (int s=-1;s<=1;s+=2)
            {
                var baseEar = V(.455f*s,.346f,-.084f);
                var tip = V(.641f*s,1.007f,-.122f);
                b.Stem(baseEar,tip,.32f,0,0x271946,8);
                b.Stem(baseEar+V(.026f*s,.03f,-.176f),tip+V(-.03f*s,-.11f,-.054f),.16f,0,0xF989DE,6);
                Leaf(b,V(.343f*s,.211f,-.658f),V(.777f*s,.346f,-.388f),.089f,0xAA7CF9,0x5624A7);
                for (int i=0;i<2;i++)
                    b.Stem(V(.443f*s,-.16f-.087f*i,-.67f),V(.832f*s,-.085f-.206f*i,-.452f),.027f,.009f,0xF7A5FF);
                float x = s*.27f;
                b.Orb(V(x,-.057f,-.721f),.17f,.16f,.073f,0x18A1F9,10,6,0xA6FFF4);
                b.Orb(V(x,-.054f,-.773f),.053f,.136f,.038f,Ink);
                b.Stem(V(.337f*s,.044f,-.774f),V(.526f*s,.128f,-.654f),.052f,0,Cyan);
                b.Orb(V(x-.041f,.019f,-.81f),.043f,.044f,.021f,White,7,4);
            }
            b.Orb(V(0,-.234f,-.753f),.089f,.058f,.053f,0xF691D2);
            b.FaceCamera(V(0,1.82f,.41f),43);
            Leaf(b,V(0,-.409f,-.712f),V(0,.275f,-.49f),.212f,0xFFE585,Gold);
            Leaf(b,V(0,-.329f,-.735f),V(0,.147f,-.592f),.124f,0xFAABFF,0xBC39D2);
        }

        static void Leaf(Batch b, Vector3 root, Vector3 tip, float width, int light, int shade)
        {
            Vector3 d = tip - root;
            Vector3 cross = V(d.y,-d.x,0).normalized * width;
            Vector3 mid = root + d * .43f;
            Vector3 left = mid - cross, right = mid + cross, ridge = mid + Vector3.back * (.57f * width);
            b.Face(root,left,ridge,light);
            b.Face(left,tip,ridge,light);
            b.Face(tip,right,ridge,shade);
            b.Face(right,root,ridge,shade);
            b.Quad(root,right,tip,left,shade);
        }

    }
}
