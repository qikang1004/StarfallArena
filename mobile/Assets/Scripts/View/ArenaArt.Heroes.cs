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
            HeroHead(b,HeroId.Dusk,0x582C8C,0x271946);
            HeroEyes(b,HeroId.Dusk);
            b.FaceCamera(V(0,1.82f,.41f),43);
            HeroCrest(b,HeroId.Dusk);
        }

        static (int suit, int skin, int trim) HeroPalette(HeroId id) => id switch
        {
            HeroId.Ember => (0xCB382F, 0xFF8B32, 0x762445),
            HeroId.Tide => (0x367ADA, 0x4CDEFF, 0x224C9E),
            HeroId.Moss => (0x7C9C41, 0x95A887, 0x374C46),
            HeroId.Dusk => (0x5A35B8, 0xA581FF, 0x30204E),
            _ => throw new System.ArgumentOutOfRangeException(nameof(id))
        };

        // A folded leaf with a lit ridge. Its flat back is visible as the hero turns.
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

        static void HeroOutfit(Batch b, HeroId id, int trim)
        {
            b.Orb(V(0,.71f,-.13f),.46f,.18f,.41f,trim,12,5);
            if (id == HeroId.Ember)
            {
                // The fox tail curls around the left hip, clear of the sword hand.
                b.Stem(V(0,.4f,.06f),V(-.83f,.53f,.22f),.14f,.29f,0xF55121,9);
                b.Stem(V(-.83f,.53f,.22f),V(-1.09f,.8f,.39f),.29f,.24f,0xFF912B,9);
                b.Stem(V(-1.09f,.8f,.39f),V(-1.21f,1.3f,.57f),.24f,0,Cream,9);
            }
            if (id == HeroId.Tide)
                b.Drum(V(0,.19f,-.04f),.49f,.51f,.28f,0x74EEFF,10);
            if (id == HeroId.Dusk)
                Leaf(b,V(-.23f,.7f,0),V(-1.17f,.98f,.68f),.16f,0xFC5EB5,0xCE298B);
        }

        static void HeroWeapon(Batch b, HeroId id, int s)
        {
            Vector3 grip = V(.18f*s,-.23f,-.18f);
            if (id == HeroId.Moss)
            {
                b.Orb(V(.09f*s,.02f,0),.31f,.26f,.28f,0xB8DB49,7,4,0x59782B);
                b.Orb(grip,.34f,.31f,.35f,0xAAB095,7,4,0x425B55);
                b.Orb(grip+V(0,.16f,-.18f),.17f,.11f,.15f,0xE7F982,6,4);
            }
            else if (id == HeroId.Tide && s > 0)
            {
                Vector3 pearl = grip+V(.45f,.63f,.19f);
                b.Stem(grip+V(-.1f,-.15f,-.06f),pearl,.057f,.043f,Gold);
                b.Orb(pearl,.2f,.21f,.2f,0xF9FFFF,10,6,0x5EAEFF);
                for (int i=-1;i<=1;i+=2)
                    b.Stem(pearl+V(0,-.21f,0),pearl+V(.26f*i,.14f,.04f),.099f,0,0x2FB5F9);
            }
            else if (id == HeroId.Dusk || id == HeroId.Ember && s > 0)
            {
                bool fire = id == HeroId.Ember;
                Vector3 guard = grip+V(.16f*s,.033f,-.08f);
                Vector3 blade = fire ? V(.63f,.57f,-.24f) : V(.54f*s,.15f,-.4f);
                b.Stem(grip,guard,.067f,.067f,Ink);
                b.Stem(guard+V(0,-.12f,-.1f),guard+V(0,.12f,.1f),.052f,.052f,Gold);
                b.Stem(guard,guard+blade*.41f,.097f,fire ? .18f : .124f,fire ? Gold : 0xAC7DFF,4);
                b.Stem(guard+blade*.41f,guard+blade,fire ? .18f : .124f,0,fire ? 0xFFEB75 : Cyan,4);
            }
        }

        static void HeroHead(Batch b, HeroId id, int skin, int trim)
        {
            bool stone = id == HeroId.Moss;
            b.Orb(V(0,-.03f,.035f),stone ? .83f : .76f,.69f,.71f,trim,stone ? 8 : 16,8);
            b.Orb(Vector3.zero,stone ? .83f : .749f,.68f,.71f,skin,stone ? 8 : 18,stone ? 5 : 10,trim);
            if (stone)
            {
                b.Orb(V(0,-.065f,-.48f),.67f,.42f,.29f,0x243F3E,8,4);
                b.Orb(V(0,.38f,-.13f),.82f,.32f,.61f,0xBBE452,10,5,0x618F37);
                for (int s=-1;s<=1;s+=2)
                {
                    b.Orb(V(.68f*s,-.17f,-.23f),.23f,.3f,.25f,0xD1CDB1,6,4,0x657C73);
                    b.Stem(V(.035f*s,.23f,-.694f),V(.57f*s,.32f,-.49f),.104f,.16f,0xB9C5A2,5);
                }
                return;
            }
            if (id == HeroId.Dusk)
                b.Orb(V(0,-.07f,-.405f),.648f,.497f,.36f,0x281B50,16,8,0x483676);
            else
                b.Orb(V(0,-.15f,-.395f),.627f,.473f,.338f,id == HeroId.Tide ? 0xDCFCFF : Cream,16,8);
            for (int s=-1;s<=1;s+=2)
            {
                if (id == HeroId.Ember || id == HeroId.Dusk)
                {
                    bool fox = id == HeroId.Ember;
                    Vector3 baseEar = V(.455f*s,.346f,-.084f);
                    Vector3 tip = V((fox ? .84f : .645f)*s,fox ? 1.035f : .91f,-.122f);
                    b.Stem(baseEar,tip,.32f,0,fox ? 0xFF7820 : trim,8);
                    b.Stem(baseEar+V(.026f*s,.03f,-.176f),tip+V(-.03f*s,-.11f,-.054f),
                        .16f,0,fox ? Cream : 0xF989DE,6);
                    if (fox)
                    {
                        b.Stem(V(.42f*s,-.205f,-.37f),V(.926f*s,-.09f,-.35f),.223f,0,Cream,8);
                        b.Stem(V(.13f*s,.116f,-.687f),V(.445f*s,.258f,-.525f),.05f,.055f,trim);
                    }
                    else
                    {
                        for (int i=0;i<2;i++)
                            b.Stem(V(.443f*s,-.16f-.087f*i,-.67f),V(.74f*s,-.1f-.18f*i,-.535f),.024f,.011f,0xF7A5FF);
                    }
                }
                if (id == HeroId.Tide)
                {
                    for (int i=0;i<3;i++)
                        Leaf(b,V(.531f*s,.17f-.13f*i,-.14f),V((1.076f-.078f*i)*s,.556f-.325f*i,-.16f),
                            .169f,0x98FFFF,0x2386E2);
                    b.Orb(V(.591f*s,-.27f,-.44f),.126f,.137f,.129f,White,9,6,0x8EAFEF);
                    b.Orb(V(.42f*s,-.236f,-.638f),.091f,.041f,.033f,0xFF9BBB);
                }
            }
            if (id == HeroId.Tide)
                for (int s=-1;s<=1;s+=2)
                    b.Stem(V(0,-.335f,-.734f),V(.112f*s,-.282f,-.733f),.023f,.017f,trim);
            else
                b.Orb(V(0,-.234f,-.753f),.089f,.058f,.053f,id == HeroId.Dusk ? 0xF691D2 : Ink);
        }

        static void HeroEyes(Batch b, HeroId id)
        {
            for (int s=-1;s<=1;s+=2)
            {
                float x = s*.27f;
                if (id == HeroId.Moss || id == HeroId.Dusk)
                {
                    bool cat = id == HeroId.Dusk;
                    b.Orb(V(x,-.057f,-.721f),cat ? .164f : .095f,.155f,.073f,cat ? Cyan : 0xE1FF74,10,6);
                    if (cat) b.Orb(V(x,-.054f,-.773f),.053f,.136f,.038f,Ink);
                }
                else
                {
                    int iris = id == HeroId.Ember ? Gold : 0x40DAFF;
                    b.Orb(V(x,-.061f,-.698f),.15f,.183f,.09f,Ink,12,8);
                    b.Orb(V(x,-.077f,-.727f),.118f,.15f,.086f,0x191B48,10,6,iris);
                    b.Orb(V(x,-.032f,-.768f),.083f,.104f,.058f,Ink);
                }
                b.Orb(V(x-.041f,.019f,-.81f),.043f,.044f,.021f,White,7,4);
            }
        }

        static void HeroCrest(Batch b, HeroId id)
        {
            switch (id)
            {
                case HeroId.Ember:
                    Leaf(b,V(0,-.37f,-.66f),V(-.23f,.34f,-.17f),.211f,0xFFEA62,0xFFB821);
                    Leaf(b,V(.063f,-.228f,-.579f),V(.26f,.213f,-.2f),.156f,0xFFF380,0xFFB423);
                    break;
                case HeroId.Tide:
                    for (int i=-2;i<=2;i++)
                        Leaf(b,V(0,-.327f,-.67f),V(.304f*i,.42f-.099f*i*i,-.26f),.184f,
                            i%2==0 ? 0xFFFCEA : 0xFAB6BE,0xF381A3);
                    b.Orb(V(0,-.247f,-.663f),.142f,.14f,.129f,White,10,6,0x95EFFA);
                    break;
                case HeroId.Moss:
                    b.Stem(V(0,-.05f,-.08f),V(0,.23f,-.075f),.062f,.048f,0x427C35);
                    Leaf(b,V(0,.17f,-.084f),V(-.595f,.415f,-.12f),.189f,0xDFF85D,0x65B633);
                    Leaf(b,V(0,.17f,-.084f),V(.473f,.574f,-.12f),.191f,0xF2FF6D,0x7BCD3A);
                    break;
                case HeroId.Dusk:
                    Leaf(b,V(0,-.409f,-.712f),V(0,.275f,-.49f),.212f,0xFFE585,Gold);
                    Leaf(b,V(0,-.329f,-.735f),V(0,.147f,-.592f),.124f,0xFAABFF,0xBC39D2);
                    break;
            }
        }
    }
}
