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
            var art = new ArenaArt(game.Garden);
            art.CreateMap(copy.transform);
            var regions = copy.GetComponentsInChildren<MeshFilter>();
            Assert.IsNotEmpty(regions);
            foreach (var region in regions)
            {
                var original = world.Find(region.name);
                Assert.IsNotNull(original);
                Assert.AreSame(original.GetComponent<MeshFilter>().sharedMesh, region.sharedMesh);
                Assert.AreSame(game.Garden, region.GetComponent<MeshRenderer>().sharedMaterial);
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
                try
                {
                    hud.renderMode = RenderMode.ScreenSpaceCamera;
                    hud.worldCamera = cam;
                    hud.planeDistance = 2;
                    scaler.enabled = false;
                    foreach (var resolution in new[] { new Vector2Int(1560,720), new Vector2Int(1024,768) })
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
                    Save(cam, rt, "garden/arena");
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
