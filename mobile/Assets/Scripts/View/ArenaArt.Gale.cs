using System;
using UnityEngine;

namespace Starfall.Mobile.View
{
    public sealed partial class ArenaArt
    {
        const int Jade = 0x06BD9C, Pine = 0x075464, Mint = 0x92FFDC;
        const int Peach = 0xFFDFB7, Sun = 0xFFE676, Bronze = 0xBC641A;

        static HeroMotion GaleHero(Transform root, bool red, Func<string,Transform,Vector3,Action<Batch>,Transform> part)
        {
            int jewel = red ? Red : 0x39EFFF;
            var body = part("Body",root,Vector3.zero,b => GaleJacket(b,jewel));
            var head = part("Head",body,V(0,1.48f,.15f),b => GaleHead(b,jewel));
            var eyes = part("Eyes",head,V(0,-.13f,0),GaleEyes);
            var crest = part("Crest",head,V(0,.58f,-.12f),b =>
            {
                Lock(b,Vector3.zero,V(-.3f,.49f,-.1f),V(-.53f,.24f,.02f),.124f,Mint,Jade);
                Lock(b,Vector3.zero,V(.02f,.41f,-.08f),V(.3f,.37f,.06f),.101f,0x56FFD2,0x09887D);
            });
            Transform Boot(int s) => part(s<0 ? "Left foot" : "Right foot",body,V(.205f*s,.42f,-.32f),b =>
            {
                b.Stem(V(0,-.22f,-.07f),Vector3.zero,.12f,.134f,Pine,8);
                b.Drum(V(0,-.26f,-.09f),.16f,.138f,.175f,Jade,9);
                b.Drum(V(0,-.13f,-.09f),.04f,.166f,.18f,Gold,9);
                b.Orb(V(0,-.334f,-.165f),.162f,.078f,.246f,0x803E30,10,5);
                b.Orb(V(0,-.276f,-.17f),.17f,.128f,.249f,0x19CBA1,10,6,Pine);
                b.Stem(V(0,-.285f,-.322f),V(.067f*s,-.18f,-.51f),.115f,0,Sun);
                Leaf(b,V(.104f*s,-.24f,-.27f),V(.255f*s,.02f,-.135f),.081f,Cream,Gold);
            });
            Transform Arm(int s) => part(s<0 ? "Left arm" : "Right arm",body,V(.318f*s,.765f,-.221f),b =>
            {
                b.Orb(Vector3.zero,.165f,.155f,.18f,0x26E7BE,9,6,Pine);
                b.Stem(V(0,0,.1f),V(0,0,.56f),.121f,.092f,Peach,8);
                b.Stem(V(0,0,.27f),V(0,0,.59f),.126f,.108f,Pine,8);
                b.Stem(V(0,0,.28f),V(0,0,.345f),.132f,.13f,Gold,8);
                b.Stem(V(0,0,.51f),V(0,0,.574f),.117f,.115f,Sun,8);
            });
            Transform Hand(int s) => part(s<0 ? "Bow hand" : "Drawing hand",body,Vector3.zero,b =>
            {
                b.Orb(Vector3.zero,.126f,.123f,.131f,Peach,8,5,0xF7A675);
                b.Orb(V(-s*.071f,.074f,-.042f),.07f,.065f,.078f,Peach);
            });
            var bow = part("Recurve bow",body,Vector3.zero,GaleBow);
            Transform Cord(string name) => part(name,bow,Vector3.zero,b =>
                b.Stem(Vector3.zero,Vector3.forward,.014f,.014f,0xC9FFFF,4));
            var arrow = part("Nocked arrow",bow,Vector3.zero,b =>
            {
                b.Stem(Vector3.zero,V(0,0,1.02f),.029f,.022f,Cream,6);
                b.Stem(V(0,0,.895f),V(0,0,1.055f),.048f,.074f,Gold,6);
                b.Stem(V(0,0,1.02f),Vector3.forward*GaleRig.ArrowLength,.118f,0,Mint,5);
                for (int s=-1;s<=1;s+=2)
                    Leaf(b,V(0,0,.28f),V(.102f*s,0,-.065f),.066f,Mint,Jade);
            });
            var rig = new GaleRig(bow,Cord("Upper string"),Cord("Lower string"),arrow,Hand(-1),Hand(1));
            return new HeroMotion(root,body,head,eyes,crest,Arm(-1),Arm(1),Boot(-1),Boot(1),red,rig);
        }

