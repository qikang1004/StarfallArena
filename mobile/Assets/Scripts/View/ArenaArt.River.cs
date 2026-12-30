using UnityEngine;

namespace Starfall.Mobile.View
{
    public sealed partial class ArenaArt
    {
        static Mesh foliage, riverProps;

        void PlaceGardens(Transform parent)
        {
            if (!foliage || !riverProps)
            {
                var leaves = new Batch();
                var props = new Batch();
                for (int side = -1; side <= 1; side += 2)
                for (int bank = -1; bank <= 1; bank += 2)
                {
                    BridgeGarden(leaves,props,side,bank);
                    RiverBend(leaves,props,side,bank);
                    ForestEdge(leaves,side,bank);
                }
                foliage = leaves.Finish("Garden foliage");
                riverProps = props.Finish("River props");
            }
            Place(foliage,parent,Resources.Load<Material>("GardenFoliage"));
            Place(riverProps,parent,Resources.Load<Material>("GardenRiverProps"));
        }

        // The supplied sheets have asymmetric margins, especially below the pennants.
        // Trim to the painted silhouette so every root meets the same ground plane.
        enum Plant { Pine, Grass, Bush, Leaves, Reed, Cover, White, Violet, Yellow }
        enum Prop { Lotus, Pads, Pebbles, Rune, Lamp, Crystal, Banner, Blue, Red }
        static readonly RectInt[] Plants =
        {
            new RectInt(38,60,601,545), new RectInt(703,103,648,492), new RectInt(1417,148,590,424),
            new RectInt(39,810,602,440), new RectInt(729,738,584,568), new RectInt(1420,857,575,376),
            new RectInt(40,1514,594,419), new RectInt(728,1496,595,431), new RectInt(1407,1510,579,412)
        };
        static readonly RectInt[] Props =
        {
            new RectInt(64,164,554,392), new RectInt(785,224,473,270), new RectInt(1430,204,530,340),
            new RectInt(130,770,422,529), new RectInt(869,732,310,584), new RectInt(1487,786,435,493),
            new RectInt(181,1414,340,584), new RectInt(884,1417,278,579), new RectInt(1565,1422,279,574)
        };

        static void PlantAt(Batch b, Plant kind, float x, float z, float width, bool flip, bool cross = false)
        {
            var frame = Plants[(int)kind];
            float height = width*frame.height/frame.width;
            var foot = V(x,-.061f,z);
            float angle = flip ? -.29f : .29f;
            bool tree = kind == Plant.Pine;
            void Layer(Vector3 span, Vector3 rise, bool mirror, int tint)
            {
                // Flatten a canopy onto its trunk plane without changing its projected silhouette.
                if (tree)
                {
                    span = Vector3.ProjectOnPlane(span,SpellMesh.Front);
                    rise = Vector3.ProjectOnPlane(rise,SpellMesh.Front);
                }
                b.Card(frame,foot,span,rise,mirror,tint,opacity:tree ? (byte)0 : (byte)255);
            }
            if (cross) Layer(V(.41f,0,-angle)*width,V(.04f,.68f,.53f)*height,!flip,0xBCD8D7);
            Layer(V(.5f,0,cross ? angle*.53f : 0)*width,V(0,.88f,.58f)*height,flip,White);
        }

        static void PropAt(Batch b, Prop kind, float x, float z, float width, bool flip)
        {
            var frame = Props[(int)kind];
            float height = width*frame.height/frame.width;
            bool floating = kind == Prop.Lotus || kind == Prop.Pads;
            var root = V(x,-.057f,floating ? z-height*.5f : z);
            var up = floating ? V(0,.055f,1) : V(0,.76f,.67f);
            b.Card(frame,root,Vector3.right*(width*.5f),up*height,flip,White);
        }

        static float Shore(float z) => .43f*Mathf.Sin(z*.45f)+.19f*Mathf.Sin(z*1.35f);

