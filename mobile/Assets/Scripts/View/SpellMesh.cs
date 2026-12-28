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
        readonly List<Color32> colors = new List<Color32>(8192);
        readonly List<int> triangles = new List<int>(24576);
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

        public SpellMesh(Transform parent, Material material)
        {
            var batch = new GameObject("Combat effects");
            batch.transform.SetParent(parent,false);
            mesh = new Mesh { name = "Spell geometry" };
            mesh.MarkDynamic();
            batch.AddComponent<MeshFilter>().sharedMesh = mesh;
            renderer = batch.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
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
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles,0);
            points.Clear();
            colors.Clear();
            triangles.Clear();
        }

        int Point(Vector3 position, Color color)
        {
            points.Add(position);
            colors.Add(color);
            return points.Count-1;
        }

        void Triangle(int first, int second, int third)
        {
            triangles.Add(first);
            triangles.Add(second);
            triangles.Add(third);
        }

        public static Vector3 Direction(Vector3 up, float angle) =>
            Vector3.right * Mathf.Cos(angle) + up * Mathf.Sin(angle);

        public static Color Fade(Color tint, float alpha)
        {
            tint.a = Mathf.Clamp01(alpha);
            return tint;
        }

        public void Band(Vector3 center, float inner, float outer, Color inside, Color outside, bool ground = false)
        {
            int start = points.Count;
            for (int index = 0; index < Segments; index++)
            {
                Vector3 direction = circle[index];
                if (ground) direction = new Vector3(direction.x,0,direction.z/.819f);
                int current = Point(center + direction*inner,inside);
                Point(center + direction*outer,outside);
                int next = index == Segments-1 ? start : current+2;
                Triangle(current,current+1,next);
                Triangle(next,current+1,next+1);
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

        public void Ribbon(Vector3 start, Vector3 end, float width, Color tint, bool ground=false)
        {
            var edge=Vector3.Cross(ground ? Vector3.up : Front,end-start).normalized*(width*.5f);
            if (edge.sqrMagnitude<.000001f) return;
            int a=Point(start-edge,tint);
            Point(start+edge,tint);
            Point(end-edge,tint);
            Point(end+edge,tint);
            Triangle(a,a+1,a+2);
            Triangle(a+2,a+1,a+3);
        }

        // A swept band in the ground plane. A narrower inner radius fills the arc into a sector.
        public void Arc(Vector3 center,float inner,float outer,float from,float to,Color inside,Color outside)
        {
            int steps=Mathf.Clamp(Mathf.CeilToInt(Mathf.Abs(to-from)*7),3,48);
            for(int i=0;i<=steps;i++)
            {
                var d=Direction(Vector3.forward,Mathf.Lerp(from,to,(float)i/steps));
                int a=Point(center+d*inner,inside);
                Point(center+d*outer,outside);
                if(i==0) continue;
                Triangle(a-2,a-1,a);
                Triangle(a,a-1,a+1);
            }
        }

        public void Star(Vector3 center, float size, float angle, Color face, Color edge, int tips = 5)
        {
            int middle = Point(center,face);
            float step = Mathf.PI/tips;
            for (int index = 0; index < tips*2; index++)
            {
                var direction = Direction(ScreenUp,angle+index*step) * size * (index%2 == 0 ? 1 : .45f);
                int current = Point(center+direction*.74f,face);
                Point(center+direction,edge);
                int next = index == tips*2-1 ? middle+1 : current+2;
                Triangle(middle,current,next);
                Triangle(current,current+1,next);
                Triangle(next,current+1,next+1);
            }
        }
    }
}