        // A swept, tapering elliptical lock. The side lighting and tips stay visible as the head turns.
        static void Lock(Batch b, Vector3 from, Vector3 bend, Vector3 to, float width, int bright, int dark)
        {
            const int sides=8, rings=6;
            Vector3 normal = Vector3.Cross(bend-from,to-bend).normalized;
            for (int j=0;j<=rings;j++)
            {
                float t = (float)j/rings;
                Vector3 a=Vector3.Lerp(from,bend,t), c=Vector3.Lerp(bend,to,t);
                Vector3 p=Vector3.Lerp(a,c,t), axis=(c-a).normalized;
                Vector3 side=Vector3.Cross(normal,axis);
                float size = width * (.58f+.8f*Mathf.Sin(t*Mathf.PI)) * (1-t*t);
                for (int i=0;i<sides;i++)
                {
                    float angle=Tau*i/sides;
                    Vector3 n=side*Mathf.Cos(angle)+normal*Mathf.Sin(angle);
                    Color32 color=Color32.Lerp(Tint(dark),Tint(bright),.45f+.38f*n.y-.17f*n.z+.15f*t);
                    int curr=b.Vertex(p+size*(n-.24f*normal*Mathf.Sin(angle)),(n+axis*(t*t-.16f)).normalized,color);
                    if (j==0) continue;
                    int next=curr+(i==sides-1 ? 1-sides : 1);
                    b.Tri(curr-sides,next-sides,curr);
                    if (j<rings) b.Tri(curr,next-sides,next);
                }
            }
        }

        static void GaleHead(Batch b,int jewel)
        {
            b.Orb(V(0,.083f,.13f),.789f,.7f,.659f,0x25EABC,20,12,Pine);
            b.Orb(V(0,-.079f,-.173f),.653f,.596f,.482f,0xFFEBC6,20,12,0xFFC39B);
            for (int s=-1;s<=1;s+=2)
            {
                // Peach ear rim with a recessed, rose-coloured fold and dangling jewel.
                b.Stem(V(.55f*s,-.16f,-.208f),V(1.09f*s,.096f,-.25f),.211f,0,Peach,10);
                b.Stem(V(.66f*s,-.153f,-.318f),V(1.015f*s,.055f,-.278f),.103f,0,0xEF907E,8);
                b.Orb(V(.743f*s,-.271f,-.322f),.064f,.064f,.065f,Sun,7,5,Bronze);
                b.Stem(V(.743f*s,-.319f,-.322f),V(.75f*s,-.49f,-.333f),.06f,0,jewel,5);
                b.Orb(V(.425f*s,-.288f,-.517f),.105f,.046f,.036f,0xFF9488,10,5);
                // Layered back curls extend past the ears, framing the cheek without covering the iris.
                Lock(b,V(.38f*s,.41f,.26f),V(.96f*s,.19f,.18f),V(.845f*s,-.4f,.05f),.235f,0x2CDEAC,Pine);
                Lock(b,V(.43f*s,.11f,.21f),V(.58f*s,-.66f,.15f),V(.94f*s,-.512f,.016f),.226f,Jade,Pine);
                Lock(b,V(.29f*s,.58f,.038f),V(.85f*s,.39f,-.058f),V(.94f*s,.052f,.036f),.234f,Mint,0x079E89);
                Lock(b,V(.4f*s,.395f,-.32f),V(.69f*s,.064f,-.57f),V(.521f*s,-.338f,-.446f),.153f,0x49F9C1,Pine);
                b.Stem(V(0,-.373f,-.6f),V(.097f*s,-.335f,-.597f),.017f,.013f,0x893B42,6);
            }
            // Offset parting and a long, asymmetric fringe give Gale a wind-swept silhouette.
            Lock(b,V(.11f,.623f,-.06f),V(-.502f,.902f,-.04f),V(-.858f,.396f,-.147f),.22f,Mint,Jade);
            Lock(b,V(.014f,.644f,-.141f),V(.463f,.828f,-.197f),V(.749f,.423f,-.117f),.194f,0x54FFD2,0x017F7F);
            Lock(b,V(.12f,.618f,-.265f),V(-.433f,.519f,-.637f),V(-.617f,.066f,-.491f),.227f,0x55F6BE,0x006B70);
            Lock(b,V(.033f,.616f,-.251f),V(.473f,.54f,-.612f),V(.543f,.032f,-.514f),.22f,0x69FFD0,0x007978);
            Lock(b,V(.118f,.619f,-.221f),V(.004f,.314f,-.824f),V(-.282f,.103f,-.663f),.185f,Mint,0x079378);
            Lock(b,V(.156f,.48f,-.423f),V(.111f,.221f,-.708f),V(.202f,.059f,-.667f),.112f,0x4EF5BB,0x047176);
            // Twin gold pinions, each feather built with a raised vane and a bronze edge.
            for (int s=-1;s<=1;s+=2)
            {
                Vector3 pin=V(.624f*s,.179f,-.551f);
                for (int i=0;i<3;i++)
                {
                    Vector3 tip=V((.9f+i*.108f)*s,.862f-i*.203f,-.27f-i*.052f);
                    Leaf(b,pin,tip,.119f-i*.01f,Gold,Bronze);
                    Leaf(b,pin+V(0,.012f,-.061f),tip+V(0,0,-.021f),.075f-i*.007f,0xFFF5A9,Sun);
                }
                b.Orb(pin,.146f,.142f,.09f,Sun,9,6,Bronze);
                b.Orb(pin+V(0,0,-.058f),.097f,.1f,.067f,jewel,8,5,Pine);
                b.Orb(pin+V(-.026f,.041f,-.112f),.027f,.027f,.017f,White,6,4);
            }
        }

