using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Edrath.Enemies;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;
namespace Edrath.Phase5.Editor
{
    public static class CurseBodyBuilder
    {
        public static void Windows()=>MandateDemoBuilder.Windows();
        public static void AuthorParticles()
        {
            const string folder="Assets/Game/VFX/Phase5Curse/r05";
            if(Directory.Exists(folder))throw new IOException("Preserve existing particle candidates.");
            Directory.CreateDirectory(folder);AssetDatabase.Refresh();
            // Filled round pixel mote: equal width/height, no streak or hollow ring.
            string texturePath=folder+"/BodyMote.png";
            var texture=new Texture2D(16,16,TextureFormat.RGBA32,false);var pixels=new Color32[256];
            for(int y=0;y<16;y++)for(int x=0;x<16;x++)
            {
                float radius=Vector2.Distance(new Vector2(x,y),new Vector2(7.5f,7.5f));
                if(radius<=4)pixels[y*16+x]=new Color32(255,255,255,(byte)(radius<2.5f?255:150));
            }
            texture.SetPixels32(pixels);texture.Apply();File.WriteAllBytes(texturePath,texture.EncodeToPNG());Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(texturePath);
            var importer=(TextureImporter)AssetImporter.GetAtPath(texturePath);
            importer.filterMode=FilterMode.Point;importer.wrapMode=TextureWrapMode.Clamp;importer.mipmapEnabled=false;
            importer.textureCompression=TextureImporterCompression.Uncompressed;importer.alphaIsTransparency=true;importer.SaveAndReimport();
            var material=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/VFX/Phase5Curse/r02/AshGrain.mat")){name="CurseBodyMote"};
            var ember=AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);material.SetTexture("_BaseMap",ember);
            if(material.HasProperty("_MainTex"))material.SetTexture("_MainTex",ember);
            AssetDatabase.CreateAsset(material,folder+"/BodyMote.mat");
            var root=new GameObject("C1_BodyMotes50");
            try
            {
                var body=root.AddComponent<CurseBodySilhouette>();
                var go=new GameObject("FloatingRoundMotes");go.transform.SetParent(root.transform,false);
                var p=go.AddComponent<ParticleSystem>();p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                var main=p.main;main.duration=1.2f;main.loop=false;main.playOnAwake=false;main.useUnscaledTime=false;
                main.simulationSpace=ParticleSystemSimulationSpace.World;main.maxParticles=50;
                main.startLifetime=new ParticleSystem.MinMaxCurve(.8f,1.15f);main.startSpeed=0;
                main.startSize3D=false;main.startSize=new ParticleSystem.MinMaxCurve(.065f,.11f);
                main.startRotation=new ParticleSystem.MinMaxCurve(-3.14f,3.14f);
                main.startColor=new ParticleSystem.MinMaxGradient(new Color(.70f,.22f,1,1),new Color(.95f,.50f,1,.95f));
                var emission=p.emission;emission.rateOverTime=0;emission.SetBursts(new[]{new ParticleSystem.Burst(0,50)});
                var shape=p.shape;shape.enabled=false;
                var color=p.colorOverLifetime;color.enabled=true;var gradient=new Gradient();
                gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(new Color(.72f,.4f,.9f),1)},
                    new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.12f),new GradientAlphaKey(.8f,.6f),new GradientAlphaKey(0,1)});
                color.color=gradient;
                var size=p.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,.4f),new Keyframe(.2f,1),new Keyframe(1,.15f)));
                var renderer=p.GetComponent<ParticleSystemRenderer>();renderer.renderMode=ParticleSystemRenderMode.Billboard;
                renderer.sharedMaterial=material;
                renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;body.Motes=p;
                string path=folder+"/C1_BodyMotes50.prefab";var prefab=PrefabUtility.SaveAsPrefabAsset(root,path);AssetDatabase.SaveAssets();
                var bank=Resources.Load<CurseParticleLibrary>("Phase5CurseParticles");
                var prior=bank.Entries.Single(e=>e.Id==CurseParticleLibrary.ActivationId);
                using(var sha=SHA256.Create())bank.Entries[Array.IndexOf(bank.Entries,prior)]=new CombatFxLibrary.Entry{Id=prior.Id,Title="C1_BodyMotes50",Prefab=prefab,EmissionSeconds=.2f,PrefabSha256=BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-","").ToLowerInvariant()};
                EditorUtility.SetDirty(bank);bank.Validate();AssetDatabase.SaveAssets();
                Debug.Log("[CURSE-PARTICLES] Fifty round floating motes. No stretched cards or SpriteRenderer overlays. C2 unchanged.");
            }
            finally{Object.DestroyImmediate(root);}
        }
        public static void Author()
        {
            const string folder="Assets/Game/VFX/Phase5Curse/r03";if(Directory.Exists(folder))throw new IOException("Keep previous body candidate.");Directory.CreateDirectory(folder);AssetDatabase.Refresh();
            var shader=Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");if(shader==null)throw new InvalidOperationException("Existing sprite shader required.");
            var material=new Material(shader){name="CurseBodyVeil"};AssetDatabase.CreateAsset(material,folder+"/BodyVeil.mat");
            var root=new GameObject("C1_BodySilhouette");
            try
            {
                var body=root.AddComponent<CurseBodySilhouette>();
                body.Veil=Overlay(root,"BodyVeil",material);body.Rim=Overlay(root,"BodyRim",material);
                var go=new GameObject("BodyMotes");go.transform.SetParent(root.transform,false);var p=go.AddComponent<ParticleSystem>();p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                var main=p.main;main.duration=1.1f;main.loop=false;main.playOnAwake=false;main.useUnscaledTime=false;main.simulationSpace=ParticleSystemSimulationSpace.World;main.maxParticles=20;main.startLifetime=.94f;main.startSpeed=0;main.startSize=new ParticleSystem.MinMaxCurve(.025f,.05f);main.startColor=new Color(.85f,.35f,1,.85f);
                var emission=p.emission;emission.rateOverTime=0;emission.SetBursts(new[]{new ParticleSystem.Burst(0,20)});var shape=p.shape;shape.enabled=false;
                var color=p.colorOverLifetime;color.enabled=true;var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.12f),new GradientAlphaKey(.8f,.6f),new GradientAlphaKey(0,1)});color.color=gradient;
                var renderer=p.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/VFX/Phase5Curse/r02/AshGrain.mat");renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;body.Motes=p;
                string path=folder+"/C1_BodySilhouette.prefab";var prefab=PrefabUtility.SaveAsPrefabAsset(root,path);AssetDatabase.SaveAssets();
                var bank=Resources.Load<CurseParticleLibrary>("Phase5CurseParticles");var prior=bank.Entries.Single(e=>e.Id==CurseParticleLibrary.ActivationId);
                using(var sha=SHA256.Create())bank.Entries[Array.IndexOf(bank.Entries,prior)]=new CombatFxLibrary.Entry{Id=prior.Id,Title="C1_BodySilhouette",Prefab=prefab,EmissionSeconds=.2f,PrefabSha256=BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-","").ToLowerInvariant()};
                EditorUtility.SetDirty(bank);bank.Validate();AssetDatabase.SaveAssets();Debug.Log("[CURSE-BODY] C1 candidate follows composed player silhouette; C2 unchanged.");
            }
            finally{Object.DestroyImmediate(root);}
        }
        static SpriteRenderer Overlay(GameObject root,string label,Material material){var go=new GameObject(label);go.transform.SetParent(root.transform,false);var r=go.AddComponent<SpriteRenderer>();r.sharedMaterial=material;r.enabled=false;return r;}
    }
}
