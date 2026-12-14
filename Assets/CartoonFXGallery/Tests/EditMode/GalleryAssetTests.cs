using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Edrath.CartoonFXGallery.Editor;

namespace Edrath.CartoonFXGallery.Tests
{
    public sealed class GalleryAssetTests
    {
        CartoonFXCatalogue Catalogue=>AssetDatabase.LoadAssetAtPath<CartoonFXCatalogue>(CartoonFXGalleryTasks.CataloguePath);
        [Test] public void CompleteCatalogueAndIndependentCandidates()
        {
            Assert.NotNull(Catalogue);Assert.AreEqual(65,Catalogue.entries.Length);Assert.AreEqual(24,Catalogue.entries.Count(e=>e.selected));
            foreach(var e in Catalogue.entries){Assert.NotNull(e.original);Assert.IsNotEmpty(e.category);Assert.IsNotEmpty(e.reason);Assert.AreEqual(e.selected,e.adaptation!=null);if(e.selected)StringAssert.StartsWith("Assets/CartoonFXGallery/Variants/",AssetDatabase.GetAssetPath(e.adaptation));}
            foreach(string use in new[]{"Hacha","Estoque","Bastón","Arco","Custodio","Veneno","Parada","Bloqueo","Muerte"})Assert.IsTrue(Catalogue.entries.Any(e=>e.selected&&e.use.Contains(use)),use);
        }
        [Test] public void CandidateBudgetsAndVendorLifecycleIsolated()
        {
            foreach(var e in Catalogue.entries.Where(e=>e.selected))
            {
                foreach(var p in e.adaptation.GetComponentsInChildren<ParticleSystem>(true)){Assert.LessOrEqual(p.main.maxParticles,40,e.title);Assert.IsFalse(p.main.useUnscaledTime);Assert.AreEqual(ParticleSystemStopAction.None,p.main.stopAction);if(p.main.startLifetime.mode==ParticleSystemCurveMode.Constant)Assert.LessOrEqual(p.main.startLifetime.constant,e.duration*.9f+.001f,e.title);}
                foreach(var b in e.adaptation.GetComponentsInChildren<MonoBehaviour>(true))if(b.GetType().FullName=="CartoonFX.CFXR_Effect")Assert.IsFalse(b.enabled);
                foreach(var l in e.adaptation.GetComponentsInChildren<Light>(true))Assert.IsFalse(l.enabled);
            }
        }
        [Test] public void RuntimePreviewDoesNotMutateSourceAndRestartsDeterministically()
        {
            var e=Catalogue.entries.First(e=>e.sourcePath.Contains("Hit D 3D"));string before=EditorJsonUtility.ToJson(e.original,true);var parent=new GameObject("Test preview parent");
            try
            {
                using(var fx=new GalleryEffectInstance(e.original,parent.transform,Vector3.zero,1))
                {
                    fx.Seek(.2f,1);int first=fx.ParticleCount;Assert.Greater(first,0);fx.Seek(.2f,1);Assert.AreEqual(first,fx.ParticleCount);
                    var time=fx.Time;fx.Step(0,1);Assert.AreEqual(time,fx.Time);fx.Restart();Assert.AreEqual(0,fx.Time);
                }
                Assert.AreEqual(0,parent.transform.childCount);Assert.AreEqual(before,EditorJsonUtility.ToJson(e.original,true));
            }
            finally{Object.DestroyImmediate(parent);}
        }
        [Test] public void GallerySceneDoesNotDependOnGameplayScenesOrPrefabs()
        {
            var dependencies=AssetDatabase.GetDependencies(CartoonFXGalleryTasks.ScenePath,true);
            Assert.IsFalse(dependencies.Any(p=>p.EndsWith("Phase4CombatDemo.unity")));
            Assert.IsFalse(dependencies.Any(p=>p.EndsWith("EnemyBrain.cs")||p.EndsWith("ArenaDirector.cs")||p.EndsWith("PlayerOrbitControl.cs")));
            foreach(var e in Catalogue.entries.Where(e=>e.selected))foreach(var renderer in e.adaptation.GetComponentsInChildren<Renderer>(true))for(int slot=0;slot<renderer.sharedMaterials.Length;slot++)
            {
                var m=renderer.sharedMaterials[slot];
                if(m==null)
                {
                    // Null trail slots are valid when trails are disabled. Souls Escape also uses
                    // invisible zero-size carriers with only its separate trail material populated.
                    var p=renderer.GetComponent<ParticleSystem>();Assert.IsNotNull(p,e.title);
                    bool unused=!renderer.enabled||(slot==1&&!p.trails.enabled)||(slot==0&&p.main.startSize.mode==ParticleSystemCurveMode.Constant&&p.main.startSize.constant==0);
                    Assert.IsTrue(unused,e.title+" / "+renderer.name+" slot "+slot);continue;
                }
                Assert.NotNull(m.shader);Assert.IsTrue(m.shader.isSupported,m.name);Assert.IsFalse(ShaderUtil.ShaderHasError(m.shader),m.shader.name);
            }
        }
        [Test] public void ArtisticDecisionsRetainAllReferencesAndAreNotHumanApproval()
        {
            var reviewed=Catalogue.entries.Where(e=>e.selected).ToArray();Assert.AreEqual(24,reviewed.Length);
            Assert.AreEqual(6,reviewed.Count(e=>e.decision=="CONSERVAR"));Assert.AreEqual(14,reviewed.Count(e=>e.decision=="AJUSTAR"));Assert.AreEqual(4,reviewed.Count(e=>e.decision=="DESCARTAR"));Assert.AreEqual(20,reviewed.Count(e=>e.recommended));
            Assert.AreEqual("PENDIENTE",Catalogue.humanArtisticApproval);
            foreach(var e in reviewed){Assert.IsNotEmpty(e.artisticReason);Assert.IsNotEmpty(e.changes);Assert.IsNotEmpty(e.weapon);Assert.AreEqual(e.decision!="DESCARTAR",e.recommended);Assert.NotNull(e.original);Assert.NotNull(e.adaptation);}
        }
        [Test] public void ParryAndArrowHaveTheirOwnContactShapes()
        {
            var parry=Catalogue.entries.Single(e=>e.title.StartsWith("Parada"));
            var systems=parry.adaptation.GetComponentsInChildren<ParticleSystem>(true);
            Assert.IsFalse(systems.Where(p=>p.name.StartsWith("Arcs")).Any(p=>p.emission.enabled));
            foreach(var p in systems.Where(p=>p.emission.enabled)){Assert.IsTrue(p.name.StartsWith("Sparks"));StringAssert.Contains("stretch trait",p.GetComponent<ParticleSystemRenderer>().sharedMaterial.GetTexture("_MainTex").name);}
            var arrow=Catalogue.entries.Single(e=>e.title=="Arco · impacto de flecha");Assert.IsFalse(arrow.adaptation.GetComponentsInChildren<ParticleSystem>(true).Single(p=>p.name=="Ring").emission.enabled);
            foreach(var e in Catalogue.entries.Where(e=>e.selected))foreach(var p in e.adaptation.GetComponentsInChildren<ParticleSystem>(true)){var bursts=new ParticleSystem.Burst[p.emission.burstCount];p.emission.GetBursts(bursts);foreach(var burst in bursts)Assert.LessOrEqual(burst.count.constantMax,12,e.title);}
        }
    }
}