        static void GaleEyes(Batch b)
        {
            for (int s=-1;s<=1;s+=2)
            {
                float x=.254f*s;
                b.Orb(V(x,.014f,-.612f),.169f,.207f,.077f,Ink,14,8);
                b.Stem(V(.346f*s,.142f,-.661f),V(.465f*s,.183f,-.61f),.043f,0,Ink);
                b.Orb(V(x,-.008f,-.629f),.16f,.181f,.075f,White,14,8);
                b.Orb(V(x,-.006f,-.665f),.131f,.171f,.065f,0x112543,14,8,0x10FFCE);
                b.Orb(V(x,.029f,-.699f),.088f,.123f,.051f,0x0A1D3C,12,8,0x064157);
                b.Orb(V(x-.048f,.084f,-.741f),.048f,.05f,.02f,White,8,5);
                b.Orb(V(x+.05f,-.067f,-.737f),.021f,.024f,.016f,Mint,6,4);
            }
        }

        static void GaleJacket(Batch b,int jewel)
        {
            b.Orb(V(0,.428f,-.297f),.353f,.154f,.27f,Pine,12,6);
            b.Stem(V(0,.48f,-.313f),V(0,.855f,-.141f),.283f,.35f,Jade,12);
            b.Stem(V(0,.421f,-.351f),V(0,.537f,-.288f),.353f,.3f,Pine,12);
            b.Stem(V(0,.479f,-.322f),V(0,.517f,-.298f),.336f,.316f,Gold,12);
            b.Orb(V(0,.747f,-.22f),.415f,.127f,.373f,0x56EFCD,12,6,0x086B70);
            for (int s=-1;s<=1;s+=2)
            {
                Leaf(b,V(.052f*s,.522f,-.637f),V(.318f*s,.792f,-.507f),.095f,Cream,Sun);
                Leaf(b,V(.17f*s,.497f,-.483f),V(.413f*s,.173f,-.624f),.126f,Jade,Pine);
                for (int i=0;i<3;i++)
                    Leaf(b,V(.241f*s,.686f,-.071f),V((1.04f-.167f*i)*s,.352f-.117f*i,.25f-.143f*i),
                        .117f,i==0 ? Cream : Mint,i==0 ? Gold : Jade);
            }
            b.Orb(V(0,.642f,-.639f),.119f,.132f,.07f,Sun,8,6,Bronze);
            b.Orb(V(0,.639f,-.686f),.075f,.088f,.059f,jewel,7,5,Pine);
        }

        static void GaleBow(Batch b)
        {
            b.Drum(V(0,-.19f,0),.38f,.064f,.064f,0x563234,8);
            for (int s=-1;s<=1;s+=2)
            {
                Vector3 root=V(0,.132f*s,0), elbow=V(0,.36f*s,.059f);
                Vector3 arch=V(0,.589f*s,-.035f), bend=V(0,.781f*s,-.226f), tip=GaleRig.Nock(s);
                b.Stem(root,elbow,.091f,.107f,Gold,8);
                b.Stem(elbow,arch,.107f,.088f,Jade,8);
                b.Stem(arch,bend,.088f,.059f,0x16D7AF,8);
                b.Stem(bend,tip,.059f,.044f,0x06917F,8);
                b.Stem(tip,tip+V(0,.071f*s,.16f),.06f,0,Sun,7);
                b.Orb(elbow,.102f,.113f,.109f,Sun,9,6,Bronze);
                b.Orb(elbow+V(0,0,.074f),.071f,.083f,.073f,Mint,8,5,Jade);
                for (int i=0;i<2;i++)
                    b.Stem(elbow+V(0,s*i*.072f,.04f),elbow+V(0,s*(.19f+.082f*i),.235f-.101f*i),
                        .063f,0,i==0 ? Sun : Mint,5);
                for (int side=-1;side<=1;side+=2)
                    b.Stem(elbow+V(.068f*side,0,.046f),arch+V(.059f*side,0,.026f),.027f,.015f,Mint,4);
            }
        }
    }
}
