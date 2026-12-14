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
        static void Sightlines(string id)
        {
            var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Single);var owner=Object.FindAnyObjectByType<VeldrathLandscapeFinish>();var paths=owner.Loops.Select(l=>l.Points).Concat(Object.FindObjectsByType<DungeonExteriorSector>().Select(s=>s.WalkPoints)).ToArray();int removed=0;
            var draw=owner.GetComponentsInChildren<VeldrathGrassBatch>().Single(d=>d.name!="BillboardCanopy");
            foreach(var batch in draw.Batches){var before=batch.Matrices.Length;batch.Matrices=batch.Matrices.Where(m=>{var p=(Vector3)m.GetColumn(3);return paths.All(points=>Enumerable.Range(1,points.Length-1).All(i=>Distance(p,points[i-1],points[i])>=2.9f));}).ToArray();removed+=before-batch.Matrices.Length;}
            draw.Batches=draw.Batches.Where(b=>b.Matrices.Length>0).ToArray();owner.GroundcoverInstances=draw.TotalInstances;EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);File.WriteAllText(Doc+"/Runs/"+id+".json","{\"success\":true,\"newPlantPlacementsRepositionedOutOfPaths\":"+removed+",\"groundcoverInstances\":"+draw.TotalInstances+",\"clearHalfWidth\":2.9}");
        }
    }
}
