using System.Linq;
using NUnit.Framework;
using Starfall.Mobile.View;
using UnityEditor;
using UnityEngine;

namespace Starfall.Mobile.Tests
{
    public class EnvironmentAssets
    {
        [Test] public void PrefabsMatchArenaGeometryAndShareGardenMaterial()
        {
            const string folder = "Assets/Art/Environment/";
            var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Starfall.mat");
            Assert.IsNotNull(material);
            int count = 0;
            foreach (var source in ArenaArt.EnvironmentMeshes())
            {
                try
                {
                    string path = folder + source.name;
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path+".prefab");
                    Assert.IsNotNull(prefab,path);
                    Assert.AreSame(material,prefab.GetComponent<MeshRenderer>().sharedMaterial,path);
                    Assert.IsNull(prefab.GetComponentInChildren<Collider>(),path);
                    var mesh = prefab.GetComponent<MeshFilter>().sharedMesh;
                    Assert.AreSame(AssetDatabase.LoadAssetAtPath<Mesh>(path+".asset"),mesh,path);
                    Assert.AreEqual(1,mesh.subMeshCount,path);
                    Assert.IsTrue(mesh.vertices.SequenceEqual(source.vertices) &&
                        mesh.triangles.SequenceEqual(source.triangles) &&
                        mesh.normals.SequenceEqual(source.normals) &&
                        mesh.colors32.SequenceEqual(source.colors32),
                        path+" is out of date. Use Starfall/Environment/Rebuild prefabs.");
                    Assert.IsTrue(mesh.normals.All(n => n.sqrMagnitude > .99f),path);
                    if (source.name.EndsWith("Tower") || source.name.EndsWith("Core"))
                    {
                        // Leave room for the health bar at the fixed 55 degree camera pitch.
                        float height = source.name.EndsWith("Tower") ? 3.72f : 4.1f;
                        float top = mesh.vertices.Max(p => p.y*.574f+p.z*.819f);
                        Assert.Less(top,height*.574f-.14f,path);
                    }
                    count++;
                }
                finally { Object.DestroyImmediate(source); }
            }
            Assert.AreEqual(8,count);
        }
    }
}
