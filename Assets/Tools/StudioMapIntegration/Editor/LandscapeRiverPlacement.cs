using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Edrath.Core;
using Edrath.Veldrath;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;
namespace Edrath.StudioMap.Editor
{
    public static partial class LandscapeFinishAuthor
    {
        [Serializable]sealed class RiverMove{public string name;public Vector3 before,after;}
        [Serializable]sealed class RiverReceipt{public bool success;public List<RiverMove> moves;}
        static void RiverPlacement(string id)
        {
            var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Single);ground=Object.FindAnyObjectByType<VeldrathGround>();roads=Resources.Load<VeldrathRegionalRoadNetwork>("F9RegionalRoads");var sector=Object.FindObjectsByType<DungeonExteriorSector>().Single(s=>s.DungeonIndex==1);var landscape=Object.FindAnyObjectByType<VeldrathLandscapeFinish>();var moves=new List<RiverMove>();
            foreach(Transform prop in sector.transform.Find("Visuals"))
            {
                if(!prop.name.Contains("_NewTripo_2_")||prop.name.EndsWith("_2_0"))continue;var renderers=prop.GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;foreach(var r in renderers.Skip(1))bounds.Encapsulate(r.bounds);
                Vector3[] Corners(Vector3 offset)=>new[]{new Vector3(bounds.min.x,0,bounds.min.z)+offset,new Vector3(bounds.max.x,0,bounds.min.z)+offset,new Vector3(bounds.min.x,0,bounds.max.z)+offset,new Vector3(bounds.max.x,0,bounds.max.z)+offset};if(!Corners(Vector3.zero).Any(Wet))continue;
                var original=prop.position;Vector2 closest=default;float distance=float.MaxValue;
                foreach(var arm in ground.RegionalSurface.RiverTerrain.Arms)for(int k=1;k<arm.Points.Length;k++){var a=XZ(arm.Points[k-1]);var d=XZ(arm.Points[k]-arm.Points[k-1]);var q=a+d*Mathf.Clamp01(Vector2.Dot(XZ(original)-a,d)/Mathf.Max(.001f,d.sqrMagnitude));float gap=Vector2.Distance(q,XZ(original));if(gap<distance){distance=gap;closest=q;}}
                var away=(XZ(original)-closest).normalized;if(away.sqrMagnitude<.5f)away=Vector2.right;Vector3 shift=default;bool found=false;
                for(int step=1;step<=12;step++){shift=new Vector3(away.x,0,away.y)*step*2;var p=original+shift;if(Corners(shift).Any(Wet)||RoadDistance(p)<9||landscape.Loops.Any(l=>Enumerable.Range(1,l.Points.Length-1).Any(k=>Distance(p,l.Points[k-1],l.Points[k])<6)))continue;found=true;break;}
                if(!found)throw new IOException("No dry safe placement for "+prop.name);prop.position+=shift;float support=Corners(shift).Min(p=>At(p).y);prop.position+=Vector3.up*(support-.1f-bounds.min.y);var proxy=sector.transform.Find("Collision/"+prop.name+"_Proxy");if(proxy!=null)proxy.position=At(original+shift);moves.Add(new RiverMove{name=prop.name,before=original,after=prop.position});
            }
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);File.WriteAllText(Doc+"/Runs/"+id+".json",JsonUtility.ToJson(new RiverReceipt{success=true,moves=moves},true));
        }
    }
}
