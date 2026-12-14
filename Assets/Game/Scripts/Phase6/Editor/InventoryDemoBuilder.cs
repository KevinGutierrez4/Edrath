using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Edrath.Core;
using Edrath.Enemies;
using Edrath.Inventory;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace Edrath.Phase6.Editor
{
    public static class InventoryDemoBuilder
    {
        const string FxFolder="Assets/Game/VFX/Phase234";
        [MenuItem("Tools/Edrath/Fase 6/Preparar inventario y VFX")]
        public static void Prepare()
        {
            if(EditorUtility.scriptCompilationFailed)throw new InvalidOperationException("Compilation failed.");
            AuthorEffects();AddHealingArea();AuthorIcons();
            if(!File.Exists("Assets/Game/Resources/InventoryFireProjectile.mat")){var shader=Shader.Find("Universal Render Pipeline/Unlit");if(shader==null)throw new InvalidOperationException("Existing URP unlit shader unavailable.");var fire=new Material(shader){name="InventoryFireProjectile"};fire.SetColor("_BaseColor",new Color(.9f,.24f,.055f));AssetDatabase.CreateAsset(fire,"Assets/Game/Resources/InventoryFireProjectile.mat");}
            if(!File.Exists(PhaseSixScenes.Demo))
            {
                if(!AssetDatabase.CopyAsset(PhaseFourScenes.CombatDemo,PhaseSixScenes.Demo))throw new IOException("Could not copy combat demo.");
                var scene=EditorSceneManager.OpenScene(PhaseSixScenes.Demo,OpenSceneMode.Additive);
                try{var go=new GameObject("InventoryDemoHost");SceneManager.MoveGameObjectToScene(go,scene);go.AddComponent<InventoryDemoHost>();EditorSceneManager.SaveScene(scene);}finally{EditorSceneManager.CloseScene(scene,true);}
            }
            AssetDatabase.SaveAssets();
            var settings=EditorBuildSettings.scenes.ToList();if(settings.All(s=>s.path!=PhaseSixScenes.Demo)){settings.Add(new EditorBuildSettingsScene(PhaseSixScenes.Demo,true));EditorBuildSettings.scenes=settings.ToArray();}
        }
        static void AuthorEffects()
        {
            const string bank="Assets/Game/Resources/Phase234Effects.asset";if(File.Exists(bank))return;
            Directory.CreateDirectory(FxFolder);AssetDatabase.Refresh();
            var texture=new Texture2D(16,16,TextureFormat.RGBA32,false);texture.filterMode=FilterMode.Point;
            for(int y=0;y<16;y++)for(int x=0;x<16;x++){float r=Mathf.Max(Mathf.Abs(x-7.5f),Mathf.Abs(y-7.5f));float a=r<4?1:r<6?.55f:r<7?.18f:0;texture.SetPixel(x,y,new Color(1,1,1,a));}texture.Apply();File.WriteAllBytes(FxFolder+"/PixelMote.png",texture.EncodeToPNG());Object.DestroyImmediate(texture);AssetDatabase.ImportAsset(FxFolder+"/PixelMote.png");
            var imported=(TextureImporter)AssetImporter.GetAtPath(FxFolder+"/PixelMote.png");imported.alphaIsTransparency=true;imported.mipmapEnabled=false;imported.filterMode=FilterMode.Point;imported.SaveAndReimport();
            var shader=Shader.Find("Universal Render Pipeline/Particles/Unlit");if(shader==null)throw new InvalidOperationException("Existing URP particle shader unavailable.");
            var material=new Material(shader){name="Phase234_PixelMote"};material.SetFloat("_Surface",1);material.SetFloat("_Blend",0);material.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.SrcAlpha);material.SetFloat("_DstBlend",(float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);material.SetFloat("_ZWrite",0);material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");material.renderQueue=3000;material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(FxFolder+"/PixelMote.png"));AssetDatabase.CreateAsset(material,FxFolder+"/PixelMote.mat");
            var library=ScriptableObject.CreateInstance<Phase234FxLibrary>();
            string[] ids={Phase234FxLibrary.Dodge,Phase234FxLibrary.Landing,Phase234FxLibrary.Charge,Phase234FxLibrary.Trail,Phase234FxLibrary.Heal,Phase234FxLibrary.Item,Phase234FxLibrary.Scroll};
            string[] names={"P2_DodgeMotes","P2_LandingDust","P3_ChargeMotes","P3_MagicTrail","P4_ConfirmedHealing","P6_ItemUse","P6_ScrollUse"};
            Color[] colors={new Color(.61f,.57f,.48f,.65f),new Color(.54f,.49f,.39f,.65f),new Color(.4f,.47f,.83f,.8f),new Color(.52f,.48f,.85f,.72f),new Color(.37f,.67f,.49f,.8f),new Color(.64f,.71f,.42f,.8f),new Color(.62f,.43f,.76f,.8f)};
            library.Entries=new CombatFxLibrary.Entry[ids.Length];
            for(int i=0;i<ids.Length;i++)
            {
                var root=new GameObject(names[i]);try{
                    var p=root.AddComponent<ParticleSystem>();p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);var main=p.main;main.loop=false;main.playOnAwake=false;main.duration=i==3?2.5f:1.2f;main.simulationSpace=ParticleSystemSimulationSpace.World;main.maxParticles=i==3?6:i==1?8:12;main.startLifetime=i==2?new ParticleSystem.MinMaxCurve(.5f,1.15f):new ParticleSystem.MinMaxCurve(.18f,.4f);if(i==3)main.startLifetime=.22f;main.startSize=new ParticleSystem.MinMaxCurve(i<2?.045f:.035f,i<2?.085f:.065f);main.startColor=colors[i];main.startSpeed=i==3?.05f:.4f;
                    var emission=p.emission;emission.enabled=true;emission.rateOverTime=i==3?24:0;if(i!=3)emission.SetBursts(new[]{new ParticleSystem.Burst(0,(short)main.maxParticles)});
                    var shape=p.shape;shape.enabled=true;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=i<2?.24f:.16f;shape.scale=i<2?new Vector3(1,.12f,1):Vector3.one;
                    var color=p.colorOverLifetime;color.enabled=true;var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.12f),new GradientAlphaKey(0,1)});color.color=gradient;
                    var size=p.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.EaseInOut(0,1,1,.2f));
                    var renderer=p.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=material;renderer.renderMode=ParticleSystemRenderMode.Billboard;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;
                    string path=FxFolder+"/"+names[i]+".prefab";var prefab=PrefabUtility.SaveAsPrefabAsset(root,path);AssetDatabase.SaveAssets();library.Entries[i]=new CombatFxLibrary.Entry{Id=ids[i],Title=names[i],Prefab=prefab,EmissionSeconds=i==3?2.5f:.05f,PrefabSha256=Hash(path)};
                }finally{Object.DestroyImmediate(root);}
            }
            AssetDatabase.CreateAsset(library,bank);AssetDatabase.SaveAssets();
        }
        static void AuthorIcons()
        {
            const string folder="Assets/Game/Resources/InventoryIcons";Directory.CreateDirectory(folder);
            int index=0;foreach(var item in ItemCatalogue.All)
            {
                string path=folder+"/"+item.Id+".png";if(File.Exists(path)){index++;continue;}
                var texture=new Texture2D(32,32,TextureFormat.RGBA32,false);var pixels=new Color32[1024];var ink=new Color32(30,28,39,255);var light=new Color32(213,208,173,255);
                Color32[] palette={new Color32(163,63,76,255),new Color32(106,151,81,255),new Color32(77,121,172,255),new Color32(111,171,134,255),new Color32(205,144,73,255),new Color32(142,117,179,255),new Color32(178,144,190,255),new Color32(157,127,75,255)};Color32 tint=palette[index%palette.Length];
                Action<int,int,Color32> set=(x,y,c)=>{if(x>=0&&x<32&&y>=0&&y<32)pixels[y*32+x]=c;};
                if(item.Category==ItemCategory.Consumable&&!item.Id.StartsWith("scroll.",StringComparison.Ordinal))
                {for(int y=5;y<23;y++)for(int x=8;x<24;x++){bool edge=x==8||x==23||y==5||y==22;set(x,y,edge?ink:y<18?tint:light);}for(int y=23;y<28;y++)for(int x=12;x<20;x++)set(x,y,y>25?new Color32(110,80,54,255):light);for(int y=10;y<16;y++)set(16,y,light);for(int x=13;x<20;x++)set(x,13,light);}
                else if(item.Id.StartsWith("scroll.",StringComparison.Ordinal)||item.Category==ItemCategory.Quest)
                {for(int y=5;y<27;y++)for(int x=7;x<25;x++)set(x,y,x==7||x==24||y==5||y==26?ink:light);for(int y=10;y<23;y++)for(int x=11;x<21;x++)if((x+y+index)%5<2)set(x,y,tint);}
                else if(item.Category==ItemCategory.Weapon)
                {for(int y=5;y<28;y++){int x=item.Id=="weapon.bow"?14+(int)(Mathf.Sin((y-5)/23f*Mathf.PI)*7):15;set(x,y,light);set(x+1,y,ink);if(item.Id=="weapon.axe"&&y>19)for(int a=9;a<23;a++)set(a,y,a==9||a==22?ink:tint);}for(int y=5;y<11;y++)set(15,y,tint);if(item.Id=="weapon.staff")for(int y=24;y<29;y++)for(int x=12;x<20;x++)set(x,y,tint);}
                else if(item.Category==ItemCategory.Armor)
                {for(int y=6;y<27;y++)for(int x=7;x<25;x++)if(!(y>22&&x>12&&x<20))set(x,y,x==7||x==24||y==6?ink:tint);for(int y=7;y<23;y++)set(16,y,light);}
                else
                {for(int y=5;y<28;y++)for(int x=5;x<28;x++)if(Mathf.Abs(x-16)+Mathf.Abs(y-16)<12)set(x,y,Mathf.Abs(x-16)+Mathf.Abs(y-16)>9?ink:(x+y)%6==0?light:tint);for(int y=12;y<21;y++)for(int x=12;x<21;x++)if((x*3+y+index)%7<2)set(x,y,light);}
                texture.SetPixels32(pixels);texture.Apply();File.WriteAllBytes(path,texture.EncodeToPNG());Object.DestroyImmediate(texture);AssetDatabase.ImportAsset(path);var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.spritePixelsPerUnit=32;importer.filterMode=FilterMode.Point;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();index++;
            }
        }
        static void AddHealingArea()
        {
            var bank=Resources.Load<Phase234FxLibrary>("Phase234Effects");if(bank.Entries.Any(e=>e.Id==Phase234FxLibrary.HealArea))return;
            var source=bank.Entries.Single(e=>e.Id==Phase234FxLibrary.Heal);var root=Object.Instantiate(source.Prefab);
            try{root.name="P6_HealingArea";var p=root.GetComponent<ParticleSystem>();p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);var main=p.main;main.duration=4;main.startLifetime=.8f;main.startSpeed=.03f;main.maxParticles=12;main.startColor=new Color(.32f,.62f,.43f,.5f);var emission=p.emission;emission.SetBursts(Array.Empty<ParticleSystem.Burst>());emission.rateOverTime=12;var shape=p.shape;shape.shapeType=ParticleSystemShapeType.Circle;shape.radius=2.5f;shape.radiusThickness=0;shape.rotation=new Vector3(90,0,0);string path=FxFolder+"/P6_HealingArea.prefab";var prefab=PrefabUtility.SaveAsPrefabAsset(root,path);AssetDatabase.SaveAssets();var entries=bank.Entries.ToList();entries.Add(new CombatFxLibrary.Entry{Id=Phase234FxLibrary.HealArea,Title="P6_HealingArea",Prefab=prefab,EmissionSeconds=4,PrefabSha256=Hash(path)});bank.Entries=entries.ToArray();EditorUtility.SetDirty(bank);AssetDatabase.SaveAssets();}finally{Object.DestroyImmediate(root);}
        }
        static string Hash(string path){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-","").ToLowerInvariant();}
        public static void Windows()
        {
            var args=Environment.GetCommandLineArgs();int at=Array.IndexOf(args,"-edrath-build-id");string id=at>=0&&at+1<args.Length?args[at+1]:"";if(!System.Text.RegularExpressions.Regex.IsMatch(id,"^phase6-inventory-build-[0-9]{8}-[0-9]{2}$"))throw new ArgumentException("Fresh Phase6 id required.");
            string folder="Builds/Windows/"+id;string evidence="Docs/Phase6/Evidence/Implementation-20261115-01/"+id+".json";if(Directory.Exists(folder)||File.Exists(evidence))throw new IOException("Preserve previous artifacts.");
            var scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToList();if(!scenes.Contains(PhaseSixScenes.Demo))scenes.Add(PhaseSixScenes.Demo);if(scenes[0]!=PhaseOneScenes.Boot)throw new InvalidOperationException("Boot must remain first.");
            var paths=new[]{"ProjectSettings/ProjectSettings.asset","ProjectSettings/UnityConnectSettings.asset"};var original=paths.Select(File.ReadAllBytes).ToArray();var preloaded=PlayerSettings.GetPreloadedAssets();BuildReport report;
            Directory.CreateDirectory(folder);Directory.CreateDirectory(Path.GetDirectoryName(evidence));try{report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=scenes.ToArray(),locationPathName=folder+"/Edrath.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development});}finally{PlayerSettings.SetPreloadedAssets(preloaded);for(int i=0;i<paths.Length;i++)if(!original[i].SequenceEqual(File.ReadAllBytes(paths[i])))File.WriteAllBytes(paths[i],original[i]);}
            var summary=new BuildReceipt{utc=DateTime.UtcNow.ToString("O"),output=folder+"/Edrath.exe",success=report.summary.result==BuildResult.Succeeded,errors=(int)report.summary.totalErrors,warnings=(int)report.summary.totalWarnings,bytes=(long)report.summary.totalSize};File.WriteAllText(evidence,JsonUtility.ToJson(summary,true));if(!summary.success)throw new InvalidOperationException("Build failed.");
        }
        [Serializable]sealed class BuildReceipt{public string utc,output;public bool success;public int errors,warnings;public long bytes;}
    }
}
