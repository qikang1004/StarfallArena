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

        public ArenaArt(Material material) => this.material = material;

        public void CreateMap(Transform parent)
        {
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
                // Feather in vertex colour, not a transparent second material/pass.
                Vector3 p = V(.035f, .009f, .025f);
                int c = Vertex(p, Vector3.up, Tint(0x424861));
                const int n = 16;
                for (int i = 0; i < n; i++)
                {
                    Vector3 d = Radial(i * Tau / n) * size;
                    d.z *= .78f;
                    int j = Vertex(p + d * .56f, Vector3.up, Tint(0x62616B));
                    Vertex(p + d, Vector3.up, Tint(0xA4A274));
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
                batch.Orb(V(0,.67f,-.08f), .39f,.35f,.34f, alternate ? suit : red ? 0xBC2943 : White, 12, 6);
                batch.Drum(V(0,.46f,-.12f), .075f,.396f,.39f, trim, 12);
                batch.Orb(V(0,.515f,-.51f), .1f,.09f,.045f, Gold);
                if (alternate) HeroOutfit(batch,id,trim);
            });
            Transform Foot(int side) => Part(side < 0 ? "Left foot" : "Right foot",body,V(side*.223f,.35f,-.17f),batch =>
            {
                batch.Orb(V(0,-.095f,0), .123f,.14f,.135f, Cream);
                batch.Orb(V(0,-.255f,-.11f), .195f,.095f,.267f, White, 10, 4);
                batch.Orb(V(0,-.189f,-.09f), .19f,.126f,.25f, suit, 10, 6);
                batch.Orb(V(0,-.193f,-.27f), .149f,.085f,.104f, Cream, 8, 4);
                batch.Orb(V(0,-.095f,-.186f), .092f,.031f,.029f, White, 6, 4);
            });
            Transform Arm(int side) => Part(side < 0 ? "Left arm" : "Right arm",body,V(side*.409f,.652f,-.104f),batch =>
            {
                batch.Orb(Vector3.zero,.18f,.192f,.178f,red ? 0xFFAC26 : White);
                batch.Stem(V(side*.041f,-.042f,-.018f), V(side*.153f,-.19f,-.132f), .154f,.161f, suit, 9);
                batch.Orb(V(side*.182f,-.247f,-.174f),.16f,.17f,.16f,skin);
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
                else if (red) batch.Stem(V(0,-.03f,0), V(-.045f,.476f,0), .187f,0, 0xFFB31C, 8);
                else
                {
                    batch.Stem(Vector3.zero, V(.044f,.279f,0), .055f,.043f, Blue, 8);
                    batch.Stem(V(.032f,.258f,0), V(.265f,.485f,0), .048f,.046f, Blue, 8);
                    batch.Star(V(.294f,.515f,0), .248f,.18f);
                }
            });
            return new HeroMotion(root,body,head,eyes,crest,Arm(-1),Arm(1),Foot(-1),Foot(1),red);
        }

        static void StarFace(Batch b)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                b.Orb(V(s*.715f,0,0), .13f,.242f,.22f, Blue, 10, 6);
                b.Orb(V(s*.828f,0,0), .044f,.123f,.13f, Gold);
                b.Orb(V(s*.48f,-.234f,-.493f), .1f,.05f,.052f, 0xFF9C92, 10, 4);
            }
        }

        static void StarEye(Batch b)
        {
            // Concentric curved lens: navy rim, porcelain white, azure iris, deep pupil.
            b.Orb(V(0,.042f,-.606f), .452f,.452f,.163f, 0x17357D, 20, 10);
            b.Orb(V(0,.032f,-.637f), .419f,.42f,.163f, White, 20, 10);
            b.Orb(V(0,.042f,-.747f), .329f,.342f,.129f, Ink, 18, 10);
            b.Orb(V(0,.029f,-.775f), .302f,.317f,.126f, 0x1444ED, 18, 10, 0x3EEDFF);
            b.Orb(V(0,.071f,-.846f), .217f,.238f,.108f, 0x0D1742, 16, 8, 0x183682);
            b.Orb(V(-.096f,.187f,-.922f), .089f,.089f,.041f, White, 10, 6);
            b.Orb(V(.143f,.01f,-.925f), .042f,.042f,.025f, White, 8, 4);
            b.Star(V(.116f,-.141f,-.894f), .059f,-.18f);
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
                Vector3 bend = V(.735f*s,.691f,.016f);
                b.Stem(V(.48f*s,.35f,.024f), bend, .222f,.122f, Plum, 9);
                b.Stem(bend, V(.793f*s,.947f,-.047f), .128f,0, Gold, 9);
                b.Stem(V(.098f*s,.071f,-.72f), V(.47f*s,.231f,-.568f), .067f,.051f, Plum, 8);
                b.Stem(V(.101f*s,-.392f,-.601f), V(.122f*s,-.51f,-.591f), .049f,0, White);
                b.Stem(V(.113f*s,.513f,0), V(.26f*s,.866f,0), .118f,0, 0xFF8625);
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

            // Two-tone facets and a narrow equatorial gold band on the power crystal.
            float belt = home ? 2.36f : 2.22f, width = home ? .899f : .555f;
            Vector3 tip = V(0,home ? 3.6f : 2.84f,0), bottom = V(0,deck+.159f,0);
            for (int i = 0; i < 8; i++)
            {
                Vector3 a = Radial(i*Tau/8)*width + V(0,belt,0);
                Vector3 d = Radial((i+1)*Tau/8)*width + V(0,belt,0);
                b.Face(a, tip, d, i % 3 == 0 ? glow : accent);
                b.Face(bottom, a, d, i % 2 == 0 ? dark : accent);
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
                Grass();
                River();
                for (int z = -14; z <= 14; z += 14)
                {
                    Lane(V(-16,0,z), V(-3,0,z));
                    Lane(V(3,0,z), V(16,0,z));
                    Bridge(z);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Lane(V(s*25,0,0), V(s*16,0,z));
                        Plaza(V(s*16,0,z), 2.39f, s < 0 ? Blue : Red);
                        if (z == 0) Plaza(V(s*25,0,0), 3.77f, s < 0 ? Blue : Red);
                        else Camp(V(s*9,0,z*.5f));
                    }
                    if (z != 0) Plaza(V(0,0,Mathf.Sign(z)*9), 2.21f, 0x9968D3);
                }
                Garden();
                RiverGardens();
                var meshes = new Mesh[regions.Count];
                int i = 0;
                foreach (var pair in regions) meshes[i++] = pair.Value.Finish("Grove " + pair.Key);
                return meshes;
            }

            static Color32 Meadow(Vector3 p)
            {
                float t = Mathf.PerlinNoise(p.x*.16f+63, p.z*.16f+43);
                return Color32.Lerp(Tint(0x259e68), Tint(0xc5ee55), Mathf.Clamp01(t * 1.32f - .15f));
            }

            void Grass()
            {
                for (int x = -52; x < 52; x += 2)
                for (int z = -36; z < 36; z += 2)
                {
                    Vector3 p = V(x,-.078f,z), u = V(2,0,0), v = V(0,0,2);
                    Batch b = At(p);
                    int i = b.Vertex(p, Vector3.up, Meadow(p));
                    b.Vertex(p+v, Vector3.up, Meadow(p+v));
                    b.Vertex(p+v+u, Vector3.up, Meadow(p+v+u));
                    b.Vertex(p+u, Vector3.up, Meadow(p+u));
                    b.Tri(i,i+1,i+2); b.Tri(i,i+2,i+3);
                }
                for (int i = 0; i < 2200; i++)
                {
                    Vector3 p = V(Range(-31,31),Range(-.074f,-.069f),Range(-22,22));
                    float r = Range(.049f,.212f);
                    At(p).Disc(p,r,r*.49f,Chance(.5f) ? 0xA6DE5D : 0x6EC759, 5);
                }
            }

            static float Stream(float z) => .43f*Mathf.Sin(z*.45f) + .19f*Mathf.Sin(z*1.35f);

            void River()
            {
                float[] widths = { -2.78f,-2.41f,-2.3f,-2.2f,-1.84f,-1.52f,0,1.52f,1.84f,2.2f,2.3f,2.41f,2.78f };
                int[] shades = { 0x77C65B,0x3DAD78,0xB1F6C0,0xDEFFF1,0x65E8D8,0x30CDCF,0x21AFCC };
                for (int z = -36; z < 36; z++)
                {
                    Batch b = At(V(0,0,z));
                    int start = 0;
                    for (int i = 0; i < widths.Length; i++)
                    {
                        Color32 tint = Tint(shades[Mathf.Min(i, widths.Length-1-i)]);
                        int j = b.Vertex(V(Stream(z)+widths[i],-.06f,z), Vector3.up, tint);
                        b.Vertex(V(Stream(z+1)+widths[i],-.06f,z+1), Vector3.up, tint);
                        if (i != 0) { b.Tri(start,start+1,j+1); b.Tri(start,j+1,j); }
                        start = j;
                    }
                    for (int i = 0; i < 6; i++)
                    {
                        float t = z + Range(0,1);
                        Vector3 p = V(Stream(t)+Range(-2,2),Range(-.056f,-.05f),t);
                        b.Disc(p,Range(.07f,.31f),Range(.012f,.046f),Chance(.22f) ? 0xEDFFF9 : 0x76EBE5, 6);
                    }
                    if (Mathf.Abs(z) <= 2 || Mathf.Abs(Mathf.Abs(z)-14) <= 2) continue;
                    int side = Chance(.5f) ? -1 : 1;
                    Vector3 bank = V(Stream(z)+side*2.22f,-.043f,z);
                    b.Orb(bank,.314f,.151f,.23f, 0xB2D2B1, 7, 4, 0x547886);
                    Vector3 pad = bank - V(.7f*side,0,.3f);
                    b.Disc(pad,.251f,.191f,0x3FAE71, 9);
                    b.Disc(pad+V(-.028f,.006f,.024f),.217f,.174f,0xAAE755, 9);
                    if (Chance(.55f)) Flower(b,pad,0xFF97B2);
                }
            }

            // Chamfer the corners of the pavers and bridge boards in the ground plane.
            static void Tile(Batch b, Vector3 p, Vector3 u, Vector3 v, int color)
            {
                Vector3 a = u*.82f, d = v*.79f;
                b.Quad(p-a-v,p-a+v,p+a+v,p+a-v,color);
                b.Quad(p-u-d,p-u+d,p-a+v,p-a-v,color);
                b.Quad(p+a-v,p+a+v,p+u+d,p+u-d,color);
            }

            void Lane(Vector3 from, Vector3 to)
            {
                Vector3 along = (to-from).normalized, across = Vector3.Cross(along,Vector3.up);
                float length = (to-from).magnitude;
                Batch b = At((from+to)*.5f);
                for (int i = 0; i < 4; i++)
                {
                    Vector3 w = across * (i == 0 ? 2.36f : i == 1 ? 2.16f : i == 2 ? 2.04f : 1.89f);
                    Vector3 y = V(0,-.052f+i*.006f,0);
                    b.Quad(from-w+y,from+w+y,to+w+y,to-w+y,
                        i == 0 ? 0x96C75A : i == 1 ? 0xC9C874 : i == 2 ? 0xE3C17C : 0xF0D598);
                }
                for (int row = -2; row <= 2; row++)
                {
                    for (float t = Range(0,.72f); t < length;)
                    {
                        float w = Range(.82f,1.38f);
                        Vector3 p = from + along*(t+w*.5f) + across*(row*.715f) + V(0,-.028f,0);
                        if (t+w < length && Chance(row == 0 ? .43f : .68f))
                            Tile(b,p,along*(w*.48f),across*.325f,Chance(.5f) ? 0xF9E5AE : 0xF6DB9C);
                        t += w;
                    }
                }
                for (int i = 0; i < length*7; i++)
                {
                    Vector3 p = from+along*Range(0,length)+across*Range(-2.22f,2.22f)+V(0,-.023f,0);
                    b.Disc(p,Range(.033f,.107f),.038f,Chance(.5f) ? 0xE3BE79 : 0xFFF1BC, 5);
                }
            }

            static void Sun(Batch b, Vector3 p, float r)
            {
                for (int i = 0; i < 16; i++)
                {
                    Vector3 a = Radial(i*Tau/16)*(i%2 == 0 ? r : r*.39f);
                    Vector3 d = Radial((i+1)*Tau/16)*(i%2 != 0 ? r : r*.39f);
                    b.Face(p,p+d,p+a,i%2 == 0 ? 0xFFBB40 : 0xFFEC82);
                }
            }

            void Bridge(int z)
            {
                Vector3 p = V(0,-.021f,z);
                Batch b = At(p);
                Tile(b,p,V(3.29f,0,0),V(0,0,2.18f),0x924D36);
                for (int i = -6; i <= 6; i++)
                {
                    Vector3 plank = p+V(i*.5f,.006f,0);
                    Tile(b,plank,V(.236f,0,0),V(0,0,Range(2.06f,2.16f)),i%2 == 0 ? 0xEFAD5E : 0xF8C376);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        b.Disc(plank+V(0,.004f,1.72f*s),.051f,.051f,0x985735,6);
                        if (i%3 != 0) continue;
                        Vector3 post = plank+V(0,0,2.035f*s);
                        b.Drum(post,.255f,.145f,.121f,0x984C37,8);
                        b.Drum(post+V(0,.248f,0),.073f,.144f,.144f,Gold,8);
                        b.Drum(post+V(0,.319f,0),.065f,.116f,.081f,i < 0 ? Blue : i > 0 ? Red : Cream,8);
                    }
                }
                b.Disc(p+V(0,.011f,0),1.14f,1.14f,0xA9673D,24);
                b.Disc(p+V(0,.015f,0),1.06f,1.06f,0xFFF2CC,24);
                Sun(b,p+V(0,.019f,0),.96f);
            }

            void Plaza(Vector3 p, float r, int accent)
            {
                Batch b = At(p);
                b.Disc(p+V(0,-.019f,0),r,r,0x787B87,32);
                b.Disc(p+V(0,-.015f,0),r*.967f,r*.967f,0xFFF4CA,32);
                b.Disc(p+V(0,-.011f,0),r*.83f,r*.83f,accent,32);
                b.Disc(p+V(0,-.007f,0),r*.795f,r*.795f,0xEBD8AE,32);
                for (int i = 0; i < 16; i++)
                {
                    Vector3 d = Radial(i*Tau/16)*r;
                    Vector3 t = Vector3.Cross(d,Vector3.up);
                    Vector3 mid = p + d*.9f + V(0,-.009f,0);
                    b.Quad(mid-d*.061f,mid+t*.05f,mid+d*.061f,mid-t*.05f,i%2 == 0 ? accent : Gold);
                }
                Sun(b,p+V(0,-.003f,0),r*.73f);
            }

            void Camp(Vector3 p)
            {
                Batch b = At(p);
                b.Disc(p+V(0,-.056f,0),2.33f,1.94f,0x63B75D,17);
                b.Disc(p+V(0,-.05f,0),2.11f,1.74f,0xC8DC77,17);
                b.Disc(p+V(0,-.044f,0),1.864f,1.54f,0xF2D28B,17);
                for (int i = 0; i < 14; i++)
                {
                    Vector3 d = Radial(i*Tau/14);
                    Vector3 q = p+V(d.x*2.055f,-.037f,d.z*1.69f);
                    if (i%4 == 0) Bush(b,q,.456f);
                    else b.Orb(q,.246f,Range(.081f,.18f),.2f,0xCBC6FF,6,4,0x7D74B9);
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
                b.Disc(p,r*1.49f,r*.85f,0x429557,9);
                for (int i = -1; i <= 1; i++)
                {
                    float h = i == 0 ? r*.59f : r*.4f;
                    b.Orb(p+V(i*r*.665f,.034f,Range(-.09f,.09f)),r*.709f,h,r*.62f,
                        Chance(.5f) ? 0xACED4B : 0x78DB47,7,4,0x167C52);
                }
            }

            void Tree(Batch b, Vector3 p, float r)
            {
                b.Disc(p,r*1.28f,r,0x347C57,10);
                b.Drum(p,r*1.25f,r*.241f,r*.16f,0x93523E,6);
                if (Chance(.32f))
                {
                    b.Drum(p+V(0,.54f*r,0),1.38f*r,r,0,0x189468,8);
                    b.Drum(p+V(0,1.14f*r,0),1.29f*r,.801f*r,0,0x37C779,8);
                    b.Drum(p+V(0,1.768f*r,0),1.159f*r,.601f*r,0,0x85E363,8);
                    return;
                }
                bool bloom = Chance(.087f);
                int leaf = bloom ? 0xFFAFBB : Chance(.5f) ? 0x8BE43F : 0x47D576;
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
                for (int i = 0; i < 2500; i++)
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
                            b.Face(p+V(-.074f,0,0),tip,p+V(.074f,0,0),j == 0 ? 0xDEF66A : 0x4FAE48);
                        }
                        if (Chance(.27f)) Flower(b,p,Chance(.58f) ? 0xFFFDE0 : Chance(.5f) ? 0xFF87A9 : 0xFFF140);
                    }
                }
                for (float x = -51; x < 52; x += 2.76f)
                for (float z = -35; z < 36; z += 2.64f)
                {
                    Vector3 p = V(x+Range(-.72f,.72f),Range(-.072f,-.063f),z+Range(-.69f,.69f));
                    if (Mathf.Abs(p.x) < 3.1f || (Mathf.Abs(p.x) < 30 && Mathf.Abs(p.z) < 22)) continue;
                    Batch b = At(p);
                    float r = Range(1.15f,1.93f);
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
                        b.Disc(center,1.87f,1.14f,0x43a653,15);
                        b.Disc(center+V(0,.003f,0),1.55f,1,0x277e4c,14);
                        for (int s=-1;s<=1;s++)
                        {
                            var stone=center+V(.8f*s,.013f,Range(-.24f,.2f));
                            float h=Range(.48f,.95f);
                            b.Orb(stone,.72f,h,.67f,0xa4b9af,7,4,0x364761);
                            b.Orb(stone+V(0,.82f*h,0),.6f,.21f,.49f,0xbded42,7,4,0x168c4b);
                            Bush(b,stone+V(.22f,.028f,-.65f),Range(.43f,.72f));
                        }
                        for (int i=0;i<20;i++)
                        {
                            var angle=Radial(Tau*i/20);
                            var root=center+V(angle.x*1.73f,.045f,angle.z*1.08f);
                            if(i%3==0) Flower(b,root,Chance(.5f)?0xff8ab8:0xfff8ab);
                            else for(int k=-1;k<=1;k++)
                            {
                                float h=Range(.3f,.74f);
                                Vector3 tip=root+V(.32f*k,h,.18f);
                                b.Face(root+V(-.11f,0,0),tip,root+V(.11f,0,0),k==0?0xcdf650:0x69ce38);
                            }
                        }
                    }
                }
            }
        }
    }
}
