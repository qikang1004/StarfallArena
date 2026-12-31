using System.Collections;
using System.Linq;
using NUnit.Framework;
using Starfall.Mobile.Core;
using Starfall.Mobile.View;
using UnityEngine;
using UnityEngine.TestTools;

namespace Starfall.Mobile.Tests
{
    public partial class TouchMatch
    {
        // Capture the same simulation tick at each aspect. Keep HUD layout and camera tracking live.
        [UnityTest] public IEnumerator RecordMiddleLaneBattle()
        {
            if (System.Environment.GetEnvironmentVariable("STARFALL_RECORD") != "1") yield break;
            game.enabled = false;
            var cam = game.FollowCamera;
            bool autoRender = cam.enabled;
            cam.enabled = false;
            var hud = game.Hud.GetComponent<Canvas>();
            var scaler = hud.GetComponent<UnityEngine.UI.CanvasScaler>();
            var canvasMode = hud.renderMode;
            var uiCamera = hud.worldCamera;
            float plane = hud.planeDistance, scale = hud.scaleFactor, aspect = cam.aspect;
            game.Simulation.Start();
            for (int frame = 0; frame < 84; ++frame) game.Advance(1f/60);
            try
            {
                hud.renderMode = RenderMode.ScreenSpaceCamera;
                hud.worldCamera = cam;
                hud.planeDistance = 2;
                scaler.enabled = false;
                foreach (var size in new[] { new Vector2Int(2340,1080), new Vector2Int(1024,768) })
                {
                    var rt = RenderTexture.GetTemporary(size.x,size.y,24);
                    try
                    {
                        cam.targetTexture = rt;
                        cam.aspect = (float)rt.width / rt.height;
                        hud.scaleFactor = Mathf.Min(rt.width/1160f,rt.height/720f);
                        Canvas.ForceUpdateCanvases();
                        // Update the view without stepping a 30 Hz tick.
                        game.Advance(.001f);
                        var origin = RectTransformUtility.WorldToScreenPoint(cam,GameObject.Find("Ability R").transform.position);
                        game.Router.Begin(Ability.R,47,origin);
                        game.Router.Aim(47,origin+new Vector2(41,-31)*hud.scaleFactor);
                        game.Advance(.001f);
                        Assert.AreEqual(Ability.R,game.Router.Pending);
                        Assert.AreEqual(1.4f,game.Simulation.Time,.0001f);
                        Canvas.ForceUpdateCanvases();
#if UNITY_EDITOR
                        // Batch mode needs an explicit render request for the editor statistics.
                        var request = new UnityEngine.Rendering.Universal.UniversalRenderPipeline.SingleCameraRequest { destination = rt };
                        for (int i = 0; i < 8; ++i)
                        {
                            UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(cam,request);
                            yield return null;
                            if (i >= 3) Debug.Log($"Bridge {rt.width} draws={UnityEditor.UnityStats.drawCalls} vertices={UnityEditor.UnityStats.vertices}");
                        }
#endif
                        Save(cam,rt,"unit-review/battle-"+rt.width);
                        game.Router.Cancel();
                        var position = cam.transform.position;
                        float zoom = cam.orthographicSize;
                        hud.enabled = false;
                        try
                        {
                            cam.orthographicSize = 5.6f;
                            foreach (var team in new[] { Team.Blue, Team.Red })
                            {
                                var core = game.Simulation.Units.Single(u => u.Team == team && u.Kind == UnitKind.Base);
                                var tower = game.Simulation.Units.Single(u => u.Team == team && u.Kind == UnitKind.Tower && u.Position.Y == 0);
                                cam.transform.position = new Vector3((core.Position.X+tower.Position.X)*.5f,0,.7f) - cam.transform.forward*32;
                                Save(cam,rt,$"unit-review/base-{team}-{rt.width}");
                            }
                            cam.transform.position = new Vector3(0,0,8) - cam.transform.forward*32;
                            Save(cam,rt,"unit-review/river-"+rt.width);
                            cam.transform.position = -cam.transform.forward*32;
                            Save(cam,rt,"unit-review/bridge-"+rt.width);
                        }
                        finally
                        {
                            hud.enabled = true;
                            cam.transform.position = position;
                            cam.orthographicSize = zoom;
                        }
                    }
                    finally
                    {
                        cam.targetTexture = null;
                        RenderTexture.ReleaseTemporary(rt);
                    }
                }
            }
            finally
            {
                cam.enabled = autoRender;
                cam.aspect = aspect;
                hud.renderMode = canvasMode;
                hud.worldCamera = uiCamera;
                hud.planeDistance = plane;
                hud.scaleFactor = scale;
                scaler.enabled = true;
            }
        }

