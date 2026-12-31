using System;
using System.Collections.Generic;
using UnityEngine;

namespace Starfall.Mobile.View
{
    public sealed partial class ArenaArt
    {
        static Mesh foliage, riverProps;
        static (Mesh mesh, Material surface)[] paintedScenery;

        void PlaceGardens(Transform parent)
        {
            if (!foliage || !riverProps || paintedScenery == null)
            {
                var leaves = new Batch();
                var props = new Batch();
                var paintings = new PaintedGarden();
                for (int side = -1; side <= 1; side += 2)
                for (int bank = -1; bank <= 1; bank += 2)
                {
                    BridgeGarden(leaves,props,paintings,side,bank);
                    RiverBend(leaves,props,paintings,side,bank);
                    ForestEdge(leaves,paintings,side,bank);
                }
                paintings.BridgeRails();
                foliage = leaves.Finish("Garden foliage");
                riverProps = props.Finish("River props");
                paintedScenery = paintings.Finish();
            }
            Place(foliage,parent,Resources.Load<Material>("GardenFoliage"));
            Place(riverProps,parent,Resources.Load<Material>("GardenRiverProps"));
            foreach (var (mesh,surface) in paintedScenery)
                Place(mesh,parent,surface);
        }

        // The supplied sheets have asymmetric margins, especially below the pennants.
        // Trim to the painted silhouette so every root meets the same ground plane.
        enum Plant { Grass, Leaves, Cover, White, Violet, Yellow }
        enum Prop { Rune, Lamp, Crystal, Banner, Blue, Red }
        static readonly RectInt[] Plants =
        {
            new RectInt(703,103,648,492), new RectInt(39,810,602,440), new RectInt(1420,857,575,376),
            new RectInt(40,1514,594,419), new RectInt(728,1496,595,431), new RectInt(1407,1510,579,412)
        };
        static readonly RectInt[] Props =
        {
            new RectInt(130,770,422,529), new RectInt(869,732,310,584), new RectInt(1487,786,435,493),
            new RectInt(181,1414,340,584), new RectInt(884,1417,278,579), new RectInt(1565,1422,279,574)
        };

        static void PlantAt(Batch b, Plant kind, float x, float z, float width, bool flip, bool cross = false)
        {
            var frame = Plants[(int)kind];
            float height = width*frame.height/frame.width;
            var foot = V(x,-.061f,z);
            float angle = flip ? -.29f : .29f;
            if (cross)
                b.Card(frame,foot,V(.41f,0,-angle)*width,V(.04f,.68f,.53f)*height,!flip,0xBCD8D7);
            b.Card(frame,foot,V(.5f,0,cross ? angle*.53f : 0)*width,V(0,.88f,.58f)*height,flip,White);
        }

        static void PropAt(Batch b, Prop kind, float x, float z, float width, bool flip)
        {
            var frame = Props[(int)kind];
            float height = width*frame.height/frame.width;
            b.Card(frame,V(x,-.057f,z),Vector3.right*(width*.5f),V(0,.76f,.67f)*height,flip,White);
        }

        static float Shore(float z) => .43f*Mathf.Sin(z*.45f)+.19f*Mathf.Sin(z*1.35f);

        static void BridgeGarden(Batch leaves, Batch props, PaintedGarden paintings, int side, int bank)
        {
            bool left = side < 0, near = bank < 0, accent = side == bank;
            PlantAt(leaves,Plant.Cover,side*3.83f,bank*3.72f,1.32f,left);
            PlantAt(leaves,Plant.Grass,side*4.49f,bank*3.91f,1.23f,!left,true);
            PlantAt(leaves,accent ? Plant.White : Plant.Yellow,side*4.38f,bank*3.41f,.79f,left);
            PlantAt(leaves,Plant.Leaves,side*5.69f,bank*4.4f,1.42f,!left);
            PlantAt(leaves,Plant.Violet,side*6.52f,bank*4.29f,.96f,!left);
            int variant = (left ? 0 : 1) + (near ? 0 : 2);
            paintings.Bush(variant,side*5.55f,bank*5.52f,2.15f,left);
            paintings.Tree(variant,side*5.69f,bank*6.24f,near ? 2.7f : 2.9f,left);
            if (accent)
                PropAt(props,near ? Prop.Blue : Prop.Red,side*5.42f,near ? -4.31f : 3.36f,near ? .67f : .85f,left);
            else
                PropAt(props,near ? Prop.Crystal : Prop.Rune,side*5.26f,near ? -4.08f : 3.37f,near ? .93f : 1.11f,left);
        }

