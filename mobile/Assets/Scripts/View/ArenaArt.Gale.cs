using System;
using UnityEngine;

namespace Starfall.Mobile.View
{
    public sealed partial class ArenaArt
    {
        const int Jade = 0x00B99A, Pine = 0x053751, Mint = 0x9CFFE4;
        const int Peach = 0xFFDFB7, Sun = 0xFFE676, Bronze = 0xA25121;

        static HeroMotion GaleHero(Transform root, bool red, Func<string,Transform,Vector3,Action<Batch>,Transform> part)
        {
            int jewel = red ? Red : 0x39EFFF;
            var body = part("Body",root,Vector3.zero,b => GaleJacket(b,jewel));
            var mantle = part("Wind mantle",body,V(0,.72f,-.06f),GaleMantle);
            var head = part("Head",body,V(0,1.51f,.17f),b => GaleHead(b,jewel));
            var eyes = part("Eyes",head,V(0,-.13f,0),GaleEyes);
            var crest = part("Crest",head,V(0,.58f,-.12f),b =>
            {
                Lock(b,Vector3.zero,V(-.28f,.58f,-.14f),V(-.66f,.29f,.04f),.132f,Mint,0x00897D);
                Lock(b,Vector3.zero,V(.06f,.5f,-.07f),V(.38f,.39f,.13f),.086f,0x53FFD3,Pine);
            });
            Transform Boot(int s) => part(s<0 ? "Left foot" : "Right foot",body,V(.205f*s,.42f,-.32f),b =>
            {
                b.Stem(V(0,-.22f,-.07f),Vector3.zero,.12f,.134f,Pine,8);
                b.Drum(V(0,-.26f,-.09f),.16f,.138f,.175f,Jade,9);
                b.Drum(V(0,-.13f,-.09f),.04f,.166f,.18f,Gold,9);
                b.Orb(V(0,-.334f,-.165f),.162f,.078f,.246f,0x803E30,10,5);
                b.Orb(V(0,-.276f,-.17f),.17f,.128f,.249f,0x176181,10,6,Ink);
                b.Stem(V(0,-.285f,-.322f),V(.067f*s,-.18f,-.51f),.115f,0,Sun);
                Leaf(b,V(.104f*s,-.24f,-.27f),V(.255f*s,.02f,-.135f),.081f,Cream,Gold);
            });
            Transform Arm(int s) => part(s<0 ? "Left arm" : "Right arm",body,V(.318f*s,.765f,-.221f),b =>
            {
                b.Orb(Vector3.zero,.175f,.158f,.184f,Cream,9,6,0x9BD4D7);
                b.Stem(V(0,0,.1f),V(0,0,.56f),.121f,.092f,Peach,8);
                b.Stem(V(0,0,.27f),V(0,0,.59f),.126f,.108f,Pine,8);
                b.Stem(V(0,0,.28f),V(0,0,.345f),.132f,.13f,Gold,8);
                b.Stem(V(0,0,.51f),V(0,0,.574f),.117f,.115f,Sun,8);
            });
            Transform Hand(int s) => part(s<0 ? "Bow hand" : "Drawing hand",body,Vector3.zero,b =>
            {
                b.Orb(Vector3.zero,.126f,.123f,.131f,0x196475,8,5,Ink);
                b.Orb(V(-s*.071f,.074f,-.042f),.07f,.065f,.078f,Peach);
            });
            var bow = part("Recurve bow",body,Vector3.zero,b => GaleBow(b,jewel));
            Transform Cord(string name) => part(name,bow,Vector3.zero,b =>
                b.Stem(Vector3.zero,Vector3.forward,.018f,.018f,0xDAFFFF,4));
            var arrow = part("Nocked arrow",bow,Vector3.zero,b =>
            {
                b.Stem(Vector3.zero,V(0,0,1.02f),.029f,.022f,Cream,6);
                b.Stem(V(0,0,.895f),V(0,0,1.055f),.048f,.074f,Gold,6);
                var point = Vector3.forward*GaleRig.ArrowLength;
                b.Stem(V(0,0,1.02f),point,.098f,0,White,5);
                for (int s=-1;s<=1;s+=2)
                {
                    Plume(b,V(0,0,.32f),V(0,.13f*s,.18f),V(0,.14f*s,-.052f),.065f,Mint,Jade,Vector3.right);
                    Plume(b,point,V(0,.12f*s,1.12f),V(0,.16f*s,.917f),.056f,Cream,Gold,Vector3.right);
                }
            });
            var rig = new GaleRig(bow,Cord("Upper string"),Cord("Lower string"),arrow,Hand(-1),Hand(1),mantle);
            return new HeroMotion(root,body,head,eyes,crest,Arm(-1),Arm(1),Boot(-1),Boot(1),red,rig);
        }

