using System.IO;
using System.Linq;
using System.Security.Cryptography;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
namespace Edrath.Enemies.Tests
{
    public class CombatFxContractTests
    {
        [Test]public void OnlyTwentyHumanApprovedImmutableVariantsAreShipped()
        {
            var library=Resources.Load<CombatFxLibrary>("CombatFxApproved");Assert.NotNull(library);library.Validate();Assert.AreEqual(20,library.Entries.Select(e=>e.Id).Distinct().Count());
            Assert.True(File.Exists(library.ApprovalEvidence));
            foreach(var e in library.Entries)
            {
                string path=AssetDatabase.GetAssetPath(e.Prefab);StringAssert.StartsWith("Assets/CartoonFXGallery/Variants/",path);
                using(var sha=SHA256.Create())Assert.AreEqual(e.PrefabSha256,System.BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-","").ToLowerInvariant(),e.Title);
            }
            foreach(var discarded in new[]{"2b987d41506d172419fa18578f6ac380","c4f829cb7dd4b864caf8832ec5b1ee55","87ee7299dd44ed747af24dbb91bcd33b","463cf9f7af4680240898f6aeba3fe3e6"})Assert.IsNull(library.Find(discarded));
        }
        [Test]public void ApprovedHierarchyRetainsBudgetsAndDisablesVendorShakeLifecycle()
        {
            foreach(var e in Resources.Load<CombatFxLibrary>("CombatFxApproved").Entries)
            {
                int cap=0;
                foreach(var p in e.Prefab.GetComponentsInChildren<ParticleSystem>(true))
                {
                    Assert.LessOrEqual(p.main.maxParticles,40,e.Title);Assert.IsFalse(p.main.useUnscaledTime);if(p.emission.enabled)cap+=p.main.maxParticles;
                    var bursts=new ParticleSystem.Burst[p.emission.burstCount];p.emission.GetBursts(bursts);foreach(var b in bursts)Assert.LessOrEqual(b.count.constantMax,12,e.Title);
                }
                Assert.LessOrEqual(cap,256,e.Title);
                foreach(var b in e.Prefab.GetComponentsInChildren<MonoBehaviour>(true))if(b!=null&&b.GetType().FullName=="CartoonFX.CFXR_Effect")Assert.IsFalse(b.enabled);
            }
        }
    }
}