        [UnityTest] public IEnumerator FourStarLandingsMatchTheAnnouncedGroundEvenWithoutATarget()
        {
            game.enabled = false;
            var cam = game.FollowCamera;
            var effects = GameObject.Find("Combat effects");
            var mesh = effects.GetComponent<MeshFilter>().sharedMesh;
            var materials = effects.GetComponent<MeshRenderer>().sharedMaterials;
            Assert.AreSame(game.Strokes,materials[0]);
            Assert.AreEqual(3000,materials[0].renderQueue);
            Assert.AreEqual(2992,materials[1].renderQueue);
            foreach (var name in new[] { "Skill range","Aim path","Target area","Dash direction","Skill footprint" })
                Assert.AreSame(materials[1],GameObject.Find(name).GetComponent<LineRenderer>().sharedMaterial,name);
            var match = game.Simulation;
            var focus = new Vec2(0,4);
            int pulses = 0, checkedPulses = 0;
            SkillCue contact = default;
            void Observe(SkillCue cue)
            {
                if (cue.Owner != match.Player || cue.Kind != EffectKind.Detonate) return;
                contact = cue;
                pulses++;
            }
            match.Cue += Observe;
            bool record = System.Environment.GetEnvironmentVariable("STARFALL_RECORD") == "1";
            var rt = record ? RenderTexture.GetTemporary(768,512,24) : null;
            var oldPosition = cam.transform.position;
            float size = cam.orthographicSize, aspect = cam.aspect;
            try
            {
                game.Cast(Ability.R,focus);
                for (int frame=0; frame<140; frame++)
                {
                    game.Advance(1f/60);
                    if (frame == 6)
                    {
                        var sky = match.Effects.Single(e => e.Kind == EffectKind.Starfall && e.Owner == match.Player);
                        var vertices = mesh.vertices;
                        var ground = mesh.GetTriangles(1);
                        var areaEdge = new Vector3(sky.End.X+sky.Radius,.13f,sky.End.Y);
                        var nextEdge = new Vector3(sky.Focus.X+MobileHero.StarImpactRadius,.17f,sky.Focus.Y);
                        Assert.IsTrue(ground.Any(i => (vertices[i]-areaEdge).sqrMagnitude < .000001f),"Missing ground area");
                        Assert.IsTrue(ground.Any(i => (vertices[i]-nextEdge).sqrMagnitude < .000001f),"Missing landing warning");
                        Assert.IsTrue(mesh.GetTriangles(0).Any(i => vertices[i].y > 1),"Falling star must stay in front");
                    }
                    if (pulses != checkedPulses)
                    {
                        checkedPulses++;
                        Assert.AreEqual(checkedPulses,pulses);
                        float radius = pulses == 4 ? match.Player.Skill(Ability.R).Radius : MobileHero.StarImpactRadius;
                        Assert.AreEqual(radius,contact.Radius);
                        var center = new Vector3(contact.End.X,.14f,contact.End.Y);
                        var vertices = mesh.vertices;
                        var impact = mesh.GetTriangles(0);
                        foreach (var dir in new[] { Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
                            Assert.IsTrue(impact.Any(i => (vertices[i]-center-dir*radius).sqrMagnitude < .000001f),
                                $"Missing edge of pulse {pulses} at {contact.End.X}, {contact.End.Y}");
                    }
                    if (!record) continue;
                    cam.targetTexture = rt;
                    cam.aspect = 1.5f;
                    cam.orthographicSize = 5.2f;
                    cam.transform.position = new Vector3(focus.X,0,focus.Y) - cam.transform.forward*32;
                    Save(cam,rt,"garden/starfall/"+frame.ToString("D3"));
                }
                Assert.AreEqual(4,checkedPulses);
            }
            finally
            {
                match.Cue -= Observe;
                if (record)
                {
                    cam.targetTexture = null;
                    cam.aspect = aspect;
                    cam.orthographicSize = size;
                    cam.transform.position = oldPosition;
                    RenderTexture.ReleaseTemporary(rt);
                }
            }
            yield return null;
        }

        [UnityTest] public IEnumerator FootDecalsRenderTheFourAtlasCells()
        {
            // Read the runtime UVs through the shader, including Android texture compression.
            var world = GameObject.Find("Battle World").transform;
            var stage = new GameObject("Foot decal samples").transform;
            var cam = new GameObject("Decal camera").AddComponent<Camera>();
            cam.transform.SetParent(stage,false);
            var rt = RenderTexture.GetTemporary(512,128,24);
            try
            {
                var names = new[] { "Blue foot glow", "Red foot glow", "Target ring", "Blue Hero" };
                for (int i=0;i<names.Length;i++)
                {
                    var source = world.Find(names[i]);
                    var tile = new GameObject(names[i]) { layer = 30 };
                    tile.transform.SetParent(stage,false);
                    tile.transform.localPosition = Vector3.right*((i-1.5f)*2.8f);
                    tile.AddComponent<MeshFilter>().sharedMesh = source.GetComponent<MeshFilter>().sharedMesh;
                    tile.AddComponent<MeshRenderer>().sharedMaterial = source.GetComponent<MeshRenderer>().sharedMaterial;
                }
                cam.enabled = false;
                cam.cullingMask = 1<<30;
                cam.orthographic = true;
                cam.orthographicSize = 1.4f;
                cam.aspect = 4;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.gray;
                cam.targetTexture = rt;
                cam.transform.SetPositionAndRotation(Vector3.up*10,Quaternion.Euler(90,0,0));
                var shot = Capture(cam,rt);
                try
                {
                    if (System.Environment.GetEnvironmentVariable("STARFALL_RECORD") == "1")
                        WriteFrame(shot,"unit-review/foot-cells");
                    var blue = shot.GetPixel(99,64);
                    var red = shot.GetPixel(227,64);
                    var gold = shot.GetPixel(366,64);
                    Assert.Greater(blue.b,blue.r+.3f);
                    Assert.Greater(red.r,red.b+.3f);
                    Assert.Greater(gold.g,gold.b+.08f);
                    float center = shot.GetPixel(448,64).grayscale;
                    float penumbra = shot.GetPixel(470,64).grayscale;
                    float outer = shot.GetPixel(490,64).grayscale;
                    Assert.Less(center,penumbra);
                    Assert.Less(penumbra,outer);
                    Assert.Greater(outer-center,.2f);
                    Assert.AreEqual(shot.GetPixel(0,0).grayscale,shot.GetPixel(64,64).grayscale,.03f);
                }
                finally { Object.Destroy(shot); }
            }
            finally
            {
                cam.targetTexture = null;
                RenderTexture.ReleaseTemporary(rt);
                Object.Destroy(stage.gameObject);
            }
            yield return null;
        }

        [UnityTest] public IEnumerator UnitsAndBuildingsRenderTheirTransparentPaintings()
        {
            using var art = new ArenaArt(game.Garden,game.UnitSprites);
            var stage = new GameObject("Unit portraits").transform;
            bool record = System.Environment.GetEnvironmentVariable("STARFALL_RECORD") == "1";
            try
            {
                void Check(UnitKind kind, Team team, string texture)
                {
                    var model = art.CreateModel(kind,team,stage);
                    var body = model.Find("Body");
                    var surface = body.GetComponent<MeshRenderer>().sharedMaterial;
                    Assert.AreSame(game.UnitSprites.shader,surface.shader);
                    string folder = kind==UnitKind.Base || kind==UnitKind.Tower ? "StructureParts/" : "UnitSprites/";
                    Assert.AreSame(Resources.Load<Texture2D>(folder+texture),surface.mainTexture);
                    Assert.AreEqual(texture=="minion_red" ? new Color(1.12f,1,.96f) : Color.white,surface.GetColor("_Tint"));
                    Assert.AreEqual(4,body.GetComponent<MeshFilter>().sharedMesh.vertexCount);
                    Assert.Less(Quaternion.Angle(game.FollowCamera.transform.rotation,body.rotation),.1f);
                    var other = art.CreateModel(kind,team,stage).Find("Body");
                    Assert.AreSame(surface,other.GetComponent<Renderer>().sharedMaterial);
                    Assert.AreSame(body.GetComponent<MeshFilter>().sharedMesh,other.GetComponent<MeshFilter>().sharedMesh);
                    Portrait(game.FollowCamera,body,record ? $"unit-review/{team}-{kind}" : null,2.2f);
                }
                foreach (var team in new[] { Team.Blue, Team.Red })
                {
                    var suffix = team == Team.Red ? "_red" : "_blue";
                    Check(UnitKind.Minion,team,"minion"+suffix);
                    Check(UnitKind.Tower,team,"tower"+suffix+"_parts_0");
                    Check(UnitKind.Base,team,"core"+suffix+"_parts_0");
                }
                Check(UnitKind.Monster,Team.Neutral,"creep_mushroom");
                Check(UnitKind.Boss,Team.Neutral,"boss_startide");
            }
            finally { Object.Destroy(stage.gameObject); }
            yield return null;
        }

        [UnityTest] public IEnumerator BillboardsRespectFootDepthAndScenery()
        {
            game.enabled = false;
            using var art = new ArenaArt(game.Garden,game.UnitSprites);
            var stage = new GameObject("Billboard test").transform;
            var rt = RenderTexture.GetTemporary(320,320,24);
            var cam = new GameObject("Billboard camera").AddComponent<Camera>();
            cam.transform.SetParent(stage,false);
            cam.enabled = false;
            cam.cullingMask = 1<<30;
            cam.orthographic = true;
            cam.orthographicSize = 1.75f;
            cam.aspect = 1;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.targetTexture = rt;
            cam.transform.rotation = game.FollowCamera.transform.rotation;
            bool record = System.Environment.GetEnvironmentVariable("STARFALL_RECORD") == "1";
            Color32[] Read(string name = null)
            {
                var shot = Capture(cam,rt);
                try
                {
                    if (record && name != null) WriteFrame(shot,"unit-review/depth/"+name);
                    return shot.GetPixels32();
                }
                finally { Object.Destroy(shot); }
            }
            void LookAt(Vector3 foot) => cam.transform.position = foot+cam.transform.up-cam.transform.forward*32;
            try
            {
                var blue = art.CreateHero(Team.Blue,stage);
                var red = art.CreateHero(Team.Red,stage);
                var a = blue.Root.Find("Body").GetComponent<Renderer>();
                var b = red.Root.Find("Body").GetComponent<Renderer>();
                a.gameObject.layer = b.gameObject.layer = 30;
                LookAt(Vector3.zero);
                foreach (int sign in new[] { -1, 1 })
                {
                    blue.Root.position = Vector3.forward*(sign*.14f);
                    red.Root.position = -blue.Root.position;
                    a.enabled = false;
                    var redOnly = Read();
                    a.enabled = true;
                    b.enabled = false;
                    var blueOnly = Read();
                    b.enabled = true;
                    var both = Read(sign < 0 ? "blue-front" : "red-front");
                    var front = sign < 0 ? blueOnly : redOnly;
                    int overlap = 0, match = 0;
                    for (int i=0;i<both.Length;i++)
                    {
                        if (blueOnly[i].g < 60 || redOnly[i].r < 100 ||
                            Mathf.Abs(blueOnly[i].g-redOnly[i].g) < 50) continue;
                        overlap++;
                        if (Mathf.Abs(both[i].g-front[i].g) <= 3) match++;
                    }
                    Assert.Greater(overlap,1500);
                    Assert.Greater(match,overlap*.94f,"Foreground must follow the foot, regardless of spawn order");
                }
                b.enabled = false;
                blue.Root.position = Vector3.zero;
                var normal = Read("normal");
                var block = new MaterialPropertyBlock();
                block.SetFloat("_Flash",1);
                a.SetPropertyBlock(block);
                var white = Read("flash");
                Assert.Greater(white.Count(c=>c.r>249 && c.g>249 && c.b>249),normal.Length/12);
                Assert.Greater(white.Count(c=>c.r>8 && c.r<245),150,"Missing blended silhouette");
                Assert.AreEqual(0,white[0].r,"Transparent corner must stay empty");
                Assert.Greater(white.Average(c=>(int)c.r),normal.Average(c=>(int)c.r)+10);

                // The direction arrow has a camera-facing depth bias to clear shrubs.
                // Cross the opaque silhouette with the same geometry in both queues.
                var line = Object.Instantiate(GameObject.Find("Dash direction").GetComponent<LineRenderer>(),stage);
                line.gameObject.layer = 30;
                line.enabled = line.useWorldSpace = true;
                line.startColor = line.endColor = Color.cyan;
                line.positionCount = 2;
                var cross = cam.transform.up-cam.transform.forward*2;
                line.SetPosition(0,cross-Vector3.right*2);
                line.SetPosition(1,cross+Vector3.right*2);
                var guide = Read("guide");
                line.sharedMaterial = game.Strokes;
                var combat = Read("combat");
                line.enabled = false;
                Assert.Greater(guide.Count(c=>c.g>240 && c.r<10),100,"Guide missing outside the sprite");
                int Covered(Color32[] shot) => white.Where((c,i)=>c.r>250 && shot[i].r<230).Count();
                Assert.Greater(Covered(combat),500,"Combat stroke must cross the sprite");
                Assert.AreEqual(0,Covered(guide),"Guide cut through the sprite");

                // Compare the flashed silhouette against the actual bridge, posts, altar and trees.
                var scenery = new GameObject("Scenery").transform;
                scenery.SetParent(stage,false);
                art.CreateMap(scenery);
                foreach (Transform part in scenery) part.gameObject.layer = 30;
                int Hidden(float x, float z, string name)
                {
                    blue.Root.position = new Vector3(x,0,z);
                    LookAt(blue.Root.position);
                    var shot = Read(name);
                    int hidden = 0;
                    for (int i=0;i<shot.Length;i++)
                        if (white[i].r>250 && shot[i].r<230) hidden++;
                    return hidden;
                }
                Assert.Less(Hidden(0,0,"bridge"),20);
                Assert.Less(Hidden(0,9,"altar"),20);
                Assert.Greater(Hidden(2.79f,-1.63f,"post-behind"),400);
                Assert.Less(Hidden(2.79f,-3.7f,"post-front"),20);
                // At z=5.95 the unit is in front of the trunk, behind the painted shrub.
                Assert.Greater(Hidden(5.69f,5.95f,"shrub-behind"),500);
                Assert.Less(Hidden(5.69f,4.53f,"shrub-front"),100);
                foreach (Transform part in scenery)
                    if (!part.name.StartsWith("Environment_Trees_A_")) part.gameObject.SetActive(false);
                Assert.Greater(Hidden(5.69f,6.7f,"pine-behind"),1000);
                Assert.Less(Hidden(5.69f,5.95f,"pine-front"),100);
            }
            finally
            {
                cam.targetTexture = null;
                RenderTexture.ReleaseTemporary(rt);
                Object.Destroy(stage.gameObject);
            }
            yield return null;
        }

        [UnityTest] public IEnumerator GardenReusesGeometryAndFreezesWithMatch()
        {
            var world = GameObject.Find("Battle World").transform;
            var copy = new GameObject("Map cache check");
            using var art = new ArenaArt(game.Garden,game.UnitSprites);
            art.CreateMap(copy.transform);
            var regions = copy.GetComponentsInChildren<MeshFilter>();
            Assert.IsNotEmpty(regions);
            var foliage = Resources.Load<Material>("GardenFoliage");
            var props = Resources.Load<Material>("GardenRiverProps");
            Assert.IsNotNull(foliage);
            Assert.IsNotNull(props);
            Assert.IsNotNull(world.Find("Garden foliage"));
            Assert.IsNotNull(world.Find("River props"));
            Assert.AreEqual(24,regions.Count(r=>r.name.StartsWith("Environment_")));
            foreach (var region in regions)
            {
                var original = world.Find(region.name);
                Assert.IsNotNull(original);
                Assert.AreSame(original.GetComponent<MeshFilter>().sharedMesh, region.sharedMesh);
                var expected = region.name == "Garden foliage" ? foliage :
                    region.name == "River props" ? props :
                    region.name == "Garden contact shadows" ? Resources.Load<Material>("UnitFootRings") : game.Garden;
                if (region.name.StartsWith("Environment_"))
                {
                    expected = original.GetComponent<MeshRenderer>().sharedMaterial;
                    Assert.AreSame(foliage.shader,expected.shader);
                    Assert.AreSame(Resources.Load<Texture2D>("EnvSprites/"+region.name),expected.mainTexture);
                }
                Assert.AreSame(expected, region.GetComponent<MeshRenderer>().sharedMaterial);
                Assert.AreSame(expected, original.GetComponent<MeshRenderer>().sharedMaterial);
                Assert.IsTrue(expected.shader.isSupported);
                Assert.IsNull(region.GetComponent<Collider>());
            }
            var feet = Resources.Load<Material>("UnitFootRings");
            Assert.IsTrue(feet.shader.isSupported);
            var sharedShadow = world.Find("Blue Hero").GetComponent<MeshFilter>().sharedMesh;
            foreach (Team team in new[] { Team.Blue, Team.Red })
            {
                var minion = art.CreateModel(UnitKind.Minion,team,copy.transform);
                Assert.AreSame(game.UnitSprites.shader,minion.Find("Body").GetComponent<MeshRenderer>().sharedMaterial.shader);
                var shadow = minion.Find("Minion shadow");
                Assert.AreSame(feet,shadow.GetComponent<MeshRenderer>().sharedMaterial);
                Assert.AreSame(sharedShadow,shadow.GetComponent<MeshFilter>().sharedMesh);
                var ring = world.Find(team+" foot glow");
                Assert.AreSame(feet,ring.GetComponent<MeshRenderer>().sharedMaterial);
                Assert.AreEqual(4,ring.GetComponent<MeshFilter>().sharedMesh.vertexCount);
                Assert.AreSame(game.Garden,art.CreateModel(UnitKind.Clone,team,copy.transform).GetComponent<MeshRenderer>().sharedMaterial);
                var anchor = art.CreateModel(UnitKind.Anchor,team,copy.transform);
                var wall = art.CreateModel(UnitKind.Wall,team,copy.transform);
                string Part(Transform t,string name) => t.Find(name).GetComponent<Renderer>().sharedMaterial.mainTexture.name;
                Assert.AreEqual(team==Team.Blue ? "Summons_A_0" : "Summons_A_1",Part(anchor,"Body"));
                Assert.AreEqual("Summons_A_2",Part(wall,"Wall middle"));
                Assert.AreEqual("Summons_A_3",Part(wall,"Wall left end"));
                Assert.AreEqual("Summons_A_3",Part(wall,"Wall right end"));
            }
            foreach (var kind in new[] { UnitKind.Monster, UnitKind.Boss })
            {
                var monster = art.CreateModel(kind,Team.Neutral,copy.transform);
                Assert.AreSame(game.UnitSprites.shader,monster.Find("Body").GetComponent<MeshRenderer>().sharedMaterial.shader);
                var shadow = monster.Find(kind+" shadow");
                Assert.AreSame(feet,shadow.GetComponent<MeshRenderer>().sharedMaterial);
                Assert.AreSame(sharedShadow,shadow.GetComponent<MeshFilter>().sharedMesh);
            }
            Debug.Log($"Garden: {regions.Length} batches, {regions.Sum(r => r.sharedMesh.vertexCount)} vertices");
            copy.SetActive(false);
            Object.Destroy(copy);
            game.enabled = false;
            var cam = game.FollowCamera;
            var hud = game.Hud.GetComponent<Canvas>();
            Assert.IsNotNull(world.Find("Garden floor"));
            Assert.IsTrue(game.Garden.shader.isSupported);
            Assert.AreEqual("GardenFloor", game.Garden.GetTexture("_GardenMap").name);
            Assert.Less(regions.Sum(r => r.sharedMesh.vertexCount), 150000);
            float RiverTime() => Shader.GetGlobalFloat("_StarfallRiverTime");
            game.Simulation.Start();
            float initial = RiverTime();
            game.Advance(.2f);
            float moving = RiverTime();
            Assert.Greater(moving, initial);
            game.Pause();
            game.Advance(.5f);
            Assert.AreEqual(moving, RiverTime());
            game.Resume();
            game.Advance(.1f);
            Assert.Greater(RiverTime(), moving);
            if (System.Environment.GetEnvironmentVariable("STARFALL_RECORD") == "1")
            {
#if UNITY_EDITOR
                RecordEnvironmentPrefabs();
#endif
                var canvasMode = hud.renderMode;
                var uiCamera = hud.worldCamera;
                float plane = hud.planeDistance;
                float aspect = cam.aspect;
                var oldPosition = cam.transform.position;
                float size = cam.orthographicSize;
                var scaler = hud.GetComponent<UnityEngine.UI.CanvasScaler>();
                float scale = hud.scaleFactor;
                var layers = world.Cast<Transform>().Where(t=>t.name=="Garden foliage" || t.name=="River props" ||
                    t.name=="Garden contact shadows" || t.name.StartsWith("Environment_"))
                    .Select(t=>t.GetComponent<MeshRenderer>()).ToArray();
                // Identical camera and game state for pixel checks of lane and targeting occlusion.
                void RecordLayers(RenderTexture target, string name)
                {
                    Save(cam,target,"garden/"+name);
                    foreach (var layer in layers) layer.enabled = false;
                    try { Save(cam,target,"garden/control/"+name); }
                    finally { foreach (var layer in layers) layer.enabled = true; }
                }
                try
                {
                    hud.renderMode = RenderMode.ScreenSpaceCamera;
                    hud.worldCamera = cam;
                    hud.planeDistance = 2;
                    scaler.enabled = false;
                    foreach (var resolution in new[] { new Vector2Int(2340,1080), new Vector2Int(1560,720), new Vector2Int(1280,720), new Vector2Int(1024,768) })
                    {
                        var screen = RenderTexture.GetTemporary(resolution.x,resolution.y,24);
                        try
                        {
                            cam.targetTexture = screen;
                            cam.aspect = (float)screen.width / screen.height;
                            hud.scaleFactor = Mathf.Min(screen.width/1160f,screen.height/720f);
                            Canvas.ForceUpdateCanvases();
                            game.Advance(.1f);
                            Save(cam,screen,"garden/opening-"+screen.width);
                            // Use a fixed world-space scale for the two banks on phones and tablets.
                            var position = cam.transform.position;
                            float zoom = cam.orthographicSize;
                            hud.enabled = false;
                            cam.orthographicSize = 6.1f;
                            cam.transform.position = -cam.transform.forward * 32;
                            RecordLayers(screen,"middle-"+screen.width);
                            cam.transform.position = position;
                            cam.orthographicSize = zoom;
                            hud.enabled = true;
                            Canvas.ForceUpdateCanvases();
                            var button = GameObject.Find("Ability R").transform;
                            var origin = RectTransformUtility.WorldToScreenPoint(cam,button.position);
                            game.Router.Begin(Ability.R,47,origin);
                            game.Router.Aim(47,origin+new Vector2(34,-22)*hud.scaleFactor);
                            game.Advance(1f/60);
                            Assert.AreEqual(Ability.R,game.Router.Pending);
                            Assert.IsFalse(game.Router.Cancelling);
                            Assert.IsTrue(GameObject.Find("Target area").GetComponent<LineRenderer>().enabled);
                            RecordLayers(screen,"aim-"+screen.width);
                            game.Router.Cancel();
                        }
                        finally
                        {
                            cam.targetTexture = null;
                            RenderTexture.ReleaseTemporary(screen);
                        }
                    }
                }
                finally
                {
                    hud.renderMode = canvasMode;
                    hud.enabled = true;
                    hud.worldCamera = uiCamera;
                    hud.planeDistance = plane;
                    hud.scaleFactor = scale;
                    scaler.enabled = true;
                    cam.aspect = aspect;
                    cam.orthographicSize = size;
                    cam.transform.position = oldPosition;
                }
                hud.enabled = false;
                var rt = RenderTexture.GetTemporary(1728, 972, 24);
                try
                {
                    cam.targetTexture = rt;
                    cam.aspect = (float)rt.width / rt.height;
                    cam.orthographicSize = 16.2f;
                    cam.transform.position = -cam.transform.forward * 32;
                    RecordLayers(rt,"arena");
                    cam.orthographicSize = 7;
                    cam.transform.position = new Vector3(-20, 0, 1) - cam.transform.forward * 32;
                    Save(cam, rt, "garden/base");
                    cam.transform.position = new Vector3(0, 0, 10) - cam.transform.forward * 32;
                    Save(cam, rt, "garden/river");
                    cam.orthographicSize = 3.8f;
                    cam.transform.position = new Vector3(0,0,14) - cam.transform.forward * 32;
                    Save(cam, rt, "garden/bridge");
                    cam.transform.position = new Vector3(16, 0, 1) - cam.transform.forward * 32;
                    Save(cam, rt, "garden/tower");
                }
                finally
                {
                    hud.enabled = true;
                    cam.targetTexture = null;
                    cam.aspect = aspect;
                    cam.orthographicSize = size;
                    cam.transform.position = oldPosition;
                    RenderTexture.ReleaseTemporary(rt);
                }
            }
            yield return null;
        }

#if UNITY_EDITOR
        static void RecordEnvironmentPrefabs()
        {
            var camera = new GameObject("Environment previews").AddComponent<Camera>();
            camera.enabled = false;
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(26,39,61,255);
            var rt = RenderTexture.GetTemporary(640,512,24);
            try
            {
                camera.targetTexture = rt;
                camera.aspect = 1.25f;
                foreach (var guid in UnityEditor.AssetDatabase.FindAssets("t:Prefab",new[] { "Assets/Art/Environment" }))
                {
                    var path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                    var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    var model = Object.Instantiate(asset,Vector3.right*200,Quaternion.identity);
                    var bounds = model.GetComponent<Renderer>().bounds;
                    foreach (var angle in new[] { new Vector2(24,0), new Vector2(29,-33), new Vector2(27,131), new Vector2(55,0) })
                    {
                        camera.transform.rotation = Quaternion.Euler(angle.x,angle.y,0);
                        camera.transform.position = bounds.center - camera.transform.forward*15;
                        camera.orthographicSize = bounds.extents.magnitude*1.04f;
                        Save(camera,rt,"environment/views/"+asset.name+"-"+angle.x);
                    }
                    model.SetActive(false);
                    Object.Destroy(model);
                }
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.ReleaseTemporary(rt);
                Object.Destroy(camera.gameObject);
            }
        }
#endif
    }
}
