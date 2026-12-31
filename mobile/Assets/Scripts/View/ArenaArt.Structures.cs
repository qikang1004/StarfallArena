using System.Collections.Generic;
using Starfall.Mobile.Core;
using UnityEngine;

namespace Starfall.Mobile.View
{
    internal sealed class PaintedStructure
    {
        static readonly int FlashId = Shader.PropertyToID("_Flash");
        readonly MaterialPropertyBlock properties = new MaterialPropertyBlock();
        readonly MeshRenderer body;
        readonly Material intact, damaged, ruined;
        readonly Transform crystal, ring;
        readonly Vector3 crystalPivot, ringPivot;
        readonly bool tower;
        bool flashed;

        public PaintedStructure(Transform body, Material damaged, Material ruined, Transform crystal,
            Transform ring, bool tower)
        {
            this.body = body.GetComponent<MeshRenderer>();
            intact = this.body.sharedMaterial;
            this.damaged = damaged;
            this.ruined = ruined;
            this.crystal = crystal;
            this.ring = ring;
            crystalPivot = Vector3.up*crystal.GetComponent<MeshFilter>().sharedMesh.bounds.center.y;
            if (ring) ringPivot = Vector3.up*ring.GetComponent<MeshFilter>().sharedMesh.bounds.center.y;
            this.tower = tower;
        }

        public void Pose(Unit unit, float time, float flash)
        {
            bool standing = unit.IsAlive;
            var surface = standing ? unit.Hp < unit.MaxHp*.5f ? damaged : intact : ruined;
            if (body.sharedMaterial != surface) body.sharedMaterial = surface;
            if (crystal.gameObject.activeSelf != standing) crystal.gameObject.SetActive(standing);
            if (ring && ring.gameObject.activeSelf != standing) ring.gameObject.SetActive(standing);
            if (flash > 0)
            {
                properties.SetFloat(FlashId,Mathf.Clamp01(flash));
                body.SetPropertyBlock(properties);
                flashed = true;
            }
            else if (flashed)
            {
                body.SetPropertyBlock(null);
                flashed = false;
            }
            if (!standing) return;

            // Stable offsets per building keep the surrounding towers from moving in unison.
            float phase = time + unit.Home.X*.1f + unit.Home.Y*.13f;
            float charge = tower && unit.AttackPeriod > 0 ? 1-Mathf.Clamp01(unit.AttackTimer/unit.AttackPeriod) : 0;
            float cycle = Mathf.Sin(phase*(tower ? 2.7f : 2.1f));
            Float(crystal,crystalPivot,tower ? 1.26f : .96f,.055f*cycle+.15f*charge,
                tower ? 7*cycle+8*charge : 3*cycle,.025f);
            if (ring)
            {
                ring.localScale = Vector3.one*(1+.045f*Mathf.Sin(phase*1.5f));
                Float(ring,ringPivot,.63f,.043f*Mathf.Sin(phase*1.5f),6*Mathf.Sin(phase*.9f),.045f);
            }
        }

        static void Float(Transform part, Vector3 pivot, float height, float lift, float tilt, float depth)
        {
            var turn = Quaternion.AngleAxis(tilt,Vector3.forward);
            part.localRotation = turn;
            part.localPosition = new Vector3(0,height+lift,-depth)+pivot-turn*pivot;
        }
    }

    public sealed partial class ArenaArt
    {
        const string WallMiddle = "Wall middle", WallLeftEnd = "Wall left end", WallRightEnd = "Wall right end";
        readonly Dictionary<string,SpriteFrame> structureParts = new Dictionary<string,SpriteFrame>();

        SpriteFrame Part(string name, float size, Mesh mesh = null)
        {
            if (!structureParts.TryGetValue(name,out var part))
                structureParts.Add(name,part=Frame("StructureParts",name,size,256,481,mesh:mesh));
            return part;
        }

        Transform PlacePart(SpriteFrame frame, Transform parent, string name)
        {
            var part = Place(frame.Mesh,parent,frame.Surface);
            part.name = name;
            return part;
        }

        PaintedStructure PaintStructure(Transform root, UnitKind kind, Team team)
        {
            bool tower = kind == UnitKind.Tower;
            string name = (tower ? "tower_" : "core_") + (team == Team.Red ? "red" : "blue") + "_parts_";
            float width = tower ? 2.44f : 3.12f;
            var intact = Part(name+"0",width);
            var ruined = Part(name+"3",width,intact.Mesh);
            var damaged = tower ? Part(name+"2",width,intact.Mesh) : intact;
            var body = PlacePart(intact,root,"Body");
            body.localRotation = CameraPlane;
            // The painted front lip meets the near edge of the existing contact shadow.
            body.localPosition = Vector3.back*(tower ? .60f : .89f);
            var core = PlacePart(Part(name+"1",tower ? 1.01f : 2.02f),body,tower ? "Attack core" : "Main crystal");
            var ring = tower ? null : PlacePart(Part(name+"2",2.30f),body,"Ornament");
            core.localPosition = new Vector3(0,tower ? 1.26f : .96f,-.025f);
            if (ring) ring.localPosition = new Vector3(0,.63f,-.045f);
            return new PaintedStructure(body,damaged.Surface,ruined.Surface,core,ring,tower);
        }

        Transform PaintSummon(UnitKind kind, Team team, Transform parent)
        {
            var root = new GameObject(team+" "+kind).transform;
            root.SetParent(parent,false);
            if (kind == UnitKind.Anchor)
            {
                FootDecal(FootTile.Shadow,root,"Anchor shadow").localScale = new Vector3(.58f,1,.58f);
                var body = PlacePart(Part(team == Team.Red ? "Summons_A_1" : "Summons_A_0",1.23f),root,"Body");
                body.localRotation = CameraPlane;
            }
            else
            {
                var middle = Part("Summons_A_2",1.2f);
                var end = Part("Summons_A_3",1.2f,middle.Mesh);
                PlacePart(middle,root,WallMiddle);
                PlacePart(end,root,WallLeftEnd);
                PlacePart(end,root,WallRightEnd);
            }
            return root;
        }

        internal static void PositionWall(Transform root, SummonedUnit wall)
        {
            var axis = new Vector3(wall.Axis.X,0,wall.Axis.Y);
            // Keep local X on the blocking line (including depth). Local Y is perpendicular
            // to its projection, so even a north-south wall has overlapping end caps.
            if (axis.x < 0) axis = -axis;
            var up = Vector3.Cross(CameraPlane*Vector3.forward,axis).normalized;
            root.localRotation = Quaternion.LookRotation(Vector3.Cross(axis,up),up);
            float width = (.73f*wall.HalfLength+2*SummonedUnit.WallThickness)/1.2f;
            float height = Mathf.Clamp(.6f+.2f*wall.HalfLength,.72f,1);
            var offset = Vector3.right*(.65f*wall.HalfLength);
            // Row 344 crosses solid rock in both pieces. Their common foot pivot is row 481.
            var pivot = Vector3.down*((481-344)*1.2f/512*height);
            var middle = root.Find(WallMiddle);
            var left = root.Find(WallLeftEnd);
            var right = root.Find(WallRightEnd);
            middle.localScale = right.localScale = new Vector3(width,height,1);
            left.localScale = new Vector3(-width,height,1);
            middle.localPosition = pivot;
            left.localPosition = pivot-offset;
            right.localPosition = pivot+offset;
        }
    }
}
