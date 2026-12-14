using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Edrath.Core;
using Edrath.Veldrath;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace Edrath.StudioMap.Editor
{
    public static partial class StudioMapIntegrationAuthor
    {public static void BuildSectorGround(string id)=>BuildIntegratedCampaign(id,SectorGroundAuthor.Doc);}

    public static partial class SectorGroundAuthor
    {
        public const string Doc="Docs/Phase9/SectorGround_20261130_01",Art="Assets/Game/Art/Phase9SectorGround_v001";
        public const string RootName="DungeonExteriorGround_v001";
        public static void Batch()
        {
            var args=Environment.GetCommandLineArgs();string Read(string key){int i=Array.IndexOf(args,key);if(i<0||i+1>=args.Length)throw new ArgumentException(key);return args[i+1];}
            string id=Read("-sector-id");Directory.CreateDirectory(Doc+"/Runs");
            try
            {
                if(Application.unityVersion!="6000.5.5f1")throw new IOException("Preserve pinned Editor");
                switch(Read("-sector-action")){case "audit":Audit(id);break;case "apply":Apply(id);break;case "align-first":AlignFirst(id);break;case "clear-rest":ClearRest(id);break;case "build":StudioMapIntegrationAuthor.BuildSectorGround(id);break;default:throw new ArgumentException("Scoped action required");}
                EditorApplication.Exit(0);
            }
            catch(Exception e){File.WriteAllText(Doc+"/Runs/"+id+"-error.json",JsonUtility.ToJson(new Error{message=e.ToString()},true));Debug.LogException(e);EditorApplication.Exit(2);}
        }
        [Serializable]sealed class Error{public string message;}
        [Serializable]sealed class GateView{public int dungeon;public string name;public Vector3 position,euler,outward;}
        [Serializable]sealed class AuditReceipt{public bool success;public GateView[] gates;}
        static Vector3 Outward(DungeonExteriorSector s){var d=s.WalkPoints.Last()-s.transform.position;d.y=0;return d.normalized;}
        static Transform Gate(DungeonExteriorSector s)=>s.transform.Find("Visuals/D"+(s.DungeonIndex+1)+"_NewTripo_2_0");
        static void Audit(string id)
        {
            var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Single);
            var sectors=Object.FindObjectsByType<DungeonExteriorSector>().OrderBy(s=>s.DungeonIndex).ToArray();
            var gates=sectors.Where(s=>s.DungeonIndex>0).Select(s=>new GateView{dungeon=s.DungeonIndex+1,name=Gate(s).name,position=Gate(s).position,euler=Gate(s).eulerAngles,outward=Outward(s)}).ToArray();
            var sector=sectors[2];var gate=Gate(sector);var prior=gate.rotation;
            var cameraGo=new GameObject("TemporaryOrientationAuditCamera");var camera=cameraGo.AddComponent<Camera>();camera.enabled=false;camera.fieldOfView=55;camera.nearClipPlane=.1f;camera.farClipPlane=160;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.11f,.14f,.13f);
            camera.transform.position=gate.position+Outward(sector)*20+Vector3.up*7;camera.transform.LookAt(gate.position+Vector3.up*2.6f);
            string folder=Doc+"/Audit/"+id;Directory.CreateDirectory(folder);
            try{foreach(int offset in new[]{0,90,180,270}){gate.rotation=Quaternion.AngleAxis(offset,Vector3.up)*prior;VeldrathCapture.Render(camera,folder+"/D3-YawPlus"+offset+".png");}}
            finally{gate.rotation=prior;Object.DestroyImmediate(cameraGo);}
            File.WriteAllText(Doc+"/Runs/"+id+".json",JsonUtility.ToJson(new AuditReceipt{success=true,gates=gates},true));
        }
    }
}
