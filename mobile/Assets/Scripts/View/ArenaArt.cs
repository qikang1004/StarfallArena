using System.Collections.Generic;
using Starfall.Mobile.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Starfall.Mobile.View
{
    internal enum SpriteView { Front, Side, Back }

    internal readonly struct SpriteFrame
    {
        public readonly Mesh Mesh;
        public readonly Material Surface;
        public readonly float ArtworkSign;

        public SpriteFrame(Mesh mesh, Material surface, bool facesLeft)
        {
            Mesh = mesh;
            Surface = surface;
            ArtworkSign = facesLeft ? -1 : 1;
        }
    }

    public sealed partial class ArenaArt : System.IDisposable
    {
        const int Ink = 0x162447, Blue = 0x2475F6, Red = 0xFB4556, Gold = 0xFFBB29;
        const int Cream = 0xFFF4D7, White = 0xFFFFFF, Cyan = 0x68F8FF;
        const float Tau = 2 * Mathf.PI;
        readonly Material material;
        readonly Material spriteTemplate;
        readonly Dictionary<string,Material> paintings = new Dictionary<string,Material>();
        static readonly Dictionary<(UnitKind,Team),Mesh> Models = new Dictionary<(UnitKind,Team),Mesh>();
        readonly Dictionary<(string,float),SpriteFrame[]> cards = new Dictionary<(string,float),SpriteFrame[]>();
        readonly HashSet<Mesh> paintingMeshes = new HashSet<Mesh>();
        internal static readonly Quaternion CameraPlane = Quaternion.Euler(55,0,0);
        internal const float GaleScale = 1.14f;
        internal enum FootTile { Blue, Red, Gold, Shadow }
        static readonly Mesh[] FootMeshes = new Mesh[4];
        readonly Material footMaterial = Resources.Load<Material>("UnitFootRings");
        static Mesh[] landscape;
        static Mesh floor;
        public ArenaArt(Material material, Material spriteTemplate)
        {
            this.material = material;
            this.spriteTemplate = spriteTemplate;
        }

        public void Dispose()
        {
            foreach (var mesh in paintingMeshes) Object.Destroy(mesh);
            paintingMeshes.Clear();
            cards.Clear();
            foreach (var surface in paintings.Values) Object.Destroy(surface);
            paintings.Clear();
        }

        public void CreateMap(Transform parent)
        {
            if (!floor)
            {
                // One 64 x 48 painted field, clamped beyond the tree line for wide views.
                var ground = new Batch();
                var white = new Color32(255,255,255,0);
                ground.Vertex(V(-64,-.078f,-48),Vector3.up,white);
                ground.Vertex(V(-64,-.078f, 48),Vector3.up,white);
                ground.Vertex(V( 64,-.078f, 48),Vector3.up,white);
                ground.Vertex(V( 64,-.078f,-48),Vector3.up,white);
                ground.Tri(0,1,2);
                ground.Tri(0,2,3);
                floor = ground.Finish("Garden floor");
            }
            Place(floor,parent);
            if (landscape == null || !landscape[0]) landscape = new Landscape().Build();
            foreach (Mesh region in landscape) Place(region, parent);
            PlaceGardens(parent);
        }

        // Source directions refer to the unmirrored PNG. Neutral camps face across the lane.
        internal static bool FacesLeft(UnitKind kind, Team team, HeroId id = HeroId.Starbud) =>
            kind != UnitKind.Hero || id == HeroId.Dusk || id == HeroId.Moss || id == HeroId.Starbud && team == Team.Red;

        SpritePose Painting(Transform root, UnitKind kind, Team team, HeroId id = HeroId.Starbud, bool ranged = false)
        {
            bool red = team == Team.Red;
            // Height is measured in the camera plane. Remove only the clear bottom gutter.
            // Horizontal pivots follow the shoes, excluding weapons and trailing scarves.
            (string name, float size, int front, int side, int back) = kind switch
            {
                UnitKind.Minion when ranged => (red ? "minion_red_ranged" : "minion_blue_ranged",1.30f,256,256,256),
                UnitKind.Minion => red ? ("minion_red",1.10f,284,240,244) : ("minion_blue",1.10f,303,188,200),
                UnitKind.Monster => ("creep_mushroom",1.31f,240,266,263),
                UnitKind.Boss => ("boss_startide",2.38f,256,256,256),
                _ => id switch
                {
                    HeroId.Starbud => red ? ("hero_flamehorn",2.70f,292,207,215) : ("hero_starbud",2.76f,211,223,221),
                    HeroId.Ember => ("hero_ember",3.00f,252,270,240),
                    HeroId.Gale => ("hero_gale",2.40f*GaleScale,261,286,301),
                    HeroId.Tide => ("hero_tide",2.74f,238,263,245),
                    HeroId.Moss => ("hero_moss",2.72f,262,257,297),
                    HeroId.Dusk => ("hero_dusk",2.76f,238,202,305),
                    _ => throw new System.ArgumentOutOfRangeException(nameof(id))
                }
            };
            if (!cards.TryGetValue((name,size),out var views))
            {
                bool brighten = name == "minion_red";
                int bottom = ranged || kind == UnitKind.Boss ? 481 : 490;
                bool left = !ranged && kind != UnitKind.Boss && FacesLeft(kind,team,id);
                views = new[] {
                    Frame("UnitSprites",name,size,front,bottom,left,brighten),
                        Frame("UnitSprites",name+"_side",size,side,bottom,brighten:brighten),
                        Frame("UnitSprites",name+"_back",size,back,bottom,brighten:brighten)
                };
                cards.Add((name,size),views);
            }
            var first = views[(int)SpriteView.Front];
            var body = Place(first.Mesh,root,first.Surface);
            body.localRotation = CameraPlane;
            var runs = kind == UnitKind.Hero ? RunningFrames(name,size,views) : null;
            return new SpritePose(body,team,views,runs);
        }

        SpriteFrame Frame(string group, string name, float size, int footX, int bottom,
            bool facesLeft = false, bool brighten = false, Mesh mesh = null)
        {
            string path = group+"/"+name;
            if (!paintings.TryGetValue(path,out var surface))
            {
                var texture = Resources.Load<Texture2D>(path);
                if (!texture) throw new System.InvalidOperationException("Missing painting: "+path);
                // The template and texture are shared assets. Only one material per painting per match.
                paintings[path] = surface = new Material(spriteTemplate) { name = name, mainTexture = texture };
                if (brighten) surface.SetColor("_Tint",new Color(1.12f,1,.96f,1));
            }
            return new SpriteFrame(mesh ? mesh : CardMesh(size,footX,bottom),surface,facesLeft);
        }

        Mesh CardMesh(float size, int footX, int bottom)
        {
            var b = new Batch();
            b.Card(new RectInt(0,0,512,bottom),Vector3.right*((256-footX)*size/512),
                Vector3.right*(size*.5f),Vector3.up*(bottom*size/512),false,White,512);
            var mesh = b.Finish("Body");
            paintingMeshes.Add(mesh);
            return mesh;
        }

        SpriteFrame[] RunningFrames(string name, float size, SpriteFrame[] views)
        {
            var key = (name+"_run",size);
            if (cards.TryGetValue(key,out var frames)) return frames;
            // V3 reserves extra transparent space for asymmetric weapons (bake_gemini_v3.py).
            float span = name == "hero_starbud" || name == "hero_gale" ? size : size*1.2f;
            var mesh = CardMesh(span,256,481);
            frames = new SpriteFrame[3*SpritePose.RunFrameCount];
            for (int view = 0; view < 3; view++)
            {
                string direction = view == (int)SpriteView.Side ? "_side" : view == (int)SpriteView.Back ? "_back" : "";
                for (int i = 0; i < SpritePose.RunFrameCount; i++)
                    frames[view*SpritePose.RunFrameCount+i] = Frame("RunCycles",name+direction+"_run_"+i,
                        span,256,481,facesLeft:views[view].ArtworkSign<0,mesh:mesh);
            }
            cards.Add(key,frames);
            return frames;
        }

        public HeroMotion CreateHero(Team team, Transform parent, HeroId id = HeroId.Starbud)
        {
            var root = FootDecal(FootTile.Shadow,parent,team+" Hero");
            return new HeroMotion(root,Painting(root,UnitKind.Hero,team,id),team,id);
        }

        public Transform CreateModel(UnitKind kind, Team team, Transform parent) =>
            CreateModel(kind,team,parent,out _,out _);

        internal Transform CreateModel(UnitKind kind, Team team, Transform parent, out SpritePose sprite,
            out PaintedStructure building, bool ranged = false)
        {
            sprite = null;
            building = null;
            if (kind == UnitKind.Hero) return CreateHero(team,parent).Root;
            if (kind == UnitKind.Anchor || kind == UnitKind.Wall) return PaintSummon(kind,team,parent);
            bool structure = kind == UnitKind.Tower || kind == UnitKind.Base;
            Transform model;
            if (structure || kind == UnitKind.Clone)
            {
                if (!Models.TryGetValue((kind,team),out var mesh) || !mesh)
                {
                    var b = new Batch();
                    bool red = team == Team.Red;
                    if (kind == UnitKind.Clone) ShadowDouble(b,red);
                    else b.Shadow((kind == UnitKind.Base ? 1.54f : 1.1f)*1.45f);
                    Models[(kind,team)] = mesh = b.Finish(team+" "+kind);
                }
                model = Place(mesh,parent);
                if (structure) building = PaintStructure(model,kind,team);
                return model;
            }
            else
            {
                model = new GameObject(team+" "+kind).transform;
                model.SetParent(parent,false);
                float scale = kind == UnitKind.Minion ? .65f : kind == UnitKind.Boss ? 1.55f : .93f;
                var shadow = FootDecal(FootTile.Shadow,model,kind+" shadow");
                shadow.localScale = V(scale,1,scale);
            }
            sprite = Painting(model,kind,team,ranged:ranged);
            return model;
        }

        Transform Place(Mesh mesh, Transform parent, Material surface = null)
        {
            var go = new GameObject(mesh.name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = surface ? surface : material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return go.transform;
        }

        // The bright band is 165 texels from the centre of a 512px cell. Leave a mip gutter.
        internal Transform FootDecal(FootTile tile, Transform parent, string name)
        {
            bool shadow = tile == FootTile.Shadow;
            int index = (int)tile;
            if (!FootMeshes[index])
            {
                const int inset = 8;
                var frame = new RectInt(index%2*512+inset,index/2*512+inset,512-2*inset,512-2*inset);
                float radius = tile == FootTile.Gold ? 1 : .76f;
                float halfWidth = shadow ? 1.06f : radius * (256-inset)/165f;
                float depth = shadow ? .85f : halfWidth;
                var batch = new Batch();
                batch.Card(frame,V(0,shadow ? .014f : .035f,-depth),Vector3.right*halfWidth,
                    Vector3.forward*(2*depth),false,White,1024,shadow ? (byte)213 : (byte)240);
                FootMeshes[index] = batch.Finish(tile+" foot decal");
            }
            var decal = Place(FootMeshes[index],parent,footMaterial);
            decal.name = name;
            decal.GetComponent<MeshRenderer>().sortingOrder = shadow ? -2 : tile == FootTile.Gold ? 0 : -1;
            return decal;
        }

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Vector3 Radial(float angle) => V(Mathf.Cos(angle), 0, Mathf.Sin(angle));
        static Color32 Tint(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        // Write directly into one indexed, single-material mesh. Smooth ellipsoids use
        // inverse-radius normals; cut stone, metal and jewels keep their sharp facets.
        sealed class Batch
        {
            readonly List<Vector3> points = new List<Vector3>();
            readonly List<Vector3> normals = new List<Vector3>();
            readonly List<Color32> colors = new List<Color32>();
            readonly List<int> indices = new List<int>();
            List<Vector2> uv;
            Vector3 offset;
            Quaternion facing = Quaternion.identity;

            public void FaceCamera(Vector3 center, float pitch)
            {
                offset = center;
                facing = Quaternion.AngleAxis(pitch, Vector3.right);
            }

            public Mesh Finish(string name, bool upload = true)
            {
                var mesh = new Mesh { name = name };
                if (points.Count > 65535) mesh.indexFormat = IndexFormat.UInt32;
                mesh.SetVertices(points);
                mesh.SetNormals(normals);
                mesh.SetColors(colors);
                if (uv != null) mesh.SetUVs(0,uv);
                mesh.SetTriangles(indices, 0);
                if (upload) mesh.UploadMeshData(true);
                return mesh;
            }

            public int Vertex(Vector3 p, Vector3 normal, Color32 color)
            {
                points.Add(offset + facing * p);
                normals.Add(facing * normal);
                colors.Add(color);
                return points.Count - 1;
            }

            public void Tri(int a, int b, int c)
            {
                indices.Add(a); indices.Add(b); indices.Add(c);
            }

            // Frames use top-left coordinates in the source atlas, before Android downsizing.
            public void Card(RectInt frame, Vector3 root, Vector3 span, Vector3 rise, bool flip, int tint,
                float atlasSize = 2048, byte opacity = 255)
            {
                float u = (flip ? frame.xMax : frame.xMin) / atlasSize;
                float v = (flip ? frame.xMin : frame.xMax) / atlasSize;
                float bottom = 1 - frame.yMax/atlasSize, top = 1 - frame.yMin/atlasSize;
                uv ??= new List<Vector2>();
                uv.Add(new Vector2(u,bottom)); uv.Add(new Vector2(u,top));
                uv.Add(new Vector2(v,top)); uv.Add(new Vector2(v,bottom));
                Quad(root-span,root-span+rise,root+span+rise,root+span,tint,opacity);
            }

            public void Face(Vector3 a, Vector3 b, Vector3 c, int color)
            {
                Vector3 n = Vector3.Cross(b - a, c - a).normalized;
                int i = Vertex(a, n, Tint(color));
                Vertex(b, n, Tint(color)); Vertex(c, n, Tint(color));
                Tri(i, i + 1, i + 2);
            }

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int color, byte opacity = 255)
            {
                Vector3 n = Vector3.Cross(b - a, c - a).normalized;
                Color32 tint = Tint(color);
                tint.a = opacity;
                int i = Vertex(a, n, tint);
                Vertex(b, n, tint); Vertex(c, n, tint); Vertex(d, n, tint);
                Tri(i, i + 1, i + 2); Tri(i, i + 2, i + 3);
            }

            public void Disc(Vector3 p, float rx, float rz, int color, int sides = 12)
            {
                int start = points.Count;
                for (int i = 0; i < sides; i++)
                {
                    float a = Tau * i / sides;
                    Vertex(p + V(rx * Mathf.Cos(a), 0, rz * Mathf.Sin(a)), Vector3.up, Tint(color));
                    if (i > 1) Tri(start, start + i, start + i - 1);
                }
            }

            public void Orb(Vector3 p, float x, float y, float z, int color, int sides = 8, int rows = 5, int bottom = 0)
            {
                Color32 high = Tint(color), low = bottom == 0 ? high : Tint(bottom);
                int pole = Vertex(p - Vector3.up * y, Vector3.down, low);
                for (int j = 1; j < rows; j++)
                {
                    float t = Mathf.PI * (j / (float)rows - .5f);
                    float r = Mathf.Cos(t), h = Mathf.Sin(t);
                    Color32 shade = Color32.Lerp(low, high, .5f + h * .5f);
                    int row = points.Count;
                    for (int i = 0; i < sides; i++)
                    {
                        Vector3 v = Radial(Tau * i / sides) * r;
                        Vector3 n = V(v.x / x, h / y, v.z / z).normalized;
                        int a = Vertex(p + V(v.x * x, h * y, v.z * z), n, shade);
                        int b = row + (i + 1) % sides;
                        if (j == 1) Tri(pole, a, b);
                        else { Tri(a - sides, a, b); Tri(a - sides, b, b - sides); }
                    }
                }
                int top = Vertex(p + Vector3.up * y, Vector3.up, high);
                for (int i = 0; i < sides; i++)
                    Tri(top - sides + i, top, top - sides + (i + 1) % sides);
            }

            public void Drum(Vector3 p, float h, float lower, float upper, int color, int sides = 10)
                => Stem(p, p + Vector3.up * h, lower, upper, color, sides);

            public void Stem(Vector3 p, Vector3 end, float lower, float upper, int color, int sides = 6)
            {
                Vector3 axis = (end - p).normalized;
                Vector3 u = Vector3.Cross(axis, Mathf.Abs(axis.z) < .95f ? Vector3.forward : Vector3.right).normalized;
                Vector3 v = Vector3.Cross(u, axis);
                int cap = points.Count;
                if (upper > 0)
                {
                    for (int i = 0; i < sides; i++)
                    {
                        float a = Tau * i / sides;
                        Vertex(end + (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * upper, axis, Tint(color));
                        if (i > 1) Tri(cap, cap + i, cap + i - 1);
                    }
                }
                Vector3 last = u;
                for (int i = 1; i <= sides; i++)
                {
                    float a = Tau * i / sides;
                    Vector3 next = u * Mathf.Cos(a) + v * Mathf.Sin(a);
                    if (upper == 0) Face(p + last * lower, end, p + next * lower, color);
                    else Quad(p + last * lower, end + last * upper, end + next * upper, p + next * lower, color);
                    last = next;
                }
            }

            // A bevelled, five-point badge in the face plane, with a raised lemon centre.
            public void Star(Vector3 p, float r, float tilt = 0)
            {
                Vector3 tip = p + Vector3.back * (.38f * r);
                Vector3 last = V(Mathf.Sin(tilt), Mathf.Cos(tilt), 0) * r;
                for (int i = 1; i <= 10; i++)
                {
                    float a = tilt + i * Tau / 10;
                    Vector3 d = V(Mathf.Sin(a), Mathf.Cos(a), 0) * (i % 2 == 0 ? r : .52f * r);
                    Vector3 inset = Vector3.back * (.19f * r);
                    Vector3 left = p + last * .8f + inset, right = p + d * .8f + inset;
                    Quad(p + last, p + d, right, left, i % 2 == 0 ? Gold : 0xFF9324);
                    Face(tip, left, right, i % 2 == 0 ? 0xFFF870 : 0xFFDE37);
                    Face(p + Vector3.forward * (.2f * r), p + d, p + last, Gold);
                    last = d;
                }
            }

            public void Shadow(float size)
            {
                // Alpha zero samples the ground. Tint multiplies the underlying lane, water or moss.
                Vector3 p = V(.035f, .009f, .025f);
                int c = Vertex(p, Vector3.up, new Color32(83,101,142,0));
                const int n = 16;
                for (int i = 0; i < n; i++)
                {
                    Vector3 d = Radial(i * Tau / n) * size;
                    d.z *= .78f;
                    int j = Vertex(p + d * .56f, Vector3.up, new Color32(139,155,186,0));
                    Vertex(p + d, Vector3.up, new Color32(255,255,255,0));
                    int k = c + 1 + 2 * ((i + 1) % n);
                    Tri(c, k, j); Tri(j, k, k + 1); Tri(j, k + 1, j + 1);
                }
            }
        }

        sealed class Landscape
        {
            readonly Dictionary<Vector2Int, Batch> regions = new Dictionary<Vector2Int, Batch>();
            readonly System.Random random = new System.Random(587);
            float Range(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            bool Chance(float p) => random.NextDouble() < p;

            Batch At(Vector3 p)
            {
                var cell = new Vector2Int(Mathf.RoundToInt(p.x/15), Mathf.RoundToInt(p.z/15));
                if (!regions.TryGetValue(cell, out Batch b)) regions[cell] = b = new Batch();
                return b;
            }

            public Mesh[] Build()
            {
                River();
                for (int z = -14; z <= 14; z += 14)
                    Bridge(At(V(0,0,z)), V(0,0,z), paintedRails:z==0);
                for (int x = -9; x <= 9; x += 18)
                {
                    Camp(V(x,0,7));
                    Camp(V(x,0,-7));
                }
                Garden();
                RiverGardens();
                var meshes = new Mesh[regions.Count];
                int i = 0;
                foreach (var pair in regions) meshes[i++] = pair.Value.Finish("Grove " + pair.Key);
                return meshes;
            }

            void River()
            {
                for (int z=-23; z<=23; z++)
                {
                    float lane = Mathf.Abs(z);
                    if (lane < 3 || Mathf.Abs(lane-14)<3 || Mathf.Abs(lane-9)<2) continue;
                    float t = z+Range(-.22f,.22f);
                    int side = Chance(.5f) ? -1 : 1;
                    var bank = V(Shore(t)+side*2.27f,-.049f,t);
                    Batch b = At(bank);
                    b.Orb(bank,.38f,Range(.12f,.26f),.29f,0xA7C4AB,7,4,0x395870);
                    b.Orb(bank+V(-.24f*side,0,.26f),.195f,.11f,.17f,0x659787,6,3);
                }
            }

            void Camp(Vector3 p)
            {
                Batch b=At(p);
                for(int i=0;i<13;i++)
                {
                    var d=Radial((i+Range(-.14f,.14f))*Tau/13);
                    var q=p+V(d.x*2.16f,-.053f,d.z*1.74f);
                    if(i%4==0) Bush(b,q,Range(.36f,.57f));
                    else b.Orb(q,Range(.19f,.36f),Range(.09f,.22f),.23f,0xB7B7C9,6,4,0x635F90);
                }
            }

            public static void Flower(Batch b, Vector3 p, int petal)
            {
                Vector3 center = p+V(0,.136f,0);
                for (int i = 0; i < 5; i++)
                {
                    Vector3 d = Radial(i*Tau/5)*.136f;
                    Vector3 t = Vector3.Cross(d,Vector3.up)*.47f;
                    b.Quad(center,center+d*.55f+t,center+d+V(0,.035f,0),center+d*.55f-t,petal);
                }
                b.Disc(center+V(0,.019f,0),.052f,.052f,Gold,6);
            }

            void Bush(Batch b, Vector3 p, float r)
            {
                b.Disc(p,r*1.49f,r*.85f,0x317B5B,9);
                for (int i = -1; i <= 1; i++)
                {
                    float h = i == 0 ? r*.59f : r*.4f;
                    b.Orb(p+V(i*r*.665f,.034f,Range(-.09f,.09f)),r*.709f,h,r*.62f,
                        Chance(.5f) ? 0xA1D059 : 0x71C665,7,4,0x1C664F);
                }
            }

            void Tree(Batch b, Vector3 p, float r)
            {
                b.Disc(p,r*1.28f,r,0x347C57,10);
                b.Drum(p,r*1.25f,r*.241f,r*.16f,0x93523E,6);
                if (Chance(.32f))
                {
                    b.Drum(p+V(0,.54f*r,0),1.38f*r,r,0,0x189468,8);
                    b.Drum(p+V(0,1.14f*r,0),1.29f*r,.801f*r,0,0x42AC72,8);
                    b.Drum(p+V(0,1.768f*r,0),1.159f*r,.601f*r,0,0x8ED26B,8);
                    return;
                }
                bool bloom = Chance(.087f);
                int leaf = bloom ? 0xFFAFBB : Chance(.5f) ? 0x81BC46 : 0x48B579;
                int shade = bloom ? 0xCD557C : 0x107353;
                b.Orb(p+V(0,1.324f*r,0),r,r*.97f,r,leaf,8,5,shade);
                b.Orb(p+V(-.296f,1.964f,.05f)*r,r*.751f,r*.726f,r*.741f,leaf,7,4,shade);
                b.Orb(p+V(.54f,1.56f,-.308f)*r,r*.636f,r*.636f,r*.663f,leaf,7,4,shade);
                if (Chance(.32f))
                    for (int i = -1; i <= 1; i++)
                        b.Orb(p+V(i*.41f,Range(1.27f,1.73f),-.908f)*r,.14f,.152f,.14f,Chance(.5f) ? Gold : Red,6,3);
            }

            void Garden()
            {
                // Reflect into one quadrant to keep all lane and camp clearances identical.
                // Sparse raised stones and blades break up the painted ground cover.
                for (int i = 0; i < 480; i++)
                {
                    Vector3 p = V(Range(-29,29),Range(-.065f,-.058f),Range(-21,21));
                    float x = Mathf.Abs(p.x), z = Mathf.Abs(p.z);
                    if (x < 3.7f || z < 2.38f || z > 17.5f || (x < 17 && Mathf.Abs(z-14) < 2.5f) ||
                        (x > 12 && x < 17 && z > 5 && z < 10) || (x > 21 && z > 8) ||
                        (x > 14 && Mathf.Abs(14*(x-25)+9*z) < 43) ||
                        (x-25)*(x-25)+z*z < 16 || (x-9)*(x-9)+(z-7)*(z-7) < 6.6f) continue;
                    Batch b = At(p);
                    if (Chance(.105f)) Bush(b,p,Range(.37f,.77f));
                    else if (Chance(.06f)) b.Orb(p,.318f,.173f,.255f,0xC6D4CE,6,4,0x647790);
                    else
                    {
                        for (int j = -1; j <= 1; j++)
                        {
                            Vector3 tip = p+V(j*.148f,Range(.139f,.29f),.085f);
                            b.Face(p+V(-.074f,0,0),tip,p+V(.074f,0,0),j == 0 ? 0xB9D966 : 0x529B46);
                        }
                        if (Chance(.27f)) Flower(b,p,Chance(.58f) ? 0xFFFDE0 : Chance(.5f) ? 0xFF87A9 : 0xFFF140);
                    }
                }
                for (float x = -51; x < 52; x += 3.24f)
                for (float z = -35; z < 36; z += 3.15f)
                {
                    Vector3 p = V(x+Range(-.72f,.72f),Range(-.072f,-.063f),z+Range(-.69f,.69f));
                    if (Mathf.Abs(p.x) < 3.1f || (Mathf.Abs(p.x) < 30 && Mathf.Abs(p.z) < 22)) continue;
                    Batch b = At(p);
                    float r = Range(1.42f,2.12f);
                    if (Chance(.85f)) Tree(b,p,r);
                    else b.Orb(p,r,r*.702f,r*.806f,0xB2C4C9,7,4,0x546287);
                    if (Chance(.54f)) Bush(b,p+V(.82f,.006f,-.97f),Range(.75f,1.17f));
                }
            }

            // Leave the three lanes, the two river camps and both spawn positions open.
            void RiverGardens()
            {
                for (int x = -1; x <= 1; x += 2)
                for (int z = -1; z <= 1; z += 2)
                {
                    foreach (var p in new[] { V(11.5f*x,-.05f,4.25f*z), V(9.86f*x,-.05f,11.35f*z) })
                        GardenBush(At(p),p,x);
                }
            }
        }
    }
}
