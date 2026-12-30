using System.IO;
using Starfall.Mobile.View;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Starfall.Mobile.Editor
{
    public static class GardenAssets
    {
        const string Folder = "Assets/Art/Environment";
        const string MaterialPath = "Assets/Art/Starfall.mat";

        [MenuItem("Starfall/Environment/Rebuild prefabs")]
        public static void Rebuild()
        {
            if (!AssetDatabase.IsValidFolder(Folder))
                AssetDatabase.CreateFolder("Assets/Art","Environment");
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (!material) throw new FileNotFoundException(MaterialPath);
            foreach (var mesh in ArenaArt.EnvironmentMeshes())
            {
                var path = Folder + "/" + mesh.name;
                var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path+".asset");
                if (existing)
                {
                    // Update in place so scenes and prefab overrides keep their mesh references.
                    EditorUtility.CopySerialized(mesh,existing);
                    Object.DestroyImmediate(mesh);
                }
                else
                {
                    existing = mesh;
                    AssetDatabase.CreateAsset(mesh,path+".asset");
                }
                var root = new GameObject(existing.name);
                try
                {
                    root.AddComponent<MeshFilter>().sharedMesh = existing;
                    var renderer = root.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = material;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                    renderer.lightProbeUsage = LightProbeUsage.Off;
                    renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                    if (!PrefabUtility.SaveAsPrefabAsset(root,path+".prefab"))
                        throw new IOException("Cannot save " + path);
                }
                finally { Object.DestroyImmediate(root); }
            }
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Starfall/Environment/Export unitypackage")]
        public static void Export()
        {
            Rebuild();
            var destination = Path.GetFullPath("../output/mobile/StarfallEnvironment.unitypackage");
            Directory.CreateDirectory(Path.GetDirectoryName(destination));
            AssetDatabase.ExportPackage(new[] { Folder, MaterialPath, "Assets/Art/Starfall.shader",
                "Assets/Art/GardenFloor.png" },destination,ExportPackageOptions.Recurse);
            Debug.Log("Starfall environment exported to " + destination);
        }
    }
}
