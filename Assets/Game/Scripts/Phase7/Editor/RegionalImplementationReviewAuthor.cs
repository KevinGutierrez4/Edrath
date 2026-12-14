using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.Core;
using Edrath.Enemies;
using Edrath.Inventory;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath.Editor
{
    public static class RegionalImplementationReviewAuthor
    {
        const string Folder="Docs/Phase9/ImplementationReview/images-v002";
        sealed class View {public string Id;public Vector3 Target,Offset;public float Size;}
        [Serializable]sealed class EconomyModel
        {
            public string scope="Authored one-time XP model, not observed full-campaign playthrough or final balance approval. Excludes starter gathering XP and legacy optional quest grants.";
            public int exteriorKills,exteriorCompletion,regionalGathering,localDungeonKills,localSecrets,apothecary,legacyExteriorAndSanctuary,total,levelAtTotal,level10Threshold;
        }
        static void ExportMetrics()
        {
            var exterior=Resources.Load<VeldrathExteriorContent>("F9ExteriorEncounters");int XP(EnemyDefinition p)=>p.Role==EnemyRole.Boss?200:30+(int)p.Role*8;
            var model=new EconomyModel{exteriorKills=exterior.Zones.Sum(z=>z.Enemies.Sum(s=>XP(EnemySpawnResolver.Resolve(exterior.Profiles,s)))),exteriorCompletion=exterior.Zones.Sum(z=>z.CompletionExperience),regionalGathering=exterior.Resources.Sum(r=>r.Experience),apothecary=Resources.Load<VeldrathApothecaryDefinition>("F9Apothecary").Experience,level10Threshold=InventorySaveState.CampaignXP(10)};
            for(int i=0;i<3;i++){var dungeon=VeldrathDungeonDefinition.Load(i);model.localDungeonKills+=dungeon.Encounters.Sum(w=>w.Enemies.Sum(s=>XP(EnemySpawnResolver.Resolve(dungeon.Profiles,s))));model.localSecrets+=dungeon.SecretExperience;}
            var canonical=Resources.Load<CanonicalVeldrathContent>("F7CanonicalContent");model.legacyExteriorAndSanctuary=4*XP(canonical.Wolf)+2*XP(canonical.BarkGuardian)+XP(canonical.Deer);
            model.total=model.exteriorKills+model.exteriorCompletion+model.regionalGathering+model.localDungeonKills+model.localSecrets+model.apothecary+model.legacyExteriorAndSanctuary;model.levelAtTotal=InventorySaveState.CampaignLevel(model.total);
            File.WriteAllText("Docs/Phase9/Evidence/FreeImplementation_20261121_01/EconomyModel.json",JsonUtility.ToJson(model,true));
            File.WriteAllText("Docs/Phase9/Evidence/FreeImplementation_20261121_01/SceneGeometryMetrics.txt","Mesh renderers: "+Object.FindObjectsByType<MeshRenderer>().Length+"\nMesh triangles (authored, includes hidden distances): "+Object.FindObjectsByType<MeshFilter>().Sum(f=>f.sharedMesh==null?0:f.sharedMesh.triangles.Length/3)+"\nColliders: "+Object.FindObjectsByType<Collider>().Length+"\nEach bridge renderers: "+string.Join(",",Enumerable.Range(1,6).Select(i=>GameObject.Find("VeldrathBridge_"+i).GetComponentsInChildren<MeshRenderer>().Length)));
        }
        public static void CaptureReadablePanorama()
        {
            const string output="Docs/Phase9/ImplementationReview/images-v003";
            try
            {
                Directory.CreateDirectory(output);EditorSceneManager.OpenScene(PhaseSevenScenes.Reference);RenderSettings.fog=false;
                // Schematic geometry proof only: flat temporary materials avoid distant lighting/mip ambiguity.
                foreach(var renderer in Object.FindObjectsByType<MeshRenderer>())
                {
                    var materials=renderer.sharedMaterials;
                    for(int i=0;i<materials.Length;i++)if(materials[i]!=null&&materials[i].shader.name=="Universal Render Pipeline/Lit")
                    {var original=materials[i];var preview=new Material(Shader.Find("Universal Render Pipeline/Unlit"));var color=original.HasProperty("_BaseColor")?original.GetColor("_BaseColor"):new Color(.23f,.28f,.25f);if(Mathf.Min(color.r,color.g,color.b)>.85f)color=original.name.Contains("Floor")?new Color(.16f,.23f,.19f):original.name.Contains("Road")||original.name.Contains("Path")?new Color(.34f,.27f,.18f):new Color(.23f,.28f,.25f);preview.SetColor("_BaseColor",color);materials[i]=preview;}
                    renderer.sharedMaterials=materials;
                }
                foreach(var batch in Object.FindObjectsByType<VeldrathGrassBatch>())batch.RenderDistance=3000;
                var go=new GameObject("Temporary schematic panorama");var camera=go.AddComponent<Camera>();camera.enabled=false;camera.orthographic=true;camera.orthographicSize=630;camera.aspect=16f/9;camera.nearClipPlane=1;camera.farClipPlane=3000;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.12f,.17f,.19f);camera.transform.position=new Vector3(250,1000,0);camera.transform.LookAt(new Vector3(250,0,200));
                VeldrathCapture.Render(camera,output+"/panorama-after.png",1920,1080);
                foreach(var t in Object.FindObjectsByType<Transform>().Where(t=>t.name.StartsWith("VeldrathBridge_")||t.name.StartsWith("River_")||t.name=="VeldrathSettlements"))t.gameObject.SetActive(false);
                var originals=AssetDatabase.FindAssets("t:Mesh",new[]{"Assets/Game/Data/Phase9Veldrath/ExteriorSurface_v002"}).Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<Mesh>).GroupBy(m=>m.name).ToDictionary(g=>g.Key,g=>g.First());
                foreach(var filter in Object.FindObjectsByType<MeshFilter>())if(filter.sharedMesh!=null&&filter.sharedMesh.name.EndsWith("_River")){string name=filter.sharedMesh.name.Substring(0,filter.sharedMesh.name.Length-6);filter.sharedMesh=originals[name];}
                VeldrathCapture.Render(camera,output+"/panorama-before.png",1920,1080);
                File.WriteAllText(output+"/Scope.txt","SCHEMATIC geometry panorama. Temporary flat Unlit material colours, no source textures/lighting/fog, enlarged foliage range. Not an appearance approval or actual game-camera frame. Same before geometry reconstruction as v002. No scene, material asset or global URP settings saved. v001/v002 retained including unreadable distant lighting.");
                EditorSceneManager.OpenScene(PhaseSevenScenes.Reference);EditorApplication.Exit(0);
            }
            catch(Exception ex){Debug.LogException(ex);EditorApplication.Exit(1);}
        }
        public static void Capture()
        {
            try
            {
                Directory.CreateDirectory(Folder);EditorSceneManager.OpenScene(PhaseSevenScenes.Reference);ExportMetrics();var ground=Object.FindAnyObjectByType<VeldrathGround>();var net=ground.RegionalSurface.RiverTerrain;RenderSettings.fog=false;
                var go=new GameObject("Temporary diagnostic review camera");var camera=go.AddComponent<Camera>();camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=RenderSettings.fogColor;camera.nearClipPlane=.1f;camera.farClipPlane=3000;camera.fieldOfView=48;camera.aspect=16f/9;camera.enabled=false;
                var views=new List<View>{new View{Id="panorama",Target=new Vector3(250,0,200),Offset=new Vector3(0,1000,-200),Size=630},new View{Id="source",Target=net.Arms[0].Points[0],Offset=new Vector3(25,38,-38)},new View{Id="town1",Target=ground.At(new Vector2(249.6f,21.6f)),Offset=new Vector3(32,30,-42)},new View{Id="town2",Target=ground.At(new Vector2(297.6f,357.6f)),Offset=new Vector3(32,30,-42)}};
                for(int i=0;i<6;i++){var bridge=net.Bridges[i];int mid=bridge.Left.Length/2;views.Add(new View{Id="bridge"+(i+1),Target=(bridge.Left[mid]+bridge.Right[mid])*.5f,Offset=new Vector3(25,27,-32)});}
                foreach(var view in views)
                {
                    foreach(var batch in Object.FindObjectsByType<VeldrathGrassBatch>())batch.RenderDistance=view.Size>0?3000:100;
                    camera.transform.position=view.Target+view.Offset;camera.transform.LookAt(view.Target+Vector3.up*1.5f);camera.orthographic=view.Size>0;if(view.Size>0)camera.orthographicSize=view.Size;
                    VeldrathCapture.Render(camera,Folder+"/"+view.Id+"-after.png");
                }
                // Before views reconstruct the backed-up geometry in memory only. No scene, source grid or old mesh is written.
                var additions=Object.FindObjectsByType<Transform>().Where(t=>t.name.StartsWith("VeldrathBridge_")||t.name.StartsWith("River_")||t.name=="VeldrathSettlements").Select(t=>t.gameObject).ToArray();foreach(var added in additions)added.SetActive(false);
                var originals=AssetDatabase.FindAssets("t:Mesh",new[]{"Assets/Game/Data/Phase9Veldrath/ExteriorSurface_v002"}).Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<Mesh>).GroupBy(m=>m.name).ToDictionary(g=>g.Key,g=>g.First());
                foreach(var filter in Object.FindObjectsByType<MeshFilter>())if(filter.sharedMesh!=null&&filter.sharedMesh.name.EndsWith("_River"))
                {string name=filter.sharedMesh.name.Substring(0,filter.sharedMesh.name.Length-6);if(!originals.TryGetValue(name,out var old))throw new InvalidOperationException("Missing original terrain for before view: "+name);filter.sharedMesh=old;}
                foreach(var view in views){foreach(var batch in Object.FindObjectsByType<VeldrathGrassBatch>())batch.RenderDistance=view.Size>0?3000:100;camera.transform.position=view.Target+view.Offset;camera.transform.LookAt(view.Target+Vector3.up*1.5f);camera.orthographic=view.Size>0;if(view.Size>0)camera.orthographicSize=view.Size;VeldrathCapture.Render(camera,Folder+"/"+view.Id+"-before.png");}
                Object.DestroyImmediate(go);File.WriteAllText(Folder+"/Scope.txt","Diagnostic geometry camera renders, NOT gameplay camera changes. Fog disabled and panoramic foliage draw distance enlarged IN MEMORY ONLY for readable geometry. After: current authored scene. Before: original retained v002 terrain meshes and new water/bridges/settlements disabled IN MEMORY; no files saved. Five foliage Y adjustments remain in reconstruction. Before is geometry reconstruction, not a historical native screenshot. Actual fog/gameplay camera captures are in executed Play/native evidence. First fog-obscured diagnostic renders retained in images/.");
                // Reopen saved scene to discard all transient diagnostic changes; never SaveScene here.
                EditorSceneManager.OpenScene(PhaseSevenScenes.Reference);EditorApplication.Exit(0);
            }
            catch(Exception e){Debug.LogException(e);File.WriteAllText("Docs/Phase9/Evidence/FreeImplementation_20261121_01/ReviewCapture-error.txt",e.ToString());EditorApplication.Exit(1);}
        }
    }
}