        static void BridgeGarden(Batch leaves, Batch props, int side, int bank)
        {
            bool left = side < 0, near = bank < 0, accent = side == bank;
            // Stagger the banks and keep the two starting heroes clear of tall props.
            float z = bank*(accent ? 4.12f : 5.02f);
            PropAt(props,accent ? Prop.Lotus : Prop.Pads,Shore(z)+side*1.22f,z,accent ? 1.32f : 1.08f,left);
            PropAt(props,Prop.Pebbles,Shore(z)+side*2.09f,z-.28f,1.34f,left);
            PlantAt(leaves,Plant.Reed,Shore(z)+side*2.33f,z-.13f,near ? .84f : 1.17f,left,true);
            PlantAt(leaves,Plant.Cover,side*3.83f,bank*3.72f,1.32f,left);
            PlantAt(leaves,Plant.Grass,side*4.49f,bank*3.91f,1.23f,!left,true);
            PlantAt(leaves,accent ? Plant.White : Plant.Yellow,side*4.38f,bank*3.41f,.79f,left);
            PlantAt(leaves,Plant.Bush,side*6.24f,bank*4.69f,2.05f,left,true);
            PlantAt(leaves,Plant.Leaves,side*5.69f,bank*4.4f,1.42f,!left);
            PlantAt(leaves,Plant.Violet,side*6.52f,bank*4.29f,.96f,!left);
            PlantAt(leaves,Plant.Pine,side*5.69f,bank*6.24f,near ? 2.3f : 2.51f,left,true);
            if (accent)
                PropAt(props,near ? Prop.Blue : Prop.Red,side*5.42f,near ? -4.31f : 3.36f,near ? .67f : .85f,left);
            else
                PropAt(props,near ? Prop.Crystal : Prop.Rune,side*5.26f,near ? -4.08f : 3.37f,near ? .93f : 1.11f,left);
        }

        static void RiverBend(Batch leaves, Batch props, int side, int bank)
        {
            bool left = side < 0, accent = side == bank;
            // Keep the island at |z|=9 and the side crossings at |z|=14 clear.
            foreach (float distance in new[] { 6.12f, 11.06f, 17.92f, 20.38f, 23.12f })
            {
                float z = bank*distance + (accent ? .19f : -.16f);
                float edge = Shore(z)+side*2.23f;
                bool outer = distance > 16;
                PlantAt(leaves,Plant.Reed,edge,z-.35f,outer ? 1.3f : .91f,left,true);
                PlantAt(leaves,Plant.Leaves,edge+side*.61f,z-.42f,outer ? 1.65f : 1.16f,!left);
                PropAt(props,Prop.Pebbles,edge-side*.14f,z-(outer ? .66f : .31f),outer ? 1.51f : .94f,left);
                if (outer || accent)
                    PropAt(props,accent ? Prop.Pads : Prop.Lotus,edge-side*.94f,z+.1f,outer ? 1.39f : .98f,!left);
                accent = !accent;
            }
            PropAt(props,side == bank ? Prop.Lamp : Prop.Rune,side*3.63f,bank < 0 ? -18.4f : 17.33f,.93f,left);
            PropAt(props,side == bank ? Prop.Crystal : Prop.Banner,side*6.31f,bank*10.37f,.93f,left);
            PlantAt(leaves,Plant.Pine,side*5.17f,bank*10.02f,bank < 0 ? 2.7f : 1.92f,left,true);
            PlantAt(leaves,Plant.Bush,side*3.72f,bank*17.86f,2.17f,!left,true);
            PlantAt(leaves,Plant.White,side*3.15f,bank*17.19f,.92f,left);
        }

        static void ForestEdge(Batch leaves, int side, int bank)
        {
            // These pins sit inside the dappled shadows baked by contact_shadows().
            // Vary the silhouette on either side without breaking the open lane margins.
            bool flip = side != bank;
            void Grove(float x, float z, float size)
            {
                float px = side*x, pz = bank*z;
                PlantAt(leaves,Plant.Pine,px,pz,size,flip,true);
                PlantAt(leaves,flip ? Plant.Bush : Plant.Leaves,px+side*size*.38f,pz-.28f,size*.69f,!flip,true);
                PlantAt(leaves,flip ? Plant.Cover : Plant.Grass,px-side*size*.32f,pz-.45f,size*.48f,flip);
                PlantAt(leaves,flip ? Plant.Violet : Plant.Yellow,px+.15f,pz-.39f,size*.28f,!flip);
                flip = !flip;
            }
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
                    PlantAt(leaves,Plant.Bush,side*x,bank*z,2.9f,flip,true);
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
    }
}
