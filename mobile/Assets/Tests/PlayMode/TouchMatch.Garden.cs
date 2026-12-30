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
            var mesh = GameObject.Find("Combat effects").GetComponent<MeshFilter>().sharedMesh;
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
                    if (pulses != checkedPulses)
                    {
                        checkedPulses++;
                        Assert.AreEqual(checkedPulses,pulses);
                        float radius = pulses == 4 ? match.Player.Skill(Ability.R).Radius : MobileHero.StarImpactRadius;
                        Assert.AreEqual(radius,contact.Radius);
                        var center = new Vector3(contact.End.X,.14f,contact.End.Y);
                        var vertices = mesh.vertices;
                        foreach (var dir in new[] { Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
                            Assert.IsTrue(vertices.Any(v => (v-center-dir*radius).sqrMagnitude < .000001f),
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

        [UnityTest] public IEnumerator GardenReusesGeometryAndFreezesWithMatch()
        {
            var world = GameObject.Find("Battle World").transform;
            var copy = new GameObject("Map cache check");
            var art = new ArenaArt(game.Garden,game.Units,game.EnemyUnits);
            art.CreateMap(copy.transform);
            var regions = copy.GetComponentsInChildren<MeshFilter>();
            Assert.IsNotEmpty(regions);
            var foliage = Resources.Load<Material>("GardenFoliage");
            var props = Resources.Load<Material>("GardenRiverProps");
            Assert.IsNotNull(foliage);
            Assert.IsNotNull(props);
            Assert.IsNotNull(world.Find("Garden foliage"));
            Assert.IsNotNull(world.Find("River props"));
            foreach (var region in regions)
            {
                var original = world.Find(region.name);
                Assert.IsNotNull(original);
                Assert.AreSame(original.GetComponent<MeshFilter>().sharedMesh, region.sharedMesh);
                var expected = region.name == "Garden foliage" ? foliage :
                    region.name == "River props" ? props : game.Garden;
                Assert.AreSame(expected, region.GetComponent<MeshRenderer>().sharedMaterial);
                Assert.AreSame(expected, original.GetComponent<MeshRenderer>().sharedMaterial);
                Assert.IsTrue(expected.shader.isSupported);
                Assert.IsNull(region.GetComponent<Collider>());
            }
            foreach (Team team in new[] { Team.Blue, Team.Red })
            {
                var minion = art.CreateModel(UnitKind.Minion,team,copy.transform);
                var surface = team == Team.Blue ? game.Units : game.EnemyUnits;
                Assert.AreSame(surface,minion.GetComponent<MeshRenderer>().sharedMaterial);
                Assert.AreSame(game.Garden,minion.Find("Minion shadow").GetComponent<MeshRenderer>().sharedMaterial);
                var ring = world.Find(team+" foot glow");
                Assert.AreSame(game.Strokes,ring.GetComponent<MeshRenderer>().sharedMaterial);
                foreach (var kind in new[] { UnitKind.Tower, UnitKind.Base, UnitKind.Wall, UnitKind.Clone })
                    Assert.AreSame(game.Garden,art.CreateModel(kind,team,copy.transform).GetComponent<MeshRenderer>().sharedMaterial);
            }
            Assert.AreSame(game.Garden,art.CreateModel(UnitKind.Monster,Team.Neutral,copy.transform).GetComponent<MeshRenderer>().sharedMaterial);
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
                var plants = world.Find("Garden foliage").GetComponent<MeshRenderer>();
                var details = world.Find("River props").GetComponent<MeshRenderer>();
                // Identical camera and game state for pixel checks of lane and targeting occlusion.
                void RecordLayers(RenderTexture target, string name)
                {
                    Save(cam,target,"garden/"+name);
                    plants.enabled = details.enabled = false;
                    try { Save(cam,target,"garden/control/"+name); }
                    finally { plants.enabled = details.enabled = true; }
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
