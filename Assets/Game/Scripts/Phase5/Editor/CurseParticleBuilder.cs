using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Edrath.Enemies;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace Edrath.Phase5.Editor
{
    // Reproducible, project-authored masks and finite Shuriken compositions.
    // A revision writes fresh art paths; it never edits Cartoon FX or its approved library.
    public static class CurseParticleBuilder
    {
        const string Evidence="Docs/VFX/Evidence/C1C2Custom-20261115-01";
        const string LibraryPath="Assets/Game/Resources/Phase5CurseParticles.asset";
        static readonly Color Violet=new Color(.50f,.23f,.62f),Edge=new Color(.80f,.48f,.82f),Ash=new Color(.43f,.34f,.50f);
        [Serializable]sealed class Receipt{public string revision,shader,artStatus;public List<AssetInfo> assets=new List<AssetInfo>();public List<Profile> profiles=new List<Profile>();}
        [Serializable]sealed class AssetInfo{public string path,sha256,guid;public long bytes;}
        [Serializable]sealed class Profile{public string id,path;public int systems,reservation;public float emissionSeconds;}
        static string Hash(string path){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-","").ToLowerInvariant();}
        public static void Windows()
        {
            AuditSavedAssets();MandateDemoBuilder.Windows();
        }
        static void AuditSavedAssets()
        {
            var args=Environment.GetCommandLineArgs();int at=Array.IndexOf(args,"-edrath-build-id");string build=at>=0&&at+1<args.Length?args[at+1]:"unknown";
            string output=Evidence+"/saved-assets-"+build+".json";
            if(File.Exists(output))throw new IOException("Preserve earlier saved-asset audit.");
            var library=AssetDatabase.LoadAssetAtPath<CurseParticleLibrary>(LibraryPath);if(library==null)throw new InvalidOperationException("Own particle library missing.");library.Validate();
            var receipt=new Receipt{revision="saved-"+AssetDatabase.GetAssetPath(library.Entries[0].Prefab).Split('/').Reverse().Skip(1).First(),shader="Universal Render Pipeline/Particles/Unlit",artStatus=library.ArtStatus};
            foreach(var entry in library.Entries)
            {
                string path=AssetDatabase.GetAssetPath(entry.Prefab);var systems=entry.Prefab.GetComponentsInChildren<ParticleSystem>(true);
                if(Hash(path)!=entry.PrefabSha256)throw new InvalidOperationException("Own prefab hash drift: "+path);
                receipt.profiles.Add(new Profile{id=entry.Id,path=path,systems=systems.Length,reservation=systems.Sum(p=>p.main.maxParticles),emissionSeconds=entry.EmissionSeconds});
            }
            foreach(var path in AssetDatabase.GetDependencies(LibraryPath,true).Where(p=>p==LibraryPath||p.StartsWith("Assets/Game/VFX/Phase5Curse/",StringComparison.Ordinal)))
                foreach(var file in new[]{path,path+".meta"})if(File.Exists(file))receipt.assets.Add(new AssetInfo{path=file,sha256=Hash(file),guid=AssetDatabase.AssetPathToGUID(path),bytes=new FileInfo(file).Length});
            File.WriteAllText(output,JsonUtility.ToJson(receipt,true));
        }
        static AnimationCurve Curve(params float[] pairs)
        {var keys=new Keyframe[pairs.Length/2];for(int i=0;i<keys.Length;i++)keys[i]=new Keyframe(pairs[i*2],pairs[i*2+1]);return new AnimationCurve(keys);}
        public static void Author()
        {
            if(EditorUtility.scriptCompilationFailed)throw new InvalidOperationException("Compilation must succeed.");
            var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"-edrath-curse-revision");string revision=i>=0&&i+1<args.Length?args[i+1]:"r01";
            if(!System.Text.RegularExpressions.Regex.IsMatch(revision,"^r[0-9]{2}$"))throw new ArgumentException("Safe revision required.");
            string folder="Assets/Game/VFX/Phase5Curse/"+revision;
            if(Directory.Exists(folder))throw new IOException("Keep previous art revisions.");
            var shader=Shader.Find("Universal Render Pipeline/Particles/Unlit");if(shader==null)throw new InvalidOperationException("Existing URP particle shader required; do not create another.");
            Directory.CreateDirectory(folder);Directory.CreateDirectory(Evidence);AssetDatabase.Refresh();
            var receipt=new Receipt{revision=revision,shader=shader.name,artStatus="Candidate - human review pending"};
            var shard=Mask(folder,"Splinter",0);var arc=Mask(folder,"BrokenBand",1);var dust=Mask(folder,"AshGrain",2);
            var shardMat=Material(folder,"Splinter",shard,shader);var arcMat=Material(folder,"BrokenBand",arc,shader);var dustMat=Material(folder,"AshGrain",dust,shader);
            var entries=new List<CombatFxLibrary.Entry>();
            foreach(int kind in new[]{0,1,2})
            {
                string title=kind==0?"C1_WakingBond":kind==1?"C2A_UnravellingResidue":"C2B_PartialRelease";
                var root=new GameObject(title);
                try
                {
                    if(kind==0)
                    {
                        var band=Layer(root,"01_WakingBands",2,arcMat,.52f,.76f,.82f,0,0,Edge,true);
                        Size(band,0,.28f,.18f,1,.58f,.86f,1,0);
                        var rays=Layer(root,"02_ExpandingSplinters",12,shardMat,.48f,.66f,.14f,.9f,0,Violet,false);
                        Sphere(rays,.22f,new Vector3(1,.38f,1));Slow(rays,1,.12f);Lift(rays,.12f);
                        var bond=Layer(root,"03_ReturningMotes",6,dustMat,.70f,.92f,.10f,-.24f,.12f,Edge,false);
                        Sphere(bond,.34f,new Vector3(1,.65f,1));Lift(bond,.08f);Size(bond,0,.25f,.25f,1,.72f,.70f,1,0);
                    }
                    else if(kind==1)
                    {
                        var band=Layer(root,"01_CollapsingResidue",1,arcMat,.65f,.80f,.86f,0,0,Ash,true);
                        Size(band,0,1,.25f,.88f,.70f,.40f,1,.05f);
                        var crumbs=Layer(root,"02_FallingGrains",12,shardMat,.54f,.78f,.11f,.18f,0,Ash,false);
                        crumbs.transform.localPosition=Vector3.up*.12f;Sphere(crumbs,.30f,new Vector3(1,.25f,1));var main=crumbs.main;main.gravityModifier=.08f;
                        Size(crumbs,0,1,.35f,.72f,1,0);
                        var residue=Layer(root,"03_DissolvingPatches",3,dustMat,.64f,.86f,.30f,.06f,.06f,Violet,false);
                        Sphere(residue,.22f,new Vector3(1,.20f,1));Size(residue,0,.85f,.25f,1,1,.05f);
                    }
                    else
                    {
                        var knot=Layer(root,"01_RetainedSegments",2,arcMat,.64f,.86f,.62f,0,0,Violet,true);
                        Size(knot,0,.95f,.35f,.62f,.72f,.62f,1,.12f);
                        var shed=Layer(root,"02_PartialShedding",6,shardMat,.48f,.66f,.12f,.40f,.08f,Edge,false);
                        Sphere(shed,.17f,new Vector3(1,.35f,1));Slow(shed,1,.25f);Lift(shed,.14f);Size(shed,0,.65f,.20f,1,1,0);
                    }
                    string path=folder+"/"+title+".prefab";var saved=PrefabUtility.SaveAsPrefabAsset(root,path);
                    entries.Add(new CombatFxLibrary.Entry{Id=kind==0?CurseParticleLibrary.ActivationId:kind==1?CurseParticleLibrary.ExpiryId:CurseParticleLibrary.MitigationId,Title=title,Prefab=saved,EmissionSeconds=kind==0?.32f:kind==1?.20f:.28f});
                }
                finally{Object.DestroyImmediate(root);}
            }
            AssetDatabase.SaveAssets();AssetDatabase.ForceReserializeAssets(entries.Select(e=>AssetDatabase.GetAssetPath(e.Prefab)));
            foreach(var entry in entries)
            {
                string path=AssetDatabase.GetAssetPath(entry.Prefab);entry.PrefabSha256=Hash(path);var systems=entry.Prefab.GetComponentsInChildren<ParticleSystem>(true);
                receipt.profiles.Add(new Profile{id=entry.Id,path=path,systems=systems.Length,reservation=systems.Sum(p=>p.main.maxParticles),emissionSeconds=entry.EmissionSeconds});
            }
            var library=AssetDatabase.LoadAssetAtPath<CurseParticleLibrary>(LibraryPath);
            if(library==null){library=ScriptableObject.CreateInstance<CurseParticleLibrary>();AssetDatabase.CreateAsset(library,LibraryPath);}
            else File.Copy(LibraryPath,Evidence+"/library-before-"+revision+".asset.txt",false);
            library.Entries=entries.ToArray();library.Validate();EditorUtility.SetDirty(library);AssetDatabase.SaveAssets();
            foreach(string path in Directory.GetFiles(folder,"*",SearchOption.AllDirectories).Concat(new[]{LibraryPath,LibraryPath+".meta"}))
                receipt.assets.Add(new AssetInfo{path=path.Replace('\\','/'),sha256=Hash(path),guid=AssetDatabase.AssetPathToGUID(path),bytes=new FileInfo(path).Length});
            File.WriteAllText(Evidence+"/assets-"+revision+".json",JsonUtility.ToJson(receipt,true));Debug.Log("[CURSE-ART] Three original particle candidates authored: "+revision);
        }
        static Texture2D Mask(string folder,string name,int kind)
        {
            const int n=64;var texture=new Texture2D(n,n,TextureFormat.RGBA32,false);texture.filterMode=FilterMode.Point;var pixels=new Color32[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++)
            {
                float u=(x+.5f)/n*2-1,v=(y+.5f)/n*2-1,r=Mathf.Sqrt(u*u+v*v),angle=Mathf.Atan2(v,u);bool inside;
                if(kind==0)inside=Mathf.Abs(u)*2.5f+Mathf.Abs(v)<.84f&&Mathf.Abs(u)<.27f&&!(u<-.04f&&v>.18f);
                else if(kind==1){float sector=Mathf.Repeat(angle/(Mathf.PI*2)+1,1)*12;inside=r>.61f&&r<.83f&&sector%4<2.65f&&!(r>.73f&&sector%1>.72f);}
                else {int gx=x/5,gy=y/5;uint h=(uint)(gx*73856093^gy*19349663);inside=r<.85f&&(h%7)<4&&x%5!=0&&y%5!=0;}
                byte a=inside?(byte)(kind==2?180:255):(byte)0;pixels[y*n+x]=new Color32(255,255,255,a);
            }
            texture.SetPixels32(pixels);texture.Apply();string path=folder+"/"+name+".png";File.WriteAllBytes(path,texture.EncodeToPNG());Object.DestroyImmediate(texture);AssetDatabase.ImportAsset(path);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Default;importer.alphaSource=TextureImporterAlphaSource.FromInput;importer.alphaIsTransparency=true;importer.sRGBTexture=true;importer.filterMode=FilterMode.Point;importer.wrapMode=TextureWrapMode.Clamp;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=64;importer.anisoLevel=0;importer.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        static Material Material(string folder,string name,Texture texture,Shader shader)
        {
            var material=new Material(shader){name="Curse_"+name,renderQueue=3000};material.SetTexture("_BaseMap",texture);material.SetColor("_BaseColor",Color.white);material.SetFloat("_Surface",1);material.SetFloat("_Blend",0);material.SetFloat("_Cull",0);material.SetFloat("_ZWrite",0);material.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);material.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);material.SetFloat("_SrcBlendAlpha",(float)BlendMode.One);material.SetFloat("_DstBlendAlpha",(float)BlendMode.OneMinusSrcAlpha);material.SetFloat("_ColorMode",0);material.SetFloat("_FlipbookBlending",0);material.SetFloat("_SoftParticlesEnabled",0);material.SetFloat("_CameraFadingEnabled",0);material.SetFloat("_DistortionEnabled",0);material.SetFloat("_AlphaClip",0);material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");material.SetOverrideTag("RenderType","Transparent");material.SetShaderPassEnabled("ShadowCaster",false);AssetDatabase.CreateAsset(material,folder+"/"+name+".mat");return material;
        }
        static ParticleSystem Layer(GameObject root,string name,int count,Material material,float minLife,float maxLife,float size,float speed,float delay,Color color,bool horizontal)
        {
            var go=new GameObject(name);go.transform.SetParent(root.transform,false);var p=go.AddComponent<ParticleSystem>();p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=p.main;main.duration=1.4f;main.loop=false;main.playOnAwake=false;main.useUnscaledTime=false;main.simulationSpace=ParticleSystemSimulationSpace.Local;main.scalingMode=ParticleSystemScalingMode.Hierarchy;main.cullingMode=ParticleSystemCullingMode.AlwaysSimulate;main.startLifetime=new ParticleSystem.MinMaxCurve(minLife,maxLife);main.startSpeed=speed;main.startSize=new ParticleSystem.MinMaxCurve(size*.82f,size);main.maxParticles=count;main.startColor=Color.white;main.startRotation=new ParticleSystem.MinMaxCurve(-Mathf.PI,Mathf.PI);
            var emission=p.emission;emission.enabled=true;emission.rateOverTime=0;emission.rateOverDistance=0;emission.SetBursts(new[]{new ParticleSystem.Burst(delay,(short)count)});var shape=p.shape;shape.enabled=false;
            var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(color*.75f,0),new GradientColorKey(color,.15f),new GradientColorKey(color*.65f,1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(.85f,.10f),new GradientAlphaKey(.75f,.48f),new GradientAlphaKey(0,1)});var colors=p.colorOverLifetime;colors.enabled=true;colors.color=gradient;Size(p,0,.45f,.18f,1,.65f,.72f,1,0);
            var renderer=p.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=material;renderer.renderMode=horizontal?ParticleSystemRenderMode.HorizontalBillboard:ParticleSystemRenderMode.Billboard;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;renderer.lightProbeUsage=LightProbeUsage.Off;renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;renderer.sortingFudge=0;renderer.SetActiveVertexStreams(new List<ParticleSystemVertexStream>{ParticleSystemVertexStream.Position,ParticleSystemVertexStream.Color,ParticleSystemVertexStream.UV});return p;
        }
        static void Sphere(ParticleSystem p,float radius,Vector3 scale){var shape=p.shape;shape.enabled=true;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=radius;shape.radiusThickness=.15f;shape.scale=scale;}
        static void Size(ParticleSystem p,params float[] pairs){var size=p.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,Curve(pairs));}
        static void Slow(ParticleSystem p,float begin,float end){var speed=p.velocityOverLifetime;speed.enabled=true;speed.speedModifier=new ParticleSystem.MinMaxCurve(1,Curve(0,begin,1,end));}
        static void Lift(ParticleSystem p,float amount){var speed=p.velocityOverLifetime;speed.enabled=true;speed.space=ParticleSystemSimulationSpace.Local;speed.y=amount;}
    }
}
