#if UNITY_EDITOR
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
namespace Edrath.Phase6.Tests
{
    public sealed class ContextualModelAssetTests
    {
        [TestCase("Workbench")][TestCase("Blacksmith")][TestCase("Merchant")][TestCase("Mineral")][TestCase("Plant")][TestCase("Quest")]
        public void WrapperHasSingleGroundedModelWithUrpPbrAndSeparateCollider(string kind)
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Resources/InventoryProps/"+kind+".prefab");Assert.That(prefab.transform.localScale,Is.EqualTo(Vector3.one));
            Assert.That(prefab.transform.Cast<Transform>().Count(t=>t.name=="Model"),Is.EqualTo(1));var model=prefab.transform.Find("Model");var renderers=model.GetComponentsInChildren<Renderer>();Assert.That(renderers.Length,Is.GreaterThan(0));
            var b=renderers[0].bounds;foreach(var r in renderers){b.Encapsulate(r.bounds);Assert.That(r.sharedMaterial.shader.name,Is.EqualTo("Universal Render Pipeline/Lit"));foreach(string key in new[]{"_BaseMap","_BumpMap","_MetallicGlossMap"})Assert.That(r.sharedMaterial.GetTexture(key),Is.Not.Null);}
            Assert.That(b.min.y,Is.InRange(-.01f,.01f));Assert.That(b.size.y,Is.InRange(.5f,2.1f));Assert.That(prefab.GetComponent<BoxCollider>(),Is.Not.Null);Assert.That(model.GetComponentsInChildren<Collider>(),Is.Empty);
            foreach(var f in model.GetComponentsInChildren<MeshFilter>()){Assert.That(f.sharedMesh.isReadable,Is.False);Assert.That(f.sharedMesh.HasVertexAttribute(VertexAttribute.Normal));Assert.That(f.sharedMesh.HasVertexAttribute(VertexAttribute.TexCoord0));}
            var view=prefab.GetComponent<InventoryPropView>();if(kind=="Plant"||kind=="Mineral"){Assert.That(prefab.GetComponent<BoxCollider>().isTrigger);Assert.That(view.Gatherable,Is.EqualTo(model.gameObject));}
        }
    }
}
#endif
