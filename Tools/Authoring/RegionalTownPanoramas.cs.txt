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
        public static void TownPanoramas()
        {
            Saved();string output=Evidence+"/TownPanoramas";if(Directory.Exists(output))throw new IOException("Preserve town panoramas");var setup=EditorSceneManager.GetSceneManagerSetup();try
            {
                var scene=EditorSceneManager.OpenScene(Edrath.Core.PhaseSevenScenes.Reference);var ground=All<VeldrathGround>(scene).Single();var data=Resources.Load<VeldrathSettlementContent>("F9Settlements");Directory.CreateDirectory(output);foreach(var lod in All<LODGroup>(scene))lod.ForceLOD(0);RenderSettings.fog=false;
                var go=new GameObject("Transient complete-town orthographic camera");var camera=go.AddComponent<Camera>();camera.enabled=false;camera.orthographic=true;camera.useOcclusionCulling=false;camera.nearClipPlane=.05f;camera.farClipPlane=1000;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=RenderSettings.fogColor;var rotation=Quaternion.Euler(55,25,0);var right=rotation*Vector3.right;var up=rotation*Vector3.up;
                for(int town=0;town<2;town++)
                {
                    var c=ground.At(Centres[town]);float radius=data.BoundaryRadius(town)+7;var bounds=new Bounds(c,new Vector3(radius*2,1,radius*2));foreach(var spec in data.Buildings.Where(b=>b.Settlement==town))foreach(var renderer in FirstLodParts(GameObject.Find(spec.Id)))bounds.Encapsulate(renderer.bounds);
                    foreach(var size in new[]{new Vector2Int(1600,900),new Vector2Int(1600,1200)})
                    {
                        camera.aspect=size.x/(float)size.y;float horizontal=0,vertical=0;for(int i=0;i<8;i++){var p=new Vector3((i&1)==0?bounds.min.x:bounds.max.x,(i&2)==0?bounds.min.y:bounds.max.y,(i&4)==0?bounds.min.z:bounds.max.z)-bounds.center;horizontal=Mathf.Max(horizontal,Mathf.Abs(Vector3.Dot(right,p)));vertical=Mathf.Max(vertical,Mathf.Abs(Vector3.Dot(up,p)));}camera.orthographicSize=Mathf.Max(vertical,horizontal/camera.aspect)*1.06f;camera.transform.SetPositionAndRotation(bounds.center-rotation*Vector3.forward*180,rotation);VeldrathCapture.Render(camera,output+"/Town"+(town+1)+"-"+size.x+"x"+size.y+".png",size.x,size.y);
                    }
                }
                File.WriteAllText(output+"/Scope.txt","Actual saved scene in orthographic diagnostic framing; all imported LOD groups forced toLOD0 only in memory, fog and occlusion disabled for inspection. Whole settlement bounds fit. Production camera, LODs, culling and scene bytes unchanged. Not game-perspective screenshots or art approval. Prior perspective panoramas retained separately, including their distance/culling limits.");
            }finally{EditorSceneManager.RestoreSceneManagerSetup(setup);}
        }
    }
}