        // Both the crown and the bow carry the same curved, gold-edged pinions. A
        // closed section keeps the enamel face visible from either side of the bow.
        static void Plume(Batch b,Vector3 root,Vector3 bend,Vector3 tip,float width,int enamel,int edge,Vector3 front)
        {
            const int segments=6, sides=8;
            for(int j=0;j<=segments;j++)
            {
                float t=(float)j/segments;
                var a=Vector3.Lerp(root,bend,t);
                var c=Vector3.Lerp(bend,tip,t);
                var axis=(c-a).normalized;
                var across=Vector3.Cross(front,axis).normalized;
                var ridge=Vector3.Cross(axis,across);
                var center=Vector3.Lerp(a,c,t);
                float span=width*(1-t)*(1.7f*t+Mathf.Sin(t*Mathf.PI)+.17f);
                for(int i=0;i<sides;i++)
                {
                    float u=Mathf.Cos(Tau*i/sides),v=Mathf.Sin(Tau*i/sides);
                    var n=(across*u+ridge*(2.4f*v)+axis*t*t).normalized;
                    var color=Color32.Lerp(Tint(edge),Tint(enamel),Mathf.Abs(v));
                    int k=b.Vertex(center+(across*u+ridge*(.37f*v))*span,n,color);
                    if(j==0) continue;
                    int next=k+(i==sides-1 ? 1-sides : 1);
                    b.Tri(k-sides,next-sides,k);
                    if(j<segments) b.Tri(k,next-sides,next);
                }
            }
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
                    float glint=Mathf.Clamp01(1-8*Mathf.Abs(t-.45f))*Mathf.Max(0,-n.z);
                    Color32 color=Color32.Lerp(Tint(dark),Tint(bright),.25f+.36f*n.y-.16f*n.z+.35f*t+.32f*glint);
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
            b.Orb(V(0,.083f,.13f),.756f,.695f,.651f,0x0BA9A0,20,12,Pine);
            b.Orb(V(0,-.079f,-.173f),.647f,.594f,.482f,0xFFF1CD,20,12,0xFFB38E);
            for (int s=-1;s<=1;s+=2)
            {
                // Peach ear rim with a recessed, rose-coloured fold and dangling jewel.
                b.Stem(V(.55f*s,-.16f,-.208f),V(1.134f*s,.083f,-.257f),.202f,0,Peach,10);
                b.Stem(V(.66f*s,-.153f,-.318f),V(1.067f*s,.049f,-.278f),.104f,0,0xEB8779,8);
                b.Orb(V(.743f*s,-.271f,-.322f),.064f,.064f,.065f,Sun,7,5,Bronze);
                b.Stem(V(.743f*s,-.319f,-.322f),V(.75f*s,-.49f,-.333f),.06f,0,jewel,5);
                b.Orb(V(.401f*s,-.29f,-.525f),.087f,.035f,.03f,0xFF9384,8,4);
                // Leave a negative space under each ear between the long swept locks.
                Lock(b,V(.38f*s,.41f,.26f),V(.95f*s,-.04f,.51f),V(1.17f*s,-.699f,.18f),.25f,Jade,Pine);
                Lock(b,V(.43f*s,.11f,.21f),V(.49f*s,-.89f,.29f),V(1.034f*s,-.88f,.021f),.29f,0x19DAB0,Pine);
                Lock(b,V(.56f*s,-.19f,.15f),V(.863f*s,-.85f,-.13f),V(.58f*s,-1.07f,-.013f),.171f,Mint,0x006678);
                Lock(b,V(.29f*s,.58f,.038f),V(.85f*s,.39f,-.058f),V(.94f*s,.052f,.036f),.205f,Mint,0x007F87);
                Lock(b,V(.4f*s,.395f,-.32f),V(.7f*s,.021f,-.596f),V(.518f*s,-.461f,-.469f),.138f,0x49F9C1,Pine);
                b.Stem(V(0,-.369f,-.603f),V(.086f*s,-.346f,-.597f),.016f,.009f,0x8E393C,6);
            }
            // Offset parting and a long, asymmetric fringe give Gale a wind-swept silhouette.
            Lock(b,V(.11f,.623f,-.06f),V(-.502f,.902f,-.04f),V(-.858f,.396f,-.147f),.217f,Mint,0x03757E);
            Lock(b,V(.014f,.644f,-.141f),V(.463f,.828f,-.197f),V(.749f,.423f,-.117f),.194f,0x54FFD2,0x017F7F);
            Lock(b,V(.12f,.618f,-.265f),V(-.433f,.519f,-.637f),V(-.617f,.066f,-.491f),.227f,0x55F6BE,0x006B70);
            Lock(b,V(.033f,.616f,-.251f),V(.473f,.54f,-.612f),V(.543f,.032f,-.514f),.22f,0x69FFD0,0x007978);
            Lock(b,V(.118f,.619f,-.221f),V(-.042f,.304f,-.825f),V(-.334f,.134f,-.656f),.173f,Mint,0x036C75);
            Lock(b,V(.156f,.48f,-.423f),V(.123f,.221f,-.708f),V(.181f,.049f,-.667f),.099f,0x4EF5BB,0x035473);
            // The ivory coronet and the bow share a swept, split-wing silhouette.
            for (int s=-1;s<=1;s+=2)
            {
                Vector3 pin=V(.624f*s,.179f,-.551f);
                Plume(b,pin,V(.945f*s,.528f,-.434f),V(.925f*s,1.016f,-.196f),.137f,Cream,Gold,Vector3.back);
                Plume(b,pin,V(.995f*s,.369f,-.498f),V(1.183f*s,.731f,-.237f),.112f,Sun,Bronze,Vector3.back);
                Plume(b,pin,V(.884f*s,.182f,-.511f),V(1.167f*s,.393f,-.304f),.087f,Cream,Gold,Vector3.back);
                b.Orb(pin,.147f,.151f,.09f,Sun,9,6,Bronze);
                b.Orb(pin+V(0,0,-.069f),.097f,.106f,.067f,jewel,8,5,Pine);
                b.Orb(pin+V(-.026f,.041f,-.122f),.027f,.027f,.017f,White,6,4);
            }
        }

