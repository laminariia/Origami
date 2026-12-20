using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Origami.Runtime.Sunroom;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Origami.Tests.Sunroom
{
    public sealed class SunroomSceneTests
    {
        const string ScenePath = "Assets/Scenes/AstraFirstPerson.unity";

        [Test]
        public void SavedSceneHasOneCameraNoHudAndConnectedMaterials()
        {
            var scene = EditorSceneManager.OpenPreviewScene(ScenePath);
            try
            {
                var roots = scene.GetRootGameObjects();
                IEnumerable<T> All<T>() where T : Component =>
                    roots.SelectMany(r => r.GetComponentsInChildren<T>(true));

                Assert.AreEqual(1, All<Camera>().Count());
                Assert.NotNull(All<Camera>().Single().GetComponent<SeatedView>());
                Assert.IsEmpty(All<Canvas>());
                foreach (var t in All<Transform>())
                    Assert.Zero(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject), t.name);

                foreach (var renderer in All<Renderer>())
                {
                    Assert.IsNotEmpty(renderer.sharedMaterials, renderer.name);
                    foreach (var mat in renderer.sharedMaterials)
                    {
                        Assert.NotNull(mat, renderer.name);
                        Assert.IsTrue(mat.shader.isSupported, mat.name);
                        Assert.IsFalse(ShaderUtil.ShaderHasError(mat.shader), mat.name);
                    }
                }
                var die = All<TrayRoll>().Single();
                Assert.AreEqual(35, die.spaces.Distinct().Count());
                Assert.AreEqual(die.spaces[0].position, die.pawn.position);
                Assert.NotNull(die.felt);
                Assert.AreEqual(.023f, die.die.GetComponent<BoxCollider>().size.y, .00001f);
                var hands = All<HandsAtTable>().Single();
                Assert.AreEqual(4.8f, hands.gesture.length, .001f);
                Assert.IsTrue(hands.gripPawn.IsChildOf(hands.transform));
                Assert.IsTrue(hands.gripKnight.IsChildOf(hands.transform));
                Assert.AreNotSame(hands.pawn, die.pawn);
                Assert.NotNull(hands.knight);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void ArtworkAndNormalMapsAreBoundToTheirOwnSlots()
        {
            foreach (var csv in Directory.GetFiles("ArtSource/Sunroom", "Materials.csv", SearchOption.AllDirectories))
            {
                string group = Path.GetFileName(Path.GetDirectoryName(csv));
                foreach (string row in File.ReadLines(csv).Skip(1).Where(line => !string.IsNullOrWhiteSpace(line)))
                {
                    var cells = row.Split(',');
                    var mat = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Design/Sunroom/Materials/{group}_{cells[0]}.mat");
                    for (int i = 4; i < cells.Length; i += 2)
                    {
                        if (string.IsNullOrEmpty(cells[i])) continue;
                        string path = $"Assets/Design/Sunroom/{group}/{cells[i]}";
                        Assert.IsNotNull(mat, path);
                        var map = mat.GetTexture(i == 4 ? "_BaseMap" : "_BumpMap");
                        Assert.AreEqual(path, AssetDatabase.GetAssetPath(map), mat.name);
                        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                        Assert.AreEqual(i == 4, importer.sRGBTexture, path);
                        if (i == 6) Assert.AreEqual(TextureImporterType.NormalMap, importer.textureType, path);
                    }
                }
            }
        }

        [Test]
        public void ImportedFacesHaveNormalsAndUsableUVs()
        {
            foreach (var path in Directory.GetFiles("Assets/Design/Sunroom", "*.fbx", SearchOption.AllDirectories))
            {
                var meshes = AssetDatabase.LoadAllAssetsAtPath(path.Replace('\\', '/')).OfType<Mesh>().ToArray();
                Assert.IsNotEmpty(meshes, path);
                foreach (var mesh in meshes)
                {
                    var indices = mesh.triangles;
                    var uv = mesh.uv;
                    Assert.AreEqual(mesh.vertexCount, mesh.normals.Length, path);
                    Assert.AreEqual(mesh.vertexCount, uv.Length, path);
                    for (int i = 0; i < indices.Length; i += 3)
                    {
                        var a = uv[indices[i + 1]] - uv[indices[i]];
                        var b = uv[indices[i + 2]] - uv[indices[i]];
                        float area = Mathf.Abs(a.x * b.y - a.y * b.x);
                        if (!float.IsFinite(area) || area < 1e-14f)
                            Assert.Fail($"Collapsed UV in {path}, {mesh.name}, triangle {i / 3}");
                    }
                }
            }
        }

        [Test]
        public void PrintAndAnchorsUseTheSameUnstretchedCoordinates()
        {
            var scene = EditorSceneManager.OpenPreviewScene(ScenePath);
            try
            {
                var tray = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<TrayRoll>()).Single();
                var print = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Design/Sunroom/Board/LakeWind.png");
                Assert.AreEqual(4096, print.width);
                Assert.AreEqual(2560, print.height);
                Assert.IsTrue(print.isDataSRGB && print.mipmapCount > 1);
                var cells = File.ReadAllLines("ArtSource/Sunroom/Board/route.csv");
                Assert.AreEqual(cells.Length, tray.spaces.Length);
                for (int i = 0; i < cells.Length; i++)
                {
                    var p = cells[i].Split(',').Select(s => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
                    var expected = new Vector3((p[0] - .5f) * .6f, .006f, (p[1] - .5f) * .375f);
                    Assert.Less(Vector3.Distance(expected, tray.spaces[i].localPosition), .00001f, $"Cell {i}");
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}
