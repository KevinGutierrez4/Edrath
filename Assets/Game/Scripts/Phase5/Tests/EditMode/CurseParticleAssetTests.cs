#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Edrath.Enemies;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;
namespace Edrath.Phase5.Tests
{
    public sealed class CurseParticleAssetTests
    {
        static CurseParticleLibrary Own=>Resources.Load<CurseParticleLibrary>("Phase5CurseParticles");
        static CombatFxLibrary Approved=>Resources.Load<CombatFxLibrary>("CombatFxApproved");
        [TestCase(0,50)][TestCase(1,16)][TestCase(2,8)]
        public void OwnPrefabHasPinnedBytesFiniteBurstsAndBoundedReservation(int index,int expectedReservation)
        {
            Own.Validate();var entry=Own.Entries[index];string path=AssetDatabase.GetAssetPath(entry.Prefab);
            StringAssert.StartsWith("Assets/Game/VFX/Phase5Curse/",path);
            using(var sha=SHA256.Create())Assert.AreEqual(entry.PrefabSha256,BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-","").ToLowerInvariant());
            var systems=entry.Prefab.GetComponentsInChildren<ParticleSystem>(true);Assert.AreEqual(expectedReservation,systems.Sum(p=>p.main.maxParticles));
            foreach(var p in systems)
            {
                Assert.False(p.main.loop);Assert.False(p.main.playOnAwake);Assert.False(p.main.useUnscaledTime);Assert.LessOrEqual(p.main.startLifetime.constantMax,1.2f);Assert.AreEqual(0,p.emission.rateOverTime.constantMax);Assert.AreEqual(0,p.emission.rateOverDistance.constantMax);Assert.AreEqual(1,p.emission.burstCount);
                var burst=p.emission.GetBurst(0);Assert.Less(burst.time,entry.EmissionSeconds);Assert.LessOrEqual(burst.count.constantMax,p.main.maxParticles);
                var renderer=p.GetComponent<ParticleSystemRenderer>();StringAssert.StartsWith("Assets/Game/VFX/Phase5Curse/",AssetDatabase.GetAssetPath(renderer.sharedMaterial));Assert.AreEqual("Universal Render Pipeline/Particles/Unlit",renderer.sharedMaterial.shader.name);Assert.AreEqual(3000,renderer.sharedMaterial.renderQueue);
                var texture=renderer.sharedMaterial.GetTexture("_BaseMap");Assert.NotNull(texture);Assert.AreEqual(FilterMode.Point,texture.filterMode);
            }
            Assert.IsEmpty(entry.Prefab.GetComponentsInChildren<Light>(true));Assert.IsEmpty(entry.Prefab.GetComponentsInChildren<Collider>(true));
            var behaviours=entry.Prefab.GetComponentsInChildren<MonoBehaviour>(true);
            if(index==0){Assert.AreEqual(1,behaviours.Length);Assert.IsInstanceOf<CurseBodySilhouette>(behaviours[0]);Assert.IsEmpty(entry.Prefab.GetComponentsInChildren<SpriteRenderer>(true),"C1 has separate particles with no body fill or outline");}
            else Assert.IsEmpty(behaviours);
        }
        [Test]public void OwnIdsAreDisjointAndCompositionsDifferBeyondColor()
        {
            Own.Validate();Approved.Validate();Assert.AreEqual(20,Approved.Entries.Length);Assert.AreEqual(3,Own.Entries.Length);
            foreach(var e in Own.Entries)Assert.IsNull(Approved.Find(e.Id));
            var activation=Own.Entries[0].Prefab.GetComponentsInChildren<ParticleSystem>();var expiry=Own.Entries[1].Prefab.GetComponentsInChildren<ParticleSystem>();var mitigation=Own.Entries[2].Prefab.GetComponentsInChildren<ParticleSystem>();
            Assert.AreEqual(1,activation.Length);Assert.NotNull(Own.Entries[0].Prefab.GetComponent<CurseBodySilhouette>());Assert.True(expiry.Any(p=>p.main.gravityModifier.constant>0));Assert.AreEqual(2,mitigation.Length);Assert.AreNotEqual(activation.Sum(p=>p.main.maxParticles),expiry.Sum(p=>p.main.maxParticles));
        }
        [Test]public void C1UsesFilledRoundMotesWithoutStretchingOrBodyOverlays()
        {
            var prefab=Own.Entries[0].Prefab;var p=prefab.GetComponentInChildren<ParticleSystem>();
            Assert.False(p.main.startSize3D,"Equal particle width and height");
            Assert.AreEqual(ParticleSystemRenderMode.Billboard,p.GetComponent<ParticleSystemRenderer>().renderMode);
            Assert.IsEmpty(prefab.GetComponentsInChildren<SpriteRenderer>(true));
            var texture=p.GetComponent<ParticleSystemRenderer>().sharedMaterial.GetTexture("_BaseMap");
            var decoded=new Texture2D(2,2);
            try
            {
                Assert.True(decoded.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(texture))));
                int minX=decoded.width,minY=decoded.height,maxX=0,maxY=0;
                for(int y=0;y<decoded.height;y++)for(int x=0;x<decoded.width;x++)if(decoded.GetPixel(x,y).a>.1f)
                {minX=Math.Min(minX,x);minY=Math.Min(minY,y);maxX=Math.Max(maxX,x);maxY=Math.Max(maxY,y);}
                Assert.Greater(maxX,minX);Assert.AreEqual(maxX-minX,maxY-minY,"Round alpha footprint instead of an elongated line");
                Assert.Greater(decoded.GetPixel(decoded.width/2,decoded.height/2).a,.9f,"Filled centre instead of a ring");
                Assert.AreEqual(0,decoded.GetPixel(0,0).a);
            }
            finally{Object.DestroyImmediate(decoded);}
        }
        [Test]public void RegisteringOwnCollectionIsIdempotentAndCannotReplaceApprovedIds()
        {
            var go=new GameObject("own-pool-validation");string before=EditorJsonUtility.ToJson(Approved);
            try
            {
                var pool=go.AddComponent<CombatFxPool>();pool.ConfigurePresentation(Approved,Own.Entries);Assert.AreEqual(3,pool.Created);pool.RegisterPresentationEntries(Own.Entries);Assert.AreEqual(3,pool.Created);
                Assert.Throws<ArgumentException>(()=>pool.RegisterPresentationEntries(new[]{Approved.Entries[0]}));Assert.AreEqual(3,pool.Created);Assert.AreEqual(before,EditorJsonUtility.ToJson(Approved));Assert.AreEqual(256,pool.Limit);
            }
            finally{Object.DestroyImmediate(go);}
        }
        [Test]public void LegacyPlayStillRejectsNullIdWithoutThrowing()
        {
            var go=new GameObject("null-id-compatibility");float scale=Time.timeScale;Time.timeScale=1;
            try{var pool=go.AddComponent<CombatFxPool>();pool.ConfigurePresentation(Approved,Own.Entries);Assert.DoesNotThrow(()=>Assert.False(pool.Play(null,Vector3.zero)));Assert.AreEqual(0,pool.Active);}
            finally{Time.timeScale=scale;Object.DestroyImmediate(go);}
        }
    }
}
#endif