        static void RiverBend(Batch leaves, Batch props, PaintedGarden paintings, int side, int bank)
        {
            bool left = side < 0, accent = side == bank;
            int variant = (left ? 0 : 1) + (bank < 0 ? 0 : 2);
            paintings.River(side,bank,variant);
            paintings.Rock(variant,side*3.44f,bank*6.15f,1.9f,left);
            paintings.Rock((variant+1)%4,side*5.05f,bank*10.24f,1.64f,!left);
            paintings.Tree((variant+2)%4,side*5.75f,bank*10.87f,bank < 0 ? 2.8f : 2.18f,left);
            paintings.Bush((variant+1)%4,side*4.03f,bank*9.48f,1.70f,left);
            paintings.Bush((variant+2)%4,side*3.72f,bank*17.86f,2.03f,!left);
            PropAt(props,accent ? Prop.Lamp : Prop.Rune,side*3.63f,bank < 0 ? -18.4f : 17.33f,.93f,left);
            PropAt(props,accent ? Prop.Crystal : Prop.Banner,side*6.31f,bank*10.37f,.93f,left);
            PlantAt(leaves,Plant.White,side*3.15f,bank*17.19f,.92f,left);
        }

        static void ForestEdge(Batch leaves, PaintedGarden paintings, int side, int bank)
        {
            // These pins sit inside the dappled shadows baked by contact_shadows().
            // Vary the silhouette on either side without breaking the open lane margins.
            bool flip = side != bank;
            int variant = (side > 0 ? 1 : 0) + (bank > 0 ? 2 : 0);
            void Grove(float x, float z, float size)
            {
                float px = side*x, pz = bank*z;
                paintings.Tree(variant,px,pz,size,flip);
                paintings.Bush((variant+1)%4,px+side*size*.39f,pz-.28f,size*.49f,!flip);
                PlantAt(leaves,flip ? Plant.Cover : Plant.Grass,px-side*size*.32f,pz-.45f,size*.48f,flip);
                PlantAt(leaves,flip ? Plant.Violet : Plant.Yellow,px+.15f,pz-.39f,size*.28f,!flip);
                variant = (variant+1)%4;
                flip = !flip;
            }
            paintings.Rock(variant,12.7f*side,4.8f*bank,2.1f,flip);
            paintings.Bush((variant+1)%4,18.94f*side,3.4f*bank,1.7f,!flip);
            Grove(14.5f,8.52f,flip ? 3.09f : 2.98f);
            Grove(12.77f,5.45f,2.45f);
            // Foliage rises toward +Z at 55 degrees. Set the southern grove
            // farther back so the crown clears the diagonal return lane.
            if (bank < 0) Grove(23.19f,12.65f,3.54f);
            else Grove(22,11.4f,4.2f);
            Grove(25.07f,9.84f,3.36f);
            Grove(21.23f,14.38f,3.21f);
            for (int x = 5; x <= 29; x += 3)
            {
                float z = 19.6f+.57f*Mathf.Sin(x);
                if (x == 11 || x == 26)
                    paintings.Bush(variant,side*x,bank*z,2.9f,flip);
                else
                    Grove(x+.31f*Mathf.Cos(x),z,(bank < 0 ? 2.59f : 3.83f)+.41f*Mathf.Sin(x*1.73f));
            }
            for (int z = 5; z <= 17; z += 3)
                Grove(28.68f+.64f*Mathf.Cos(z),z,3.67f+.57f*Mathf.Sin(z));

            for (int lane = 0; lane <= 14; lane += 14)
            for (int i = 0; i < 6; i++)
            {
                float x = 6.76f+i*1.4f+.31f*Mathf.Sin(i+side);
                float z = bank*(lane+3.17f+.38f*Mathf.Cos(i*2.1f+bank))-.31f;
                var plant = i%3 == 0 ? Plant.Cover : i%2 == 0 ? Plant.Leaves : Plant.Grass;
                PlantAt(leaves,plant,x*side,z,flip ? 1.32f : .93f,flip,i%2 == 1);
                if (flip)
                    PlantAt(leaves,i%2 == 0 ? Plant.White : Plant.Yellow,x*side+.39f,z-.28f,.65f,!flip);
                flip = !flip;
            }
        }

        sealed class PaintedGarden
        {
            enum Sheet { Rocks, Bushes, Trees, Riverbank, Bridge, River_Plants }
            static readonly RectInt CardPixels = new RectInt(0,0,512,481);
            static readonly RectInt ShadowPixels = new RectInt(520,520,496,496);
            // The art is centered on pixel 256 with the contact line at 481.
            static readonly Vector3 CardUp = CameraPlane * Vector3.up;
            readonly Batch[] tiles = new Batch[6*4];
            readonly Batch shadows = new Batch();

            void Tile(Sheet sheet, int index, Vector3 foot, float width, Vector3 rise, bool mirror)
            {
                int slot = (int)sheet*4+index;
                var b = tiles[slot] ??= new Batch();
                b.Card(CardPixels,foot,Vector3.right*(width*.5f),rise*(481f/512),mirror,White,512,0);
            }

