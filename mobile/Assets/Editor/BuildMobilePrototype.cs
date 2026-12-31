using System.IO;
using Starfall.Mobile.Input;
using Starfall.Mobile.UI;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Starfall.Mobile.Editor
{
    public static class BuildMobilePrototype
    {
        public const string ScenePath = "Assets/Scenes/Main.unity";
        const string Art = "Assets/Art/";

        // The scene only owns stable asset references. Match-specific objects, input bindings
        // and UI listeners live together at runtime, not as transient editor callbacks.
        [MenuItem("Starfall/Regenerate Main Scene")]
        public static void BuildScene()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Configure();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
            camera.tag = "MainCamera";
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.24f, .61f, .48f);
            camera.orthographic = true;
            camera.orthographicSize = 8.8f;
            camera.nearClipPlane = .1f;
            camera.farClipPlane = 90;
            camera.allowHDR = false;
            camera.transform.rotation = Quaternion.Euler(55, 0, 0);
            camera.transform.position = -camera.transform.forward * 32;
            camera.GetUniversalAdditionalCameraData().renderShadows = false;

            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var controller = new GameObject("Starfall", typeof(AudioSource), typeof(MatchDriver), typeof(MobileInputRouter));
            var driver = controller.GetComponent<MatchDriver>();
            driver.FollowCamera = camera;
            driver.Garden = SharedMaterial("Starfall");
            driver.Strokes = SharedMaterial("Strokes");
            driver.UnitSprites = SharedMaterial("Starfall_Sprite25D");
            driver.Router = controller.GetComponent<MobileInputRouter>();
            var canvas = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler), typeof(SkillRaycaster), typeof(MobileHud));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1160, 720);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            driver.Hud = canvas.GetComponent<MobileHud>();
            driver.Hud.Typeface = Require<Font>(Art + "StarfallSC.ttf");
            driver.Hud.Atlas = Require<Texture2D>(Art + "HudAtlas.png");
            Directory.CreateDirectory("Assets/Scenes");
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new BuildFailedException("Cannot save " + ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("Starfall: scene created and registered: " + ScenePath);
        }

        static T Require<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path)
            ?? throw new BuildFailedException("Missing asset: " + path);

        static Material SharedMaterial(string name)
        {
            string path = Art + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(Require<Shader>(Art + name + ".shader"));
                if (name == "Strokes")
                {
                    material.SetTexture("_WindAtlas", Require<Texture2D>(Art + "GaleWind.png"));
                    material.SetTexture("_BrushAtlas", Require<Texture2D>("Assets/Resources/VFX/BrushAtlas.png"));
                }
                if (name == "Starfall")
                {
                    material.SetTexture("_GardenMap", Require<Texture2D>(Art + "GardenFloor.png"));
                    material.SetTexture("_WaterAlbedo", Require<Texture2D>(Art + "RefSupplement/WaterAlbedo_1024x1024.png"));
                    material.SetTexture("_WaterCaustics", Require<Texture2D>(Art + "RefSupplement/WaterCausticsMask_1024x1024.png"));
                }
                AssetDatabase.CreateAsset(material, path);
            }
            return material;
        }

        static void Configure()
        {
            const string path = Art + "MobilePipeline.asset";
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            if (!pipeline)
            {
                var renderer = Require<UniversalRendererData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/UniversalRendererData.asset");
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                pipeline.supportsHDR = false;
                pipeline.msaaSampleCount = 2;
                pipeline.shadowDistance = 0;
                AssetDatabase.CreateAsset(pipeline, path);
            }
            GraphicsSettings.defaultRenderPipeline = pipeline;
            PlayerSettings.companyName = "Starfall Studio";
            PlayerSettings.productName = "星辉峡谷";
            PlayerSettings.bundleVersion = "0.5.4";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown, new[] { Require<Texture2D>(Art + "Starbud.png") });
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.starfallarena.mobile");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel23;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)35;
            PlayerSettings.Android.bundleVersionCode = 10;
            PlayerSettings.Android.buildApkPerCpuArchitecture = false;
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
        }

        [MenuItem("Starfall/Build Android APK")]
        public static void BuildAndroidApk()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                throw new BuildFailedException("Switch to Android first or run with -buildTarget Android.");
            Configure();
            AssetDatabase.SaveAssets();
            AndroidPackage.Build(ScenePath);
        }
    }
}
