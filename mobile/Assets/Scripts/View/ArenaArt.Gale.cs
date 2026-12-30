using UnityEngine;

namespace Starfall.Mobile.View
{
    public sealed partial class ArenaArt
    {
        const int Bronze = 0xA25121;

        // Curved feathers, fins and blades share a closed section so their enamel
        // face stays visible from either side as the hero turns.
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

    }
}
