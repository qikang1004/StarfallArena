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
            HeroId.Ember => (0xC92D23, 0xFF692C, 0x651C26),
            HeroId.Tide => (0x338AB9, 0x78DEED, 0x174A73),
            HeroId.Moss => (0x708754, 0xB7AD92, 0x303D39),
            HeroId.Dusk => (0x4C4372, 0x81659F, 0x241E3C),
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
            switch (id)
            {
                case HeroId.Ember:
                    // A swept brush with a pale tip on the side opposite the sabre.
                    Lock(b,V(-.18f,.437f,.137f),V(-1.23f,.23f,.171f),V(-1.32f,1.295f,.45f),
                        .32f,0xFF932A,0xB31E24);
                    Lock(b,V(-1.081f,.669f,.318f),V(-1.38f,1.02f,.464f),V(-1.233f,1.53f,.49f),
                        .197f,0xFFEB91,0xFE7030);
                    Plume(b,V(-.757f,.455f,.211f),V(-1.156f,.69f,.141f),V(-1.487f,.932f,.132f),
                        .117f,0xFFD354,0xEE3822,Vector3.back);
                    b.Star(V(0,.557f,-.548f),.129f);
                    break;
                case HeroId.Tide:
                    b.Drum(V(0,.184f,-.06f),.481f,.485f,.278f,0x3589B8,10);
                    for (int s=-1;s<=1;s+=2)
                        Plume(b,V(0,.621f,-.51f),V(.285f*s,.253f,-.522f),V(.684f*s,.244f,-.331f),
                            .164f,0xAFF6F7,0x246FA2,Vector3.back);
                    b.Orb(V(0,.537f,-.551f),.119f,.114f,.088f,White,8,5,0xF5789A);
                    break;
                case HeroId.Moss:
                    Leaf(b,V(-.018f,.461f,-.554f),V(-.404f,.72f,-.267f),.131f,0xD4ED52,0x64972C);
                    Leaf(b,V(0,.449f,-.554f),V(.332f,.696f,-.338f),.118f,0x9AD735,0x517928);
                    break;
                case HeroId.Dusk:
                    // Split scarf trails behind the off-hand while the knives move with the wrists.
                    Plume(b,V(-.233f,.678f,0),V(-1.094f,.302f,.384f),V(-1.348f,1.042f,.708f),
                        .166f,0xDA75B5,0x612551,Vector3.back);
                    Plume(b,V(-.164f,.628f,.085f),V(-.972f,.249f,.337f),V(-1.256f,.519f,.424f),
                        .103f,0xB85098,0x502040,Vector3.back);
                    b.Orb(V(0,.597f,-.143f),.443f,.116f,.417f,0xBB5599,10,5,0x5C264D);
                    break;
            }
        }

        static void HeroWeapon(Batch b, HeroId id, int s)
        {
            Vector3 grip = V(.18f*s,-.23f,-.18f);
            if (id == HeroId.Moss)
            {
                b.Orb(V(.118f*s,.042f,0),.312f,.235f,.3f,0x9FC76B,7,4,0x394D33);
                var fist = grip+V(.063f*s,-.014f,-.053f);
                b.Orb(fist,.385f,.343f,.36f,0xB9AF93,6,4,0x343D40);
                for (int i=-1;i<=1;i++)
                    b.Orb(fist+V(.167f*i,.035f,-.254f+.055f*i*i),.117f,.178f,.136f,0xD8CEA9,5,4,0x4C5756);
                Leaf(b,fist+V(0,.146f,-.303f),fist+V(.077f*s,.38f,.024f),.132f,0xD5EA8F,0x66933E);
            }
            else if (id == HeroId.Tide && s > 0)
            {
                Vector3 pearl = grip+V(.612f,.646f,.118f);
                var socket = pearl+V(-.095f,-.229f,-.04f);
                b.Stem(grip+V(-.145f,-.143f,-.088f),socket,.062f,.052f,0x20557D,7);
                b.Orb(socket,.122f,.111f,.124f,Sun,8,4,Bronze);
                b.Orb(pearl,.184f,.198f,.184f,0xF4FFFF,10,6,0x4DAFCF);
                for (int i=-1;i<=1;i+=2)
                    Plume(b,socket,pearl+V(.429f*i,-.185f,.01f),pearl+V(.181f*i,.317f+.06f*i,.064f),
                        .079f,0x92F2F6,0x255D95,Vector3.back);
            }
            else if (id == HeroId.Dusk || id == HeroId.Ember && s > 0)
            {
                bool fire = id == HeroId.Ember;
                Vector3 guard = grip+V(.16f*s,.033f,-.08f);
                b.Stem(grip,guard,.067f,.067f,Ink);
                var quillon=V(.066f*s,-.154f,-.118f);
                b.Stem(guard-quillon,guard+quillon,.062f,.062f,Sun);
                var tip = guard+(fire ? V(.635f,.75f,-.086f) : V(.613f*s,.224f,-.362f));
                var bend = guard+(fire ? V(.585f,.132f,-.104f) : V(.234f*s,.354f,-.034f));
                Plume(b,guard,bend,tip,fire ? .172f : .124f,fire ? 0xFFED91 : 0xBBF7FF,
                    fire ? 0xF3471E : 0x514889,V(0,.73f,-.68f));
                if (fire)
                    Plume(b,guard,V(.312f,.322f,-.091f)+guard,guard+V(.299f,.595f,.037f),
                        .081f,Gold,0xF03818,Vector3.back);
                else
                    Plume(b,guard,guard+V(.186f*s,-.151f,-.234f),guard+V(.477f*s,-.042f,-.292f),
                        .068f,0xDCC7FF,0x8B448D,Vector3.back);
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
                b.Orb(V(0,.38f,-.13f),.82f,.32f,.61f,0x98C46B,10,5,0x3B5133);
                b.Orb(V(-.36f,.514f,-.234f),.401f,.201f,.396f,0xC5DC8A,7,4,0x547243);
                Leaf(b,V(.167f,.576f,-.501f),V(.527f,.117f,-.75f),.17f,0xABD66B,0x518441);
                Leaf(b,V(.431f,.522f,-.449f),V(.744f,.22f,-.57f),.11f,0xD3E78B,0x72944A);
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
                b.Orb(V(0,-.15f,-.395f),.627f,.473f,.338f,id == HeroId.Tide ? 0xB5EFF6 : 0xFFD18B,16,8);
            for (int s=-1;s<=1;s+=2)
            {
                if (id == HeroId.Ember || id == HeroId.Dusk)
                {
                    bool fox = id == HeroId.Ember;
                    Vector3 baseEar = V(.455f*s,.346f,-.084f);
                    Vector3 tip = V((fox ? .904f : .641f)*s,fox ? 1.056f : 1.007f,-.122f);
                    b.Stem(baseEar,tip,.32f,0,fox ? 0xF35427 : trim,8);
                    b.Stem(baseEar+V(.026f*s,.03f,-.176f),tip+V(-.03f*s,-.11f,-.054f),
                        .16f,0,fox ? Cream : 0xF989DE,6);
                    if (fox)
                    {
                        Lock(b,V(.372f*s,-.265f,-.438f),V(.789f*s,-.32f,-.435f),V(.987f*s,.014f,-.305f),
                            .175f,0xFFEBAD,0xDF6230);
                        Lock(b,V(.391f*s,-.307f,-.403f),V(.644f*s,-.459f,-.389f),V(.847f*s,-.345f,-.305f),
                            .114f,0xFFE29C,0xC93724);
                        b.Stem(V(.13f*s,.116f,-.687f),V(.445f*s,.258f,-.525f),.05f,.055f,trim);
                    }
                    else
                    {
                        Leaf(b,V(.343f*s,.211f,-.658f),V(.777f*s,.346f,-.388f),.089f,0xAA7CF9,0x5624A7);
                        for (int i=0;i<2;i++)
                            b.Stem(V(.443f*s,-.16f-.087f*i,-.67f),V(.832f*s,-.085f-.206f*i,-.452f),.027f,.009f,0xF7A5FF);
                    }
                }
                if (id == HeroId.Tide)
                {
                    var fin=V(.522f*s,-.133f,-.234f);
                    Plume(b,fin,V(.753f*s,.305f,-.256f),V(1.085f*s,.623f,.034f),.164f,0xB5F5F0,0x297EAE,Vector3.back);
                    Plume(b,fin,V(.881f*s,.025f,-.237f),V(1.158f*s,.238f,-.091f),.152f,0x7BDDE7,0x235C8F,Vector3.back);
                    Plume(b,fin,V(.768f*s,-.362f,-.198f),V(1.029f*s,-.168f,-.099f),.123f,0x98E8EA,0x388CB4,Vector3.back);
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
                    b.Orb(V(x,-.057f,-.721f),cat ? .17f : .113f,.16f,.073f,cat ? 0x18A1F9 : 0x96E833,
                        10,6,cat ? 0xA6FFF4 : 0xFBFF96);
                    if (cat)
                    {
                        b.Orb(V(x,-.054f,-.773f),.053f,.136f,.038f,Ink);
                        b.Stem(V(.337f*s,.044f,-.774f),V(.526f*s,.128f,-.654f),.052f,0,Cyan);
                    }
                }
                else
                {
                    int iris = id == HeroId.Ember ? Gold : 0x40DAFF;
                    b.Orb(V(x,-.061f,-.698f),.166f,.195f,.09f,Ink,12,8);
                    b.Orb(V(x,-.077f,-.727f),.134f,.162f,.086f,0x191B48,12,7,iris);
                    b.Orb(V(x,-.032f,-.768f),.083f,.104f,.058f,Ink);
                    b.Orb(V(x+.038f,-.165f,-.796f),.031f,.027f,.014f,iris,6,4);
                }
                b.Orb(V(x-.041f,.019f,-.81f),.043f,.044f,.021f,White,7,4);
            }
        }

        static void HeroCrest(Batch b, HeroId id)
        {
            switch (id)
            {
                case HeroId.Ember:
                    Lock(b,V(0,-.319f,-.647f),V(-.391f,.104f,-.535f),V(-.155f,.398f,-.144f),.2f,0xFFE559,0xF56A0D);
                    Lock(b,V(.063f,-.228f,-.579f),V(.252f,-.137f,-.56f),V(.324f,.257f,-.247f),.125f,0xFFF080,0xFF9F13);
                    break;
                case HeroId.Tide:
                    for (int i=-2;i<=2;i++)
                        Plume(b,V(0,-.327f,-.67f),V(.209f*i,.157f,-.678f),V(.304f*i,.48f-.099f*i*i,-.26f),
                            .147f,i%2==0 ? 0xEFFBF2 : 0xEDB6D5,0xA05F92,Vector3.back);
                    b.Orb(V(0,-.232f,-.69f),.166f,.16f,.14f,White,10,6,0x95EFFA);
                    break;
                case HeroId.Moss:
                    b.Stem(V(0,-.05f,-.08f),V(0,.23f,-.075f),.062f,.048f,0x427C35);
                    Plume(b,V(0,.17f,-.084f),V(-.321f,.618f,-.18f),V(-.697f,.322f,-.116f),.206f,0xC5E888,0x497840,Vector3.back);
                    Plume(b,V(0,.17f,-.084f),V(.27f,.263f,-.266f),V(.456f,.657f,-.052f),.184f,0xDBF088,0x618F49,Vector3.back);
                    b.Orb(V(-.091f,.112f,-.153f),.094f,.099f,.096f,0xFF972E,7,4,0xBF2A21);
                    break;
                case HeroId.Dusk:
                    Leaf(b,V(0,-.409f,-.712f),V(0,.275f,-.49f),.212f,0xFFE585,Gold);
                    Leaf(b,V(0,-.329f,-.735f),V(0,.147f,-.592f),.124f,0xFAABFF,0xBC39D2);
                    break;
            }
        }
    }
}