        static void GaleEyes(Batch b)
        {
            for (int s=-1;s<=1;s+=2)
            {
                float x=.249f*s;
                b.Orb(V(x,.014f,-.605f),.174f,.201f,.077f,Ink,14,8);
                b.Stem(V(.347f*s,.131f,-.655f),V(.48f*s,.205f,-.598f),.047f,0,Ink);
                b.Orb(V(x,-.009f,-.628f),.164f,.172f,.073f,White,14,8);
                b.Orb(V(x,-.01f,-.665f),.126f,.162f,.065f,0x111841,14,8,0x00FFD8);
                b.Orb(V(x,.027f,-.695f),.077f,.105f,.049f,0x081331,12,7,0x004960);
                b.Orb(V(x-.047f,.083f,-.735f),.046f,.05f,.021f,White,8,5);
                b.Orb(V(x+.047f,-.061f,-.728f),.021f,.024f,.016f,Mint,6,4);
            }
        }

        static void GaleJacket(Batch b,int jewel)
        {
            b.Orb(V(0,.428f,-.297f),.353f,.154f,.27f,Pine,12,6);
            b.Stem(V(0,.48f,-.313f),V(0,.855f,-.141f),.283f,.35f,0x07546A,12);
            b.Stem(V(0,.421f,-.351f),V(0,.537f,-.288f),.353f,.3f,Pine,12);
            b.Stem(V(0,.479f,-.322f),V(0,.517f,-.298f),.336f,.316f,Gold,12);
            b.Orb(V(0,.747f,-.22f),.415f,.127f,.373f,Cream,12,6,0x91CDCC);
            for (int s=-1;s<=1;s+=2)
            {
                Plume(b,V(0,.516f,-.635f),V(.23f*s,.623f,-.634f),V(.416f*s,.82f,-.428f),.113f,Cream,Gold,Vector3.back);
                Plume(b,V(.118f*s,.501f,-.514f),V(.36f*s,.327f,-.609f),V(.447f*s,.158f,-.577f),.13f,Jade,Pine,Vector3.back);
            }
            b.Orb(V(0,.622f,-.651f),.125f,.14f,.07f,Sun,8,6,Bronze);
            b.Orb(V(0,.618f,-.701f),.081f,.097f,.059f,jewel,7,5,Pine);
        }

