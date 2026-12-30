using System.Collections.Generic;
using Starfall.Mobile.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Starfall.Mobile.View
{
    public sealed partial class ArenaArt
    {
        const int Ink = 0x162447, Blue = 0x2475F6, Red = 0xFB4556, Gold = 0xFFBB29;
        const int Cream = 0xFFF4D7, White = 0xFFFFFF, Cyan = 0x68F8FF;
        const float Tau = 2 * Mathf.PI;
        readonly Material material;
        readonly Material unitMaterial;
        readonly Material unitRedMaterial;

        // Only geometry is shared. A new match can supply a different material.
        static readonly Dictionary<(UnitKind, Team), Mesh> Models = new Dictionary<(UnitKind, Team), Mesh>();
        static readonly Dictionary<(Team, HeroId, string), Mesh> HeroParts = new Dictionary<(Team, HeroId, string), Mesh>();
        internal enum FootTile { Blue, Red, Gold, Shadow }
        static readonly Mesh[] FootMeshes = new Mesh[4];
        readonly Material footMaterial = Resources.Load<Material>("UnitFootRings");
        static Mesh[] landscape;
        static Mesh floor;
        public ArenaArt(Material material, Material unitMaterial, Material unitRedMaterial)
        {
            this.material = material;
            this.unitMaterial = unitMaterial;
            this.unitRedMaterial = unitRedMaterial;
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

        public Transform CreateModel(UnitKind kind, Team team, Transform parent)
        {
            if (kind == UnitKind.Hero) return CreateHero(team, parent).Root;
            bool unit = kind == UnitKind.Minion || kind == UnitKind.Monster || kind == UnitKind.Boss;
            if (!Models.TryGetValue((kind, team), out Mesh mesh) || !mesh)
            {
                var b = new Batch(unit);
                bool red = team == Team.Red;
                switch (kind)
                {
                    case UnitKind.Minion: Minion(b, red); break;
                    case UnitKind.Tower:
                    case UnitKind.Base: Fortress(b, red, kind == UnitKind.Base); break;
                    case UnitKind.Monster:
                    case UnitKind.Boss: Mushroom(b, kind == UnitKind.Boss); break;
                    case UnitKind.Anchor: Anchor(b, red); break;
                    case UnitKind.Wall: Rampart(b, red); break;
                    case UnitKind.Clone: ShadowDouble(b, red); break;
                }
                Models[(kind, team)] = mesh = b.Finish(team + " " + kind);
            }
            var model = Place(mesh,parent,unit ? UnitSurface(team) : material);
            if (unit)
            {
                float scale = kind == UnitKind.Minion ? .65f : kind == UnitKind.Boss ? 1.55f : .93f;
                var shadow = FootDecal(FootTile.Shadow,model,kind+" shadow");
                shadow.localScale = V(scale,1,scale);
            }
            return model;
        }

        Material UnitSurface(Team team) => team == Team.Red ? unitRedMaterial : unitMaterial;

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
            readonly bool unit;
            byte outline;
            public Batch(bool unit = false) => this.unit = unit;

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
                if (unit) color.a = outline;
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
                // Unit alpha scales the inverted hull on smooth volumes only. Skip tiny eyes and trim.
                if (unit) outline = (byte)(255 * Mathf.InverseLerp(.065f,.21f,Mathf.Min(x,y)));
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
                outline = 0;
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

        public HeroMotion CreateHero(Team team, Transform parent, HeroId id = HeroId.Starbud)
        {
            bool red = team == Team.Red;
            // Only the default red Starbud uses the horned rival model.
            int suit = red ? 0x9B2331 : 0x165EDC, skin = red ? 0xFF6A48 : 0xFFF8DC;
            int trim = red ? 0x501823 : 0x132957;
            bool alternate = id != HeroId.Starbud;
            Transform Part(string name, Transform joint, Vector3 pivot, System.Action<Batch> build)
            {
                if (!HeroParts.TryGetValue((team,id,name),out var mesh) || !mesh)
                {
                    var batch = new Batch(true);
                    build(batch);
                    HeroParts[(team,id,name)] = mesh = batch.Finish(name);
                }
                var part = Place(mesh,joint,UnitSurface(team));
                part.localPosition = pivot;
                return part;
            }

            var root = FootDecal(FootTile.Shadow,parent,team + " Hero");
            if (id == HeroId.Gale) return GaleHero(root,red,Part);
            if (alternate) (suit, skin, trim) = HeroPalette(id);
            var body = Part("Body",root,Vector3.zero,batch =>
            {
                batch.Orb(V(0,.395f,-.12f), .39f,.21f,.32f, suit, 12, 6);
                batch.Orb(V(0,.67f,-.08f), .39f,.35f,.34f, alternate ? suit : red ? 0xDE382F : White, 12, 6,
                    alternate || red ? trim : 0xABCDFB);
                batch.Drum(V(0,.46f,-.12f), .075f,.396f,.39f, trim, 12);
                if (alternate) HeroOutfit(batch,id,trim);
                else
                {
                    // The collar opens onto a single raised clasp, visible below the chin.
                    for (int s=-1;s<=1;s+=2)
                        Plume(batch,V(0,.532f,-.524f),V(.252f*s,.59f,-.515f),V(.398f*s,.777f,-.24f),
                            .1f,red ? 0xFF6930 : 0x277DFF,trim,Vector3.back);
                    batch.Orb(V(0,.486f,-.561f),.186f,.152f,.075f,0xFFDE63,10,5,Bronze);
                    batch.Orb(V(0,.491f,-.595f),.147f,.124f,.061f,trim,10,5);
                    batch.Star(V(0,.496f,-.654f),.143f);
                }
            });
            Transform Foot(int side) => Part(side < 0 ? "Left foot" : "Right foot",body,V(side*.223f,.35f,-.17f),batch =>
            {
                batch.Orb(V(0,-.095f,0), .123f,.14f,.135f, Cream);
                batch.Orb(V(0,-.255f,-.11f), .202f,.092f,.291f, White, 10, 4,0x8FB1DE);
                batch.Orb(V(0,-.189f,-.09f), .19f,.126f,.25f, suit, 10, 6,trim);
                batch.Orb(V(0,-.193f,-.281f), .166f,.085f,.111f, Cream, 8, 4);
                batch.Stem(V(-.085f*side,-.102f,-.182f), V(.093f*side,-.11f,-.145f),.029f,.03f,White,5);
            });
            Transform Arm(int side) => Part(side < 0 ? "Left arm" : "Right arm",body,V(side*.409f,.652f,-.104f),batch =>
            {
                batch.Orb(Vector3.zero,.18f,.192f,.178f,alternate ? suit : red ? 0xFFAC26 : White,8,5,trim);
                var elbow = V(side*.041f,-.042f,-.018f);
                var wrist = V(side*.153f,-.19f,-.132f);
                batch.Stem(elbow,wrist,.154f,.161f,suit,8);
                batch.Stem(Vector3.Lerp(elbow,wrist,.59f),wrist,.169f,.171f,red ? Red : Blue,8);
                batch.Stem(wrist,Vector3.LerpUnclamped(elbow,wrist,1.21f),.17f,.16f,Gold,8);
                batch.Orb(V(side*.182f,-.247f,-.174f),.16f,.17f,.16f,skin,8,5,alternate ? trim : red ? 0xAE203D : 0xFFBE8C);
                if (alternate) HeroWeapon(batch,id,side);
                else if (side == (red ? -1 : 1)) Wand(batch,side,red);
            });
            var head = Part("Head",body,V(0,1.34f,.062f),batch =>
            {
                if (alternate) { HeroHead(batch,id,skin,trim); return; }
                batch.Orb(V(0,-.032f,.038f), .755f,.706f,.675f, trim, 18, 10);
                batch.Orb(Vector3.zero, .751f,.697f,.708f, skin, 20, 12, red ? 0xD32733 : 0xFFDCB2);
                if (red) FireFace(batch);
                else StarFace(batch);
                for (int side = -1; side <= 1; side += 2)
                    batch.Stem(V(0,-.441f,-.553f), V(.112f*side,-.392f,-.58f), .024f,.022f, Ink);
            });
            var eyes = Part("Eyes",head,Vector3.zero,batch =>
            {
                if (alternate) HeroEyes(batch,id);
                else if (red) FireEyes(batch);
                else StarEye(batch);
            });
            var crest = Part("Crest",head,V(0,.6f,0),batch =>
            {
                if (alternate) HeroCrest(batch,id);
                else if (red)
                {
                    Lock(batch,V(0,-.125f,0),V(-.23f,.236f,-.119f),V(.156f,.542f,.03f),.183f,0xFFED5A,0xF94A18);
                    Lock(batch,V(.08f,-.046f,-.128f),V(.237f,.11f,-.178f),V(.285f,.298f,-.061f),.096f,Gold,0xE9341B);
                }
                else
                {
                    batch.Drum(V(0,.02f,0),.111f,.153f,.095f,Blue,10);
                    batch.Drum(V(0,.122f,0),.052f,.101f,.089f,Gold,10);
                    batch.Stem(Vector3.zero, V(.044f,.279f,0), .055f,.043f, Blue, 8);
                    batch.Stem(V(.032f,.258f,0), V(.265f,.485f,0), .048f,.046f, Blue, 8);
                    batch.Star(V(.294f,.515f,0), .269f,.18f);
                }
            });
            return new HeroMotion(root,body,head,eyes,crest,Arm(-1),Arm(1),Foot(-1),Foot(1),red);
        }

        // Built into the attacking hand so the existing swing, recoil and death poses carry the wand.
        static void Wand(Batch b, int side, bool red)
        {
            var grip = V(.184f*side,-.247f,-.18f);
            var head = grip + V(.63f*side,.62f,.10f);
            var axis = (head-grip).normalized;
            b.Stem(grip-axis*.24f,head,.057f,.067f,red ? 0x542336 : 0x195CCA,8);
            b.Stem(grip-axis*.26f,grip-axis*.174f,.066f,.071f,Gold,8);
            b.Stem(head-axis*.31f,head-axis*.19f,.087f,.10f,0xFFD54D,8);
            b.FaceCamera(head,47);
            if (!red)
            {
                b.Star(Vector3.zero,.319f,-.18f);
                b.Orb(V(0,0,-.123f),.072f,.074f,.045f,White,8,4,Cyan);
                return;
            }
            b.Orb(Vector3.zero,.219f,.219f,.20f,0xDA4430,10,6,0x50152B);
            for (int i=0;i<6;i++)
            {
                float a = i*Tau/6;
                var d = V(Mathf.Cos(a),Mathf.Sin(a),0);
                b.Stem(d*.16f,d*.322f,.087f,0,0xFFE068,5);
            }
            b.Orb(V(0,0,-.157f),.123f,.123f,.083f,0xFFF69B,8,4,0xFF7923);
        }

        static void StarFace(Batch b)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                var hinge = V(s*.746f,.011f,-.055f);
                Plume(b,hinge,V(s*1.032f,.142f,.023f),V(s*1.028f,.408f,.119f),.124f,White,Blue,Vector3.back);
                Plume(b,hinge,V(s*.982f,-.021f,.028f),V(s*1.084f,.136f,.109f),.089f,Cyan,Blue,Vector3.back);
                b.Orb(hinge,.142f,.258f,.222f,Blue,10,6,0x102E8B);
                b.Orb(hinge+V(s*.077f,.012f,-.156f),.084f,.128f,.072f,0xFFF067,8,5,0xF98720);
                b.Orb(V(s*.48f,-.234f,-.493f), .11f,.054f,.062f, 0xFF9C92, 10, 4);
            }
        }

        static void StarEye(Batch b)
        {
            // One continuous convex lens instead of five mostly hidden spheres.
            const int sides = 28;
            int previous = -1;
            void Ring(float radius, float depth, int top, int bottom)
            {
                int first = 0;
                for (int i=0;i<sides;i++)
                {
                    float angle = Tau*i/sides;
                    var d = V(Mathf.Cos(angle),Mathf.Sin(angle),0);
                    var n = (d*(radius*radius*4)+Vector3.back*.67f).normalized;
                    int at = b.Vertex(V(0,.039f,-depth)+d*radius,n,Color32.Lerp(Tint(bottom),Tint(top),.5f+.5f*d.y));
                    if (i==0) first=at;
                    if (previous<0) continue;
                    int j=(i+1)%sides;
                    b.Tri(previous+i,at,previous+j);
                    b.Tri(at,first+j,previous+j);
                }
                previous = first;
            }
            Ring(.447f,.453f,Ink,Ink);
            Ring(.464f,.621f,0x132455,0x184599);
            Ring(.425f,.673f,0x152455,0x1A539A);
            Ring(.417f,.68f,White,0xBCDDFD);
            Ring(.35f,.744f,White,White);
            Ring(.339f,.75f,Ink,0x1641AC);
            Ring(.309f,.78f,0x081A68,0x009AEC);
            Ring(.293f,.804f,0x0F45FC,0x64FFFF);
            Ring(.22f,.891f,0x0B36D1,0x17CFFF);
            Ring(.211f,.895f,0x0C1641,0x103685);
            int center = b.Vertex(V(0,.039f,-.964f),Vector3.back,Tint(0x070F39));
            for (int i=0;i<sides;i++) b.Tri(center,previous+(i+1)%sides,previous+i);
            b.Orb(V(-.096f,.181f,-.937f), .102f,.102f,.048f, White, 10, 6);
            b.Orb(V(.143f,.01f,-.944f), .046f,.046f,.027f, White, 8, 4);
            b.Star(V(.115f,-.128f,-.908f), .067f,-.18f);
        }

        static void FireEyes(Batch batch)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                batch.Orb(V(.268f*side,-.038f,-.644f), .173f,.2f,.079f, 0x531940, 12, 6);
                batch.Orb(V(.268f*side,-.044f,-.673f), .137f,.153f,.068f, 0xFFF482, 12, 6, 0xFFB72B);
                batch.Orb(V(.253f*side,-.037f,-.724f), .061f,.112f,.034f, Ink);
                batch.Orb(V(.253f*side-.018f,.013f,-.758f), .034f,.04f,.016f, White, 8, 4);
            }
        }

        static void FireFace(Batch b)
        {
            const int Plum = 0x531940;
            for (int s = -1; s <= 1; s += 2)
            {
                b.Orb(V(.677f*s,.005f,0), .197f,.21f,.193f, 0xB52647);
                Vector3 bend = V(.807f*s,.655f,.016f);
                b.Stem(V(.48f*s,.35f,.024f),bend,.242f,.146f,Plum,9);
                b.Orb(bend,.148f,.144f,.147f,Plum,8,4);
                b.Stem(bend,V(.825f*s,.741f,-.01f),.157f,.137f,0xFF8525,9);
                b.Stem(V(.825f*s,.737f,-.01f),V(.736f*s,1.016f,-.09f),.137f,0,0xFFDB46,9);
                b.Stem(V(.098f*s,.071f,-.72f), V(.47f*s,.231f,-.568f), .067f,.051f, Plum, 8);
                b.Stem(V(.101f*s,-.392f,-.601f), V(.122f*s,-.51f,-.591f), .049f,0, White);
                Plume(b,V(.382f*s,-.243f,-.573f),V(.551f*s,-.202f,-.508f),V(.681f*s,-.041f,-.326f),
                    .054f,0xFFE15A,0xFF8525,Vector3.back);
            }
            b.Star(V(0,.368f,-.608f), .111f);
        }

        static void Minion(Batch b, bool red)
        {
            int cloth = red ? 0xEE4239 : 0x338EFF, shade = red ? 0x681524 : 0x102658;
            int shine = red ? 0xFFDE79 : 0x91FCFF;
            b.Orb(V(0,.313f,0), .295f,.236f,.23f, shade, 8, 4, Ink);
            for (int s = -1; s <= 1; s += 2)
                b.Orb(V(.163f*s,.117f,-.094f), .129f,.117f,.166f, cloth, 6, 4,shade);
            b.Orb(V(-.315f,.356f,-.22f), .176f,.202f,.088f, 0xFFDB64, 8, 4,Bronze);
            b.Orb(V(-.315f,.371f,-.252f), .135f,.153f,.079f, cloth, 8, 4,shade);

            // The curved blade has a pale ridge and a saturated cutting edge.
            var guard = V(.39f,.427f,-.23f);
            b.Stem(V(.308f,.27f,-.27f),guard,.05f,.05f,shade);
            b.Stem(guard+V(-.14f,.079f,0),guard+V(.14f,-.079f,0),.046f,.046f,0xFFDB57);
            Plume(b,guard,V(.553f,.676f,-.23f),V(.68f,.969f,-.11f),.081f,
                red ? 0xFFF197 : 0xE3FFFF,red ? 0xFF570F : 0x13CFFF,V(0,.74f,-.67f));
            if (red)
            {
                var pole = V(-.335f,1.133f,.16f);
                b.Stem(V(-.246f,.35f,.12f),pole,.032f,.027f,Bronze,5);
                b.Orb(pole,.052f,.06f,.05f,Gold,6,4);
                b.FaceCamera(pole,44);
                var fold = V(-.218f,.044f,-.038f);
                var hem = V(0,-.208f,0);
                b.Quad(Vector3.zero,hem,fold+hem,fold,0xF83926);
                var notch = V(-.348f,-.092f,.005f);
                b.Face(fold,fold+hem,notch,0xCC1B26);
                b.Face(fold,notch,V(-.504f,.019f,.036f),0xFF4931);
                b.Face(notch,fold+hem,V(-.487f,-.218f,.036f),0xBA1425);
                b.Stem(Vector3.zero,fold,.019f,.019f,0xFFCC4C,4);
            }
            b.FaceCamera(V(0,.624f,0), 42);
            b.Orb(Vector3.zero, .397f,.363f,.351f, cloth, 12, 6, shade);
            b.Orb(V(0,-.012f,-.179f), .33f,.25f,.213f, red ? 0x40151C : 0x17234B, 12, 6,0x090F24);
            b.Orb(V(0,.172f,-.222f), .35f,.057f,.166f, 0xFFF08B, 10, 4, 0xE48D23);
            b.Stem(V(0,.248f,0), V(-.075f,.51f,.027f), .169f,0, red ? 0xFFAC38 : 0x51EDFF);
            for (int s = -1; s <= 1; s += 2)
                b.Orb(V(s*.103f,-.01f,-.383f), .045f,.086f,.026f, White, 6, 4,shine);
        }

        static void Mushroom(Batch b, bool boss)
        {
            float r = boss ? 1.69f : 1;
            for (int s = -1; s <= 1; s += 2)
                b.Orb(V(.225f*s,.136f,-.13f) * r, .16f*r,.136f*r,.191f*r, 0x783E75, 8, 4,0x412647);
            b.FaceCamera(V(0,.557f,.014f)*r, 38);
            b.Orb(Vector3.zero, .473f*r,.488f*r,.469f*r, 0xFFF2D1, 12, 8, 0xEAB78F);
            b.Orb(V(0,.454f,.058f)*r, .687f*r,.308f*r,.633f*r, 0xFFE2B4, 16, 6,0xD98E86);
            b.Orb(V(0,.569f,.073f)*r, .717f*r,.474f*r,.672f*r, boss ? 0xFF5376 : 0xE287F6, 16, 8, boss ? 0xAC204F : 0x65237F);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Orb(V(.157f*s,-.058f,-.441f)*r, .053f*r,.097f*r,.034f*r, Ink, 7, 4);
                b.Orb(V(.157f*s-.012f,-.024f,-.471f)*r, .02f*r,.024f*r,.012f*r, White, 6, 4);
                b.Orb(V(.281f*s,-.154f,-.357f)*r, .074f*r,.041f*r,.034f*r, 0xFF877A, 6, 4);
                b.Orb(V(.35f*s,.652f,-.503f)*r, .118f*r,.097f*r,.069f*r, Cream, 8, 4,0xFFC9A8);
                b.Orb(V(.432f*s,-.165f,-.065f)*r, .123f*r,.117f*r,.152f*r, Cream, 7, 4);
            }
            b.Orb(V(0,-.185f,-.435f)*r, .065f*r,.04f*r,.026f*r, Ink, 6, 4);
            b.Star(V(0,.556f,-.615f)*r, .15f*r);
            if (!boss) return;
            b.Drum(V(0,.954f,.032f)*r, .156f*r,.31f*r,.36f*r, Gold, 8);
            for (int i = 0; i < 6; i++)
            {
                Vector3 p = Radial(i*Tau/6) * .295f + V(0,1.078f,.032f);
                b.Drum(p*r, .211f*r,.111f*r,0, 0xFFDC49, 5);
                b.Orb((p+V(0,.204f,0))*r, .043f*r,.051f*r,.043f*r, Cyan, 6, 4);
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
                    Bridge(At(V(0,0,z)), V(0,0,z));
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
                    var bank = V(3.44f*x,-.056f,6.15f*z);
                    Riverbank(At(bank),bank,x);
                    var rock = V(12.7f*x,-.05f,4.8f*z);
                    MossRock(At(rock),rock,x);
                    var grove = V(5.05f*x,-.05f,10.24f*z);
                    MossRock(At(grove),grove,-x);
                    foreach (var p in new[] { V(5.42f*x,-.05f,5.68f*z), V(11.5f*x,-.05f,4.25f*z),
                        V(4.03f*x,-.05f,9.48f*z), V(18.94f*x,-.05f,2.95f*z), V(9.86f*x,-.05f,11.35f*z) })
                        GardenBush(At(p),p,x);
                }
            }
        }
    }
}
