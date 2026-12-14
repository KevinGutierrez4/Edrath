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
    public static partial class DungeonExteriorSectorAuthor
    {
        [Serializable]sealed class GroundingItem{public string name;public float priorBase,minSupport,shift;}
        [Serializable]sealed class GroundingReceipt{public bool success;public List<GroundingItem> items;}
        static void GroundModels(string id)
        {
            var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Single);var ground=Object.FindAnyObjectByType<VeldrathGround>();var report=new List<GroundingItem>();
            foreach(var sector in Object.FindObjectsByType<DungeonExteriorSector>())foreach(Transform prop in sector.transform.Find("Visuals"))
            {
                if(!prop.name.Contains("_NewTripo_"))continue;var rs=prop.GetComponentsInChildren<Renderer>();var b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);
                var footprint=new[]{new Vector2(b.min.x,b.min.z),new Vector2(b.min.x,b.max.z),new Vector2(b.max.x,b.min.z),new Vector2(b.max.x,b.max.z),new Vector2(b.center.x,b.center.z)};float support=footprint.Min(p=>ground.At(p).y);float shift=Mathf.Min(0,support-.07f-b.min.y);
                prop.position+=Vector3.up*shift;report.Add(new GroundingItem{name=prop.name,priorBase=b.min.y,minSupport=support,shift=shift});
            }
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllText(Doc+"/Runs/"+id+".json",JsonUtility.ToJson(new GroundingReceipt{success=true,items=report},true));
        }
    }
}