            void Upright(Sheet sheet, int index, float x, float y, float z, float width, float height, bool mirror)
                => Tile(sheet,index,V(x,y,z),width,CardUp*height,mirror);

            void Shade(float x, float z, float width, float depth, byte opacity)
                => shadows.Card(ShadowPixels,V(x+.06f,.016f,z-depth*.5f+.04f),Vector3.right*(width*.5f),
                    Vector3.forward*depth,false,White,1024,opacity);

            public void Rock(int index, float x, float z, float size, bool mirror)
            {
                Shade(x,z,size*1.05f,size*.57f,112);
                Upright(Sheet.Rocks,index,x,.015f,z,size,size,mirror);
            }

            public void Bush(int index, float x, float z, float size, bool mirror)
            {
                Shade(x,z,size*.98f,size*.53f,89);
                Upright(Sheet.Bushes,index,x,.006f,z,size,size,mirror);
            }

            public void Tree(int index, float x, float z, float size, bool mirror)
            {
                Shade(x,z,size*.92f,size*.76f,104);
                Upright(Sheet.Trees,index,x,.007f,z,size,size,mirror);
            }

            // Set the bank in the ground plane so it can overlap without putting a
            // vertical screen wall in the river. Alternate the seams outside crossings.
            public void River(int side, int bank, int variant)
            {
                bool right = side > 0;
                float[] steps = { 4.52f, 6.54f, 10.30f, 11.48f, 17.06f, 19.20f, 21.31f, 23.22f };
                for (int i = 0; i < steps.Length; i++)
                {
                    float z = bank*steps[i] + (right ? .10f : -.10f);
                    float depth = i == 2 || i == 3 ? 1.91f : 2.88f;
                    int index = (variant+i)%4;
                    float x = Shore(z)+side*(2.22f+.07f*Mathf.Sin(i*2.4f));
                    Tile(Sheet.Riverbank,index,V(x,-.056f+(i%3)*.002f,z-depth*.5f),
                        2.52f,Vector3.forward*(depth*512/481),right);
                }
                for (int i = 0; i < 4; i++)
                {
                    int index = (variant+i)%4;
                    float z = bank*steps[i*2]+(i==0 ? bank*.46f : 0);
                    float x = Shore(z)+side*(index == 2 ? 1.98f : 1.21f);
                    if (index == 2)
                        Upright(Sheet.River_Plants,index,x,-.042f,z,1.18f,1.18f,right);
                    else
                    {
                        float depth = index == 1 ? .95f : .69f;
                        Tile(Sheet.River_Plants,index,V(x,-.042f,z-depth*.5f),1.12f+(index==1 ? .22f : 0),
                            Vector3.forward*(depth*512/481),right);
                    }
                }
            }

            public void BridgeRails()
            {
                for (int bank = -1; bank <= 1; bank += 2)
                for (int side = -1; side <= 1; side += 2)
                {
                    bool mirror = side < 0;
                    float edge = bank*2.13f;
                    // Retain the original deck and fit each part beyond its edge.
                    Upright(Sheet.Bridge,2,side*1.94f,-.26f,bank*2.24f,1.34f,1.10f,mirror);
                    Upright(Sheet.Bridge,0,side*1.36f,.13f,edge,2.99f,2.03f,mirror);
                    Upright(Sheet.Bridge,1,side*2.79f,.011f,bank*2.19f,1.84f,1.56f,mirror);
                    Upright(Sheet.Bridge,3,side*1.18f,.09f,bank*2.20f,1.12f,1.01f,mirror);
                    Shade(side*2.79f,edge,.90f,.63f,88);
                }
            }

            public (Mesh mesh, Material surface)[] Finish()
            {
                var foliageMaterial = Resources.Load<Material>("GardenFoliage");
                var meshes = new List<(Mesh,Material)>(tiles.Length+1);
                for (int slot = 0; slot < tiles.Length; slot++)
                {
                    if (tiles[slot] == null) continue;
                    var sheet = (Sheet)(slot/4);
                    string tile = "Environment_"+sheet+"_A_"+slot%4;
                    var texture = Resources.Load<Texture2D>("EnvSprites/"+tile);
                    if (!texture) throw new InvalidOperationException("Missing environment painting: "+tile);
                    var surface = new Material(foliageMaterial) { name = tile, mainTexture = texture };
                    surface.SetFloat("_Cutoff",.28f);
                    meshes.Add((tiles[slot].Finish(tile),surface));
                }
                meshes.Add((shadows.Finish("Garden contact shadows"),Resources.Load<Material>("UnitFootRings")));
                return meshes.ToArray();
            }
        }
    }
}
