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

        // Only geometry is shared. A new match can supply a different material.
        static readonly Dictionary<(UnitKind, Team), Mesh> Models = new Dictionary<(UnitKind, Team), Mesh>();
        static readonly Dictionary<(Team, HeroId, string), Mesh> HeroParts = new Dictionary<(Team, HeroId, string), Mesh>();
        static Mesh[] landscape;
        static Mesh floor;
        public ArenaArt(Material material) => this.material = material;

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
        }

        public Transform CreateModel(UnitKind kind, Team team, Transform parent)
        {
            if (kind == UnitKind.Hero) return CreateHero(team, parent).Root;
            if (!Models.TryGetValue((kind, team), out Mesh mesh) || !mesh)
            {
                var b = new Batch();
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
            return Place(mesh, parent);
        }

        Transform Place(Mesh mesh, Transform parent)
        {
            var go = new GameObject(mesh.name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return go.transform;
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
            Vector3 offset;
            Quaternion facing = Quaternion.identity;

            public void FaceCamera(Vector3 center, float pitch)
            {
                offset = center;
                facing = Quaternion.AngleAxis(pitch, Vector3.right);
            }

            public Mesh Finish(string name)
            {
                var mesh = new Mesh { name = name };
                if (points.Count > 65535) mesh.indexFormat = IndexFormat.UInt32;
                mesh.SetVertices(points);
                mesh.SetNormals(normals);
                mesh.SetColors(colors);
                mesh.SetTriangles(indices, 0);
                mesh.UploadMeshData(true);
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

            public void Face(Vector3 a, Vector3 b, Vector3 c, int color)
            {
                Vector3 n = Vector3.Cross(b - a, c - a).normalized;
                int i = Vertex(a, n, Tint(color));
                Vertex(b, n, Tint(color)); Vertex(c, n, Tint(color));
                Tri(i, i + 1, i + 2);
            }

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int color)
            {
                Vector3 n = Vector3.Cross(b - a, c - a).normalized;
                int i = Vertex(a, n, Tint(color));
                Vertex(b, n, Tint(color)); Vertex(c, n, Tint(color)); Vertex(d, n, Tint(color));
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

        public HeroMotion CreateHero(Team team, Transform parent, HeroId id = HeroId.Starbud)
        {
            bool red = team == Team.Red;
            // Only the default red Starbud uses the horned rival model.
            int suit = red ? 0x782952 : 0x2065EF, skin = red ? 0xFF6346 : Cream;
            int trim = red ? 0x481B41 : 0x183782;
            bool alternate = id != HeroId.Starbud;
            Transform Part(string name, Transform joint, Vector3 pivot, System.Action<Batch> build)
            {
                if (!HeroParts.TryGetValue((team,id,name),out var mesh) || !mesh)
                {
                    var batch = new Batch();
                    build(batch);
                    HeroParts[(team,id,name)] = mesh = batch.Finish(name);
                }
                var part = Place(mesh,joint);
                part.localPosition = pivot;
                return part;
            }

            var root = Part(team + " Hero",parent,Vector3.zero,batch => batch.Shadow(.75f));
            if (id == HeroId.Gale) return GaleHero(root,red,Part);
            if (alternate) (suit, skin, trim) = HeroPalette(id);
            var body = Part("Body",root,Vector3.zero,batch =>
            {
                batch.Orb(V(0,.395f,-.12f), .39f,.21f,.32f, suit, 12, 6);
                batch.Orb(V(0,.67f,-.08f), .39f,.35f,.34f, alternate ? suit : red ? 0xBC2943 : White, 12, 6,
                    alternate || red ? trim : 0xABCDFB);
                batch.Drum(V(0,.46f,-.12f), .075f,.396f,.39f, trim, 12);
                if (alternate) HeroOutfit(batch,id,trim);
                else
                {
                    // The collar opens onto a single raised clasp, visible below the chin.
                    for (int s=-1;s<=1;s+=2)
                        Plume(batch,V(0,.532f,-.524f),V(.252f*s,.59f,-.515f),V(.398f*s,.777f,-.24f),
                            .1f,red ? 0xFF7842 : Blue,trim,Vector3.back);
                    batch.Star(V(0,.534f,-.557f),.13f);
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
            });
            var head = Part("Head",body,V(0,1.34f,.062f),batch =>
            {
                if (alternate) { HeroHead(batch,id,skin,trim); return; }
                batch.Orb(V(0,-.032f,.038f), .755f,.706f,.675f, trim, 18, 10);
                batch.Orb(Vector3.zero, .751f,.697f,.708f, skin, 20, 12, red ? 0xF23250 : 0xFFD8AF);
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
            b.Orb(V(-.096f,.181f,-.923f), .09f,.09f,.046f, White, 10, 6);
            b.Orb(V(.143f,.01f,-.928f), .042f,.042f,.025f, White, 8, 4);
            b.Star(V(.115f,-.128f,-.908f), .067f,-.18f);
        }

        static void FireEyes(Batch batch)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                batch.Orb(V(.268f*side,-.038f,-.644f), .173f,.2f,.079f, 0x531940, 12, 6);
                batch.Orb(V(.268f*side,-.044f,-.673f), .137f,.153f,.068f, 0xFFF482, 12, 6, 0xFFB72B);
                batch.Orb(V(.253f*side,-.037f,-.724f), .061f,.112f,.034f, Ink);
                batch.Orb(V(.253f*side-.016f,.012f,-.754f), .025f,.031f,.014f, White, 6, 4);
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
            int cloth = red ? Red : Blue, shine = red ? 0xFFEF87 : Cyan;
            b.Shadow(.48f);
            b.Orb(V(0,.313f,0), .29f,.232f,.23f, Ink, 7, 4);
            for (int s = -1; s <= 1; s += 2)
                b.Orb(V(.163f*s,.117f,-.094f), .129f,.117f,.166f, cloth, 6, 4);
            b.Orb(V(-.302f,.356f,-.22f), .17f,.194f,.088f, Gold, 8, 4);
            b.Orb(V(-.302f,.371f,-.251f), .137f,.157f,.079f, cloth, 8, 4);
            b.Stem(V(.377f,.367f,-.17f), V(.565f,.893f,-.16f), .085f,.024f, 0xEAFBFF, 4);
            b.Stem(V(.266f,.45f,-.17f), V(.535f,.354f,-.17f), .044f,.044f, Gold, 4);
            b.FaceCamera(V(0,.61f,0), 42);
            b.Orb(Vector3.zero, .375f,.344f,.338f, cloth, 10, 6);
            b.Orb(V(0,-.012f,-.179f), .322f,.25f,.207f, Ink, 10, 6);
            b.Orb(V(0,.168f,-.22f), .339f,.051f,.161f, Gold, 8, 4);
            b.Stem(V(0,.24f,0), V(-.075f,.528f,.027f), .174f,0, red ? 0xFF982B : 0x40DFFA);
            for (int s = -1; s <= 1; s += 2)
                b.Orb(V(s*.1f,-.01f,-.377f), .044f,.088f,.026f, shine, 6, 4);
        }

        static void Mushroom(Batch b, bool boss)
        {
            float r = boss ? 1.69f : 1;
            b.Shadow(.71f*r);
            for (int s = -1; s <= 1; s += 2)
                b.Orb(V(.225f*s,.136f,-.13f) * r, .16f*r,.136f*r,.191f*r, 0x71396B, 8, 4);
            b.FaceCamera(V(0,.557f,.014f)*r, 38);
            b.Orb(Vector3.zero, .473f*r,.488f*r,.469f*r, Cream, 12, 8, 0xFFC997);
            b.Orb(V(0,.454f,.058f)*r, .665f*r,.323f*r,.619f*r, 0xFFDDAB, 14, 6);
            b.Orb(V(0,.569f,.073f)*r, .678f*r,.464f*r,.653f*r, boss ? 0xFF4F76 : 0xC67AFF, 14, 8, boss ? 0xAC204F : 0x7536B9);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Orb(V(.157f*s,-.058f,-.441f)*r, .053f*r,.097f*r,.034f*r, Ink, 7, 4);
                b.Orb(V(.281f*s,-.154f,-.357f)*r, .074f*r,.041f*r,.034f*r, 0xFF877A, 6, 4);
                b.Orb(V(.35f*s,.652f,-.463f)*r, .107f*r,.093f*r,.057f*r, Cream, 7, 4);
                b.Orb(V(.432f*s,-.165f,-.065f)*r, .123f*r,.117f*r,.152f*r, Cream, 7, 4);
            }
            b.Orb(V(0,-.185f,-.435f)*r, .065f*r,.04f*r,.026f*r, Ink, 6, 4);
            b.Star(V(0,.556f,-.592f)*r, .145f*r);
            if (!boss) return;
            b.Drum(V(0,.954f,.032f)*r, .156f*r,.31f*r,.36f*r, Gold, 8);
            for (int i = 0; i < 6; i++)
            {
                Vector3 p = Radial(i*Tau/6) * .295f + V(0,1.078f,.032f);
                b.Drum(p*r, .211f*r,.111f*r,0, 0xFFDC49, 5);
                b.Orb((p+V(0,.204f,0))*r, .043f*r,.051f*r,.043f*r, Cyan, 6, 4);
            }
        }

        static void Fortress(Batch b, bool red, bool home)
        {
            int accent = red ? Red : Blue, glow = red ? 0xFFAB78 : Cyan;
            int dark = red ? 0x892952 : 0x224AAE;
            const int Slate = 0x44547F;
            float r = home ? 1.49f : 1.07f;
            float deck = home ? 1.03f : 1.47f;
            b.Shadow(r*1.42f);
            b.Drum(Vector3.zero, .235f,r,r*.915f, Slate, 12);
            b.Drum(V(0,.232f,0), .094f,r*.935f,r*.935f, Gold, 12);
            b.Drum(V(0,.319f,0), deck-.49f,r*.88f,r*.71f, Cream, 12);
            b.Drum(V(0,.43f,0), .16f,r*.885f,r*.873f, accent, 12);
            b.Drum(V(0,deck-.18f,0), .153f,r*.795f,r*.957f, Slate, 12);
            b.Drum(V(0,deck-.04f,0), .103f,r*.975f,r*.975f, Gold, 12);
            b.Drum(V(0,deck+.06f,0), .099f,r*.909f,r*.909f, accent, 12);
            b.Disc(V(0,deck+.165f,0), r*.756f,r*.756f, glow, 12);
            b.Disc(V(0,deck+.171f,0), r*.657f,r*.657f, dark, 12);
            int count = home ? 8 : 6;
            for (int i = 0; i < count; i++)
            {
                Vector3 d = Radial(Tau * i / count);
                Vector3 foot = d * (.843f*r) + Vector3.up * (deck+.11f);
                b.Drum(foot, .325f, .186f*r,.158f*r, Cream, 6);
                b.Drum(foot + Vector3.up*.32f, .078f,.193f*r,.19f*r, Gold, 6);
                b.Drum(foot + Vector3.up*.395f, home ? .41f : .119f,.139f*r,0, glow, 6);
                if (!home) b.Stem(d*.846f+V(0,.676f,0), d*.76f+V(0,1.29f,0), .098f,.077f, Slate);
            }

            // Swept enamel wings distinguish the home shrine from a forward tower.
            for (int side=-1; side<=1; side+=2)
            {
                var socket=V(side*r*.71f,deck+.19f,-.18f);
                var elbow=V(side*r*1.32f,deck+.42f,-.11f);
                var fin=V(side*r*(home ? 1.23f : 1.06f),deck+(home ? 1.56f : .87f),.04f);
                Plume(b,socket,elbow,fin,r*.169f,glow,dark,Vector3.back);
                if (home) Plume(b,socket,elbow+V(.29f*side,-.31f,0),fin+V(.64f*side,-.64f,.13f),
                    .174f,Cream,Gold,Vector3.back);
            }

            // A pale inner facet reflects the primary light without washing out team colour.
            float belt = home ? 2.36f : 2.22f, width = home ? .899f : .555f;
            Vector3 tip = V(0,home ? 3.6f : 2.84f,0), bottom = V(0,deck+.159f,0);
            for (int i = 0; i < 8; i++)
            {
                Vector3 a = Radial(i*Tau/8)*width + V(0,belt,0);
                Vector3 d = Radial((i+1)*Tau/8)*width + V(0,belt,0);
                var ridge=Vector3.Lerp((a+d)*.5f,tip,.46f);
                ridge+=Radial((i+.5f)*Tau/8)*(.12f*width);
                b.Face(a,tip,ridge,i%3==0 ? Cream : glow);
                b.Face(ridge,tip,d,i%2==0 ? glow : accent);
                b.Face(a,ridge,d,i%3==0 ? glow : accent);
                b.Face(bottom,a,d,i%2==0 ? dark : accent);
            }
            b.Drum(V(0,belt-.052f,0), .088f,width+.029f,width+.029f, Gold, 8);
            b.FaceCamera(V(0,belt+.018f,-width-.019f), 26);
            b.Star(Vector3.zero, width*.304f);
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
                for (int z = -14; z <= 14; z += 14) Bridge(z);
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
                    float center = .43f*Mathf.Sin(t*.45f)+.19f*Mathf.Sin(t*1.35f);
                    var bank = V(center+side*2.27f,-.049f,t);
                    Batch b = At(bank);
                    b.Orb(bank,.38f,Range(.12f,.26f),.29f,0xA7C4AB,7,4,0x395870);
                    b.Orb(bank+V(-.24f*side,0,.26f),.195f,.11f,.17f,0x659787,6,3);
                    var pad = bank-V(Range(.45f,.9f)*side,0,.39f);
                    b.Disc(pad,.32f,.238f,0x216764,10);
                    b.Disc(pad+V(-.04f,.006f,.035f),.277f,.201f,0x83C462,10);
                    if (Chance(.6f)) Flower(b,pad,0xFF9DB1);
                }
            }

            void Bridge(int z)
            {
                Batch b = At(V(0,0,z));
                for (int s=-1; s<=1; s+=2)
                for (int i=-1; i<=1; i+=2)
                {
                    // Flared, low lanterns leave the centre and exits open to passing units.
                    var p = V(i*2.69f,-.064f,z+s*1.95f);
                    int frame = i < 0 ? 0x345590 : 0x9D4556;
                    b.Drum(p,.14f,.27f,.224f,0x3C4258,8);
                    b.Drum(p+V(0,.135f,0),.18f,.226f,.158f,frame,8);
                    b.Drum(p+V(0,.309f,0),.06f,.21f,.21f,0xE7AF52,8);
                    b.Orb(p+V(0,.417f,0),.148f,.192f,.148f,0xFFF6C8,8,5,i<0 ? 0x57CADD : 0xFC986B);
                    b.Drum(p+V(0,.516f,0),.172f,.181f,0,frame,6);
                    b.Orb(p+V(0,.687f,0),.07f,.092f,.07f,Gold,6,3);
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

            static void Flower(Batch b, Vector3 p, int petal)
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
                for (int i = 0; i < 1450; i++)
                {
                    Vector3 p = V(Range(-29,29),Range(-.065f,-.058f),Range(-21,21));
                    float x = Mathf.Abs(p.x), z = Mathf.Abs(p.z);
                    if (x < 2.98f || z < 2.38f || (x < 17 && Mathf.Abs(z-14) < 2.5f) ||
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

            // Low, walk-through fern islands frame the crossings without hiding a hero.
            void RiverGardens()
            {
                foreach (int x in new[] { -1,1 })
                foreach (int z in new[] { -1,1 })
                {
                    foreach (Vector3 center in new[] { V(5.15f*x,-.048f,z*5.6f), V(12.7f*x,-.048f,z*4.8f), V(5*x,-.048f,z*10.4f) })
                    {
                        Batch b=At(center);
                        b.Disc(center,1.87f,1.14f,0x3B935A,15);
                        b.Disc(center+V(0,.003f,0),1.55f,1,0x22694E,14);
                        for (int s=-1;s<=1;s++)
                        {
                            var stone=center+V(.8f*s,.013f,Range(-.24f,.2f));
                            float h=Range(.36f,.71f);
                            b.Orb(stone,.72f,h,.67f,0xa4b9af,7,4,0x364761);
                            b.Orb(stone+V(0,.82f*h,0),.6f,.21f,.49f,0x96C84C,7,4,0x168c4b);
                            Bush(b,stone+V(.22f,.028f,-.65f),Range(.43f,.72f));
                        }
                        // Fans grow out from the stones. The broad midrib catches the sun.
                        for (int i=0;i<12;i++)
                        {
                            float bearing=Tau*(i+Range(-.28f,.28f))/12;
                            var angle=Radial(bearing);
                            var root=center+V(angle.x*1.41f,.045f,angle.z*.81f);
                            if(i%3==0) Flower(b,root+angle*.48f,Chance(.5f)?0xFF8AB8:0xFFF8AB);
                            for(int k=-1;k<=1;k++)
                            {
                                var d=Radial(bearing+k*.61f);
                                var mid=root+d*.28f+Vector3.up*Range(.27f,.44f);
                                var side=Vector3.Cross(d,Vector3.up)*.15f;
                                var ridge=mid+Vector3.up*.11f;
                                var tip=root+d*Range(.51f,.82f)+Vector3.up*Range(.13f,.37f);
                                b.Face(root,mid+side,ridge,0x449551);
                                b.Face(mid+side,tip,ridge,0x8ABF4C);
                                b.Face(tip,mid-side,ridge,0xB6D65C);
                                b.Face(mid-side,root,ridge,0x6BB345);
                            }
                        }
                    }
                }
            }
        }
    }
}