        static void GaleMantle(Batch b)
        {
            for(int s=-1;s<=1;s+=2)
            {
                var root=V(.19f*s,0,0);
                var normal=V(0,.74f,-.67f);
                Plume(b,root,V(.85f*s,-.17f,.04f),V(1.19f*s,-.28f,.44f),.17f,Cream,Gold,normal);
                Plume(b,root,V(.57f*s,-.36f,-.13f),V(1.11f*s,-.585f,.019f),.203f,Jade,Pine,normal);
                Plume(b,root,V(.32f*s,-.29f,-.24f),V(.756f*s,-.599f,-.281f),.129f,Mint,0x007878,normal);
            }
        }

        static void GaleBow(Batch b,int jewel)
        {
            b.Drum(V(0,-.19f,0),.38f,.064f,.064f,Ink,8);
            for (int s=-1;s<=1;s+=2)
            {
                Vector3 root=V(0,.135f*s,0), elbow=V(0,.328f*s,.079f);
                Vector3 arch=V(0,.6f*s,-.015f), bend=V(0,.833f*s,-.215f), tip=GaleRig.Nock(s);
                b.Stem(root,elbow,.091f,.107f,Gold,8);
                b.Stem(elbow,arch,.097f,.076f,Pine,8);
                b.Stem(arch,bend,.076f,.053f,Jade,8);
                b.Stem(bend,tip,.056f,.044f,Gold,8);
                Plume(b,bend,V(0,.998f*s,-.188f),tip+V(0,.1f*s,.237f),.074f,Sun,Bronze,Vector3.right);
                Plume(b,elbow,V(0,.594f*s,.24f),V(0,.88f*s,.095f),.12f,Cream,Gold,Vector3.right);
                Plume(b,elbow,V(0,.387f*s,.29f),V(0,.641f*s,.375f),.101f,Mint,Jade,Vector3.right);
                b.Orb(elbow,.137f,.134f,.132f,Sun,9,6,Bronze);
                for (int side=-1;side<=1;side+=2)
                {
                    b.Orb(elbow+V(.091f*side,0,0),.074f,.092f,.089f,jewel,8,5,Pine);
                    b.Stem(elbow+V(.09f*side,0,0),arch+V(.074f*side,0,0),.027f,.019f,Sun,5);
                    b.Stem(arch+V(.074f*side,0,0),bend+V(.049f*side,0,0),.019f,.011f,Mint,5);
                }
            }
        }
    }
}
