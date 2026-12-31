using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Starfall.Mobile.View
{
    internal sealed class SpellMesh
    {
        internal static readonly Vector3 ScreenUp = new Vector3(0,.574f,.819f);
        internal static readonly Vector3 Front = new Vector3(0,.819f,-.574f);
        readonly List<Vector3> points = new List<Vector3>(8192);
        readonly List<Vector3> uv = new List<Vector3>(8192);
        readonly List<Color32> colors = new List<Color32>(8192);
        readonly List<int> triangles = new List<int>(24576);
        readonly List<int> groundTriangles = new List<int>(4096);
        readonly Mesh mesh;
        readonly MeshRenderer renderer;
        const int Segments = 40;
        const float Tau = Mathf.PI*2;
        static readonly Vector3[] circle = new Vector3[Segments];

        static SpellMesh()
        {
            for (int index = 0; index < Segments; index++)
                circle[index] = Direction(ScreenUp, index * Tau / Segments);
        }

        public SpellMesh(Transform parent, Material material, Material ground)
        {
            var batch = new GameObject("Combat effects");
            batch.transform.SetParent(parent,false);
            mesh = new Mesh { name = "Spell geometry" };
            mesh.MarkDynamic();
            batch.AddComponent<MeshFilter>().sharedMesh = mesh;
            renderer = batch.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = new[] { material, ground };
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.enabled = false;
        }

        public void Dispose() => Object.Destroy(mesh);

        public void Draw()
        {
            if (points.Count == 0 && !renderer.enabled) return;
            mesh.Clear();
            renderer.enabled = points.Count > 0;
            if (!renderer.enabled) return;
            mesh.SetVertices(points);
            mesh.SetUVs(0,uv);
            mesh.SetColors(colors);
            // Share the dynamic vertex stream. Only the draw order differs.
            mesh.subMeshCount = 2;
            mesh.SetTriangles(triangles,0,false);
            mesh.SetTriangles(groundTriangles,1);
            groundTriangles.Clear();
            points.Clear();
            uv.Clear();
            colors.Clear();
            triangles.Clear();
        }

        int Point(Vector3 position, Color color, Vector3 texcoord = default)
        {
            points.Add(position);
            uv.Add(texcoord);
            colors.Add(color);
            return points.Count-1;
        }

        // UV.z selects the source in Strokes: -1 for painted effects, 0 for solid primitives,
        // and 1 for the Gale wind masks.
        public enum Brush { Feather, Stream, Glow, Flare }

        public void Stamp(Brush brush, Vector3 center, Vector3 along, Vector3 across, Color tint)
        {
            const float pad = 2f / 512;
            float u = ((int)brush & 1) * .5f, v = ((int)brush >> 1) * .5f;
            StampQuad(center,along,across,tint,u+pad,v+pad,u+.5f-pad,v+.5f-pad,1);
        }

        public void PaintedStamp(int cell, Vector3 center, Vector3 along, Vector3 across, Color tint)
        {
            const float stepX = 1f / 8, stepY = 1f / 4;
            const float insetX = 2f / 2048, insetY = 2f / 1024;
            float u = cell % 8 * stepX, v = (3 - cell / 8) * stepY;
            StampQuad(center,along,across,tint,u+insetX,v+insetY,u+stepX-insetX,v+stepY-insetY,-1);
        }

        void StampQuad(Vector3 center, Vector3 along, Vector3 across, Color tint,
            float u0, float v0, float u1, float v1, float source)
        {
            if (tint.a <= 0 || along.sqrMagnitude < .000001f || across.sqrMagnitude < .000001f) return;
            int a = Point(center-along-across,tint,new Vector3(u0,v0,source));
            Point(center-along+across,tint,new Vector3(u0,v1,source));
            Point(center+along-across,tint,new Vector3(u1,v0,source));
            Point(center+along+across,tint,new Vector3(u1,v1,source));
            Triangle(a,a+1,a+2);
            Triangle(a+2,a+1,a+3);
        }

        // One continuous tapered, textured curve. Each edge is shared by adjacent segments.
        public void Stream(Vector3 from,Vector3 bend,Vector3 to,float width,Color tint)
        {
            if (tint.a<=0 || width<=.001f || (to-from).sqrMagnitude<.00001f) return;
            const int steps=12;
            for(int i=0;i<=steps;i++)
            {
                float t=i/(float)steps;
                Vector3 a=Vector3.Lerp(from,bend,t), b=Vector3.Lerp(bend,to,t);
                Vector3 p=Vector3.Lerp(a,b,t);
                var edge=Vector3.Cross(Front,b-a).normalized*(width*.5f);
                float u=.504f+.492f*t;
                int index=Point(p-edge,tint,new Vector3(u,.004f,1));
                Point(p+edge,tint,new Vector3(u,.496f,1));
                if(i==0) continue;
                Triangle(index-2,index-1,index);
                Triangle(index,index-1,index+1);
            }
        }

        void Triangle(int first, int second, int third, bool underUnits = false)
        {
            var indices = underUnits ? groundTriangles : triangles;
            indices.Add(first);
            indices.Add(second);
            indices.Add(third);
        }

        public static Vector3 Direction(Vector3 up, float angle) =>
            Vector3.right * Mathf.Cos(angle) + up * Mathf.Sin(angle);

        public static Color Fade(Color tint, float alpha)
        {
            tint.a = Mathf.Clamp01(alpha);
            return tint;
        }

        // A horizontal impact wave still belongs with the hit, above the paintings.
        public enum StrokePlane { Billboard, Ground, HorizontalEffect }

        public void Band(Vector3 center, float inner, float outer, Color inside, Color outside, StrokePlane plane = StrokePlane.Billboard)
        {
            int start = points.Count;
            for (int index = 0; index < Segments; index++)
            {
                Vector3 direction = circle[index];
                if (plane != StrokePlane.Billboard) direction = new Vector3(direction.x,0,direction.z/.819f);
                int current = Point(center + direction*inner,inside);
                Point(center + direction*outer,outside);
                int next = index == Segments-1 ? start : current+2;
                Triangle(current,current+1,next,plane == StrokePlane.Ground);
                Triangle(next,current+1,next+1,plane == StrokePlane.Ground);
            }
        }

        public void Halo(Vector3 center, float radius, Color color)
        {
            int middle = Point(center,color);
            for (int index = 0; index < Segments; index += 4)
            {
                int current = Point(center+circle[index]*radius,Fade(color,0));
                Triangle(middle,current,index == Segments-4 ? middle+1 : current+1);
            }
        }

        public void Streak(Vector3 tail, Vector3 head, float width, Color color, float tailRatio = 0)
        {
            var normal = Vector3.Cross(Front,head-tail).normalized * (width*.5f);
            if (normal.sqrMagnitude < .000001f) return;
            var faded = Fade(color,0);
            int start = Point(tail-normal*tailRatio,faded);
            Point(tail+normal*tailRatio,faded);
            Point(head-normal,color);
            Point(head+normal,color);
            Triangle(start,start+1,start+2);
            Triangle(start+2,start+1,start+3);
        }

        public void Ribbon(Vector3 start, Vector3 end, float width, Color tint, StrokePlane plane = StrokePlane.Billboard)
        {
            var edge=Vector3.Cross(plane == StrokePlane.Billboard ? Front : Vector3.up,end-start).normalized*(width*.5f);
            if (edge.sqrMagnitude<.000001f) return;
            int a=Point(start-edge,tint);
            Point(start+edge,tint);
            Point(end-edge,tint);
            Point(end+edge,tint);
            Triangle(a,a+1,a+2,plane == StrokePlane.Ground);
            Triangle(a+2,a+1,a+3,plane == StrokePlane.Ground);
        }

        // A swept band in the ground plane. A narrower inner radius fills the arc into a sector.
        public void Arc(Vector3 center,float inner,float outer,float from,float to,Color inside,Color outside,bool underUnits=false)
        {
            int steps=Mathf.Clamp(Mathf.CeilToInt(Mathf.Abs(to-from)*7),3,48);
            for(int i=0;i<=steps;i++)
            {
                var d=Direction(Vector3.forward,Mathf.Lerp(from,to,(float)i/steps));
                int a=Point(center+d*inner,inside);
                Point(center+d*outer,outside);
                if(i==0) continue;
                Triangle(a-2,a-1,a,underUnits);
                Triangle(a,a-1,a+1,underUnits);
            }
        }

        public void Star(Vector3 center, float size, float angle, Color face, Color edge, int tips = 5, bool underUnits = false)
        {
            int middle = Point(center,face);
            float step = Mathf.PI/tips;
            for (int index = 0; index < tips*2; index++)
            {
                var direction = Direction(ScreenUp,angle+index*step) * size * (index%2 == 0 ? 1 : .45f);
                int current = Point(center+direction*.74f,face);
                Point(center+direction,edge);
                int next = index == tips*2-1 ? middle+1 : current+2;
                Triangle(middle,current,next,underUnits);
                Triangle(current,current+1,next,underUnits);
                Triangle(next,current+1,next+1,underUnits);
            }
        }
    }
}
