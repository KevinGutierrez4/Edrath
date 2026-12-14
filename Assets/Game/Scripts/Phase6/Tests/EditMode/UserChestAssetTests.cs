#if UNITY_EDITOR
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
namespace Edrath.Phase6.Tests
{
    public sealed class UserChestAssetTests
    {
        const string Folder="Assets/Models/Interactable/UserChest/";
        [Test]public void UserMeshHasSeparateBodyAndHingedLidAndFewerTriangles()
        {
            var model=AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"UserChest.fbx");Assert.That(model,Is.Not.Null);
            var meshes=model.GetComponentsInChildren<MeshFilter>();Assert.That(meshes.Length,Is.EqualTo(2));Assert.That(meshes.Any(f=>f.name=="Lid"),Is.True);
            Assert.That(meshes.Sum(f=>(int)(f.sharedMesh.GetIndexCount(0)/3)),Is.EqualTo(25494));
            foreach(var f in meshes)Assert.That(f.sharedMesh.isReadable,Is.False);
            var importer=(ModelImporter)AssetImporter.GetAtPath(Folder+"UserChest.fbx");Assert.That(importer.importAnimation,Is.False);Assert.That(importer.addCollider,Is.False);
        }
        [Test]public void GameplayPrefabUsesUserArtAndRetainsRootInteractionProxy()
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Resources/InventoryProps/Chest.prefab");
            var view=prefab.GetComponent<InventoryPropView>();Assert.That(view.Lid.name,Is.EqualTo("Lid"));Assert.That(view.OpenSeconds,Is.InRange(.4f,1f));
            Assert.That(prefab.transform.localScale,Is.EqualTo(Vector3.one));Assert.That(prefab.GetComponent<BoxCollider>(),Is.Not.Null);
            Assert.That(Quaternion.Angle(view.Lid.localRotation,Quaternion.Euler(view.LidClosedEuler)),Is.LessThan(.01f));
            var renderers=prefab.transform.Find("Model").GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
            Assert.That(bounds.size.x,Is.InRange(1.1f,1.4f));Assert.That(bounds.size.y,Is.InRange(.75f,1.2f));Assert.That(bounds.size.z,Is.InRange(.7f,1.1f));
            foreach(var r in prefab.GetComponentsInChildren<MeshRenderer>())if(r.transform.IsChildOf(prefab.transform.Find("Model")))Assert.That(AssetDatabase.GetAssetPath(r.sharedMaterial),Is.EqualTo(Folder+"UserChest.mat"));
        }
        [Test]public void OriginalPbrMapsUseExistingUrpShaderAndNoReadableTextureCopies()
        {
            var material=AssetDatabase.LoadAssetAtPath<Material>(Folder+"UserChest.mat");Assert.That(material.shader.name,Is.EqualTo("Universal Render Pipeline/Lit"));
            foreach(var property in new[]{"_BaseMap","_BumpMap","_MetallicGlossMap"})
            {
                var texture=(Texture2D)material.GetTexture(property);Assert.That(texture,Is.Not.Null);Assert.That(texture.width,Is.EqualTo(4096));
                Assert.That(((TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(texture))).isReadable,Is.False);
            }
            Assert.That(((TextureImporter)AssetImporter.GetAtPath(Folder+"Normal.png")).textureType,Is.EqualTo(TextureImporterType.NormalMap));
            Assert.That(((TextureImporter)AssetImporter.GetAtPath(Folder+"MetalSmoothness.png")).sRGBTexture,Is.False);
        }
    }
}
#endif
