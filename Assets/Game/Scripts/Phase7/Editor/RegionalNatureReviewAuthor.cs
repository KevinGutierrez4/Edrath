using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Edrath.Veldrath.Editor
{
    public static partial class RegionalVisualCorrectionAuthor
    {
        public static void RootControls(bool amended=false,bool smoothed=false)
        {
            Saved();string output=Evidence+(smoothed?"/RootControls03":amended?"/RootControls02":"/RootControls");if(Directory.Exists(output))throw new IOException("Preserve controls");var setup=EditorSceneManager.GetSceneManagerSetup();try
            {
                var scene=EditorSceneManager.OpenScene(Edrath.Core.PhaseSevenScenes.Reference);townGround=All<VeldrathGround>(scene).Single();var forest=Resources.Load<VeldrathRegionalForest>("F9RegionalForest");var library=Resources.Load<VeldrathVegetationLibrary>("VeldrathVegetationLibrary");var trees=All<VeldrathGrassBatch>(scene).Single(b=>b.name=="TreeInstances");var current=trees.Batches;Directory.CreateDirectory(output);foreach(var b in All<VeldrathGrassBatch>(scene).Where(b=>b!=trees))b.enabled=false;
                var originals=current.Select(b=>{var entry=library.Entries.Single(e=>ReferenceEquals(e.Sprite.texture,b.Material.GetTexture("_MainTex")));return new VeldrathGrassBatch.Batch{Mesh=UnityEditor.AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Game/Data/Phase9Veldrath/ExteriorForest_v001/"+entry.Id+".asset"),Material=UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Data/Phase9Veldrath/ExteriorForest_v001/"+entry.Id+".mat"),Bounds=b.Bounds,Matrices=b.Matrices.Select(m=>Matrix4x4.TRS((Vector3)m.GetColumn(3),Quaternion.identity,Vector3.one)).ToArray()};}).ToArray();
                var go=new GameObject("Transient root controls camera");var camera=go.AddComponent<Camera>();camera.enabled=false;camera.fieldOfView=48;camera.aspect=16f/9;camera.nearClipPlane=.05f;camera.farClipPlane=200;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.12f,.16f,.17f);RenderSettings.fog=false;
                foreach(var family in forest.Placements.Where(p=>p.Solid).Select(p=>p.Family).Distinct())
                {var p=forest.Placements.Where(p=>p.Family==family).OrderByDescending(p=>Vector3.Angle(Vector3.up,SurfaceNormal(Xz(p.Position)))).First();foreach(int angle in new[]{0,90}){camera.transform.position=p.Position+Quaternion.Euler(0,angle,0)*new Vector3(0,2.1f,-5);camera.transform.LookAt(p.Position+Vector3.up*.6f);foreach(bool old in new[]{true,false}){trees.Batches=old?originals:current;trees.Submit(camera);VeldrathCapture.Render(camera,output+"/"+family+"-"+angle+(old?"-original-control":"-current")+".png",1280,720);}}}
                trees.Batches=current;File.WriteAllText(output+"/Scope.txt","Paired actual Unity renders: historical source meshes/materials reconstructed in memory at the same existing tree positions versus current root contact. Other foliage disabled in BOTH controls to expose roots. No saved scene changes; not historical untouched screenshots or human approval.");
            }finally{EditorSceneManager.RestoreSceneManagerSetup(setup);}
        }
        public static void NatureReview(string stage)
        {
            Saved();string output=Evidence+"/"+stage;if(Directory.Exists(output))throw new IOException("Preserve nature captures");var setup=EditorSceneManager.GetSceneManagerSetup();try
            {
                var scene=EditorSceneManager.OpenScene(Edrath.Core.PhaseSevenScenes.Reference);townGround=All<VeldrathGround>(scene).Single();var data=Resources.Load<VeldrathRegionalForest>("F9RegionalForest");Directory.CreateDirectory(output);var go=new GameObject("Transient root/forest diagnostic camera");var camera=go.AddComponent<Camera>();camera.enabled=false;camera.fieldOfView=48;camera.aspect=16f/9;camera.nearClipPlane=.05f;camera.farClipPlane=300;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.12f,.16f,.17f);RenderSettings.fog=false;
                void Shot(string name,Vector3 at,Vector3 offset){camera.transform.position=at+offset;camera.transform.LookAt(at);foreach(var b in All<VeldrathGrassBatch>(scene).Where(b=>b.isActiveAndEnabled))b.Submit(camera);VeldrathCapture.Render(camera,output+"/"+name+".png",1280,720);}
                foreach(var family in data.Placements.Where(p=>p.Solid).Select(p=>p.Family).Distinct())
                {var p=data.Placements.Where(p=>p.Family==family).OrderByDescending(p=>Vector3.Angle(Vector3.up,SurfaceNormal(Xz(p.Position)))).First();Shot(family+"-root-front",p.Position+Vector3.up*.6f,new Vector3(0,1.5f,-5));Shot(family+"-root-side",p.Position+Vector3.up*.6f,new Vector3(5,1.5f,0));}
                foreach(var p in new[]{new Vector2(180,80),new Vector2(340,290),new Vector2(410,420)})if(townGround.RegionalSurface.TrySample(p,out float h))Shot("Forest-"+p.x+"-"+p.y,new Vector3(p.x,h+2,p.y),new Vector3(12,17,-22));
                File.WriteAllText(output+"/Scope.txt","Actual current saved scene; temporary cameras without fog for root/placement diagnosis. Original source pixels unchanged. No human visual approval inferred.");
            }finally{EditorSceneManager.RestoreSceneManagerSetup(setup);}
        }
    }
}
