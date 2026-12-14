using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.Core;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Edrath.Veldrath.Editor
{
    public static partial class RegionalVisualCorrectionAuthor
    {
        [Serializable]sealed class ReliefReceipt{public string scope,choice;public int outcrops,coastRocks;public Vector3 reservedTransition;public List<Vector3> positions=new List<Vector3>();}
        public static void NaturalRelief()
        {
            Saved();string folder=Folder+"/NaturalRelief";if(Directory.Exists(folder))throw new IOException("Preserve relief revision");var setup=EditorSceneManager.GetSceneManagerSetup();try
            {
                townScene=EditorSceneManager.OpenScene(Edrath.Core.PhaseSevenScenes.Reference);townGround=All<VeldrathGround>(townScene).Single();townRoads=Resources.Load<VeldrathRegionalRoadNetwork>("F9RegionalRoads");var nav=All<NavMeshSurface>(townScene).Single();Directory.CreateDirectory(folder);AssetDatabase.Refresh();var root=TownGo("F9NaturalRockRelief",nav.transform);townPalette=AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Data/Phase9Veldrath/Settlements_v001/ColdStone.mat");var report=new ReliefReceipt{choice="Dark rocky eastern coast inside the approved G2 coast; no terrain/continent expansion",scope="Existing neutral EmaceArt rocks, physical outcrops on existing hill/ravine terrain. Routes, river banks, dungeon IDs/locations and historical footprints reserved. No Nivoria or interactive transition."};var random=new System.Random(25112519);float Unit()=>(float)random.NextDouble();
                bool Safe(Vector2 p,float gap)
                {if(VeldrathRegionalTerrainGrid.InLegacy(p)||!townGround.RegionalSurface.TrySample(p,out _)||!TownRiverClear(p,14)||TownRoadGap(p)<gap)return false;if(p.x>-58&&p.x<58&&p.y>-22&&p.y<110)return false;for(int i=0;i<2;i++)if(Vector2.Distance(p,Centres[i])<90)return false;for(int i=0;i<4;i++)if(Vector2.Distance(p,VeldrathRegionalLocations.ExteriorXZ(i))<42)return false;return true;}
                string[] models={"Environment/Rock/EA03_EnvRock_01a_PRE.prefab","Environment/Rock/EA03_Env_Rock_Slice_01a_PRE.prefab","Environment/Rock/EA03_Environment_Rock_Flat_04c_PRE.prefab"};
                for(int cluster=0;cluster<12;cluster++)
                {
                    Vector2 c=default;bool found=false;for(int attempt=0;attempt<3000;attempt++){c=new Vector2(110+Unit()*490,130+Unit()*410);if(Safe(c,18)&&Vector3.Angle(SurfaceNormal(c),Vector3.up)>4){found=true;break;}}if(!found)throw new InvalidDataException("No safe existing hill for outcrop");
                    for(int i=0;i<5;i++){var p=c+new Vector2((Unit()-.5f)*12,(Unit()-.5f)*12);if(!Safe(p,11))continue;var go=TownModel(root.transform,models[(cluster+i)%models.Length],townGround.At(p)-Vector3.up*.06f,Unit()*360,1.1f+Unit()*2.4f,"NaturalOutcrop_"+cluster+"_"+i,true);report.outcrops++;report.positions.Add(go.transform.position);}
                }
                // The G2 eastern coastline runs (.87,.91)->(.92,.80); stay inland.
                for(int i=0;i<22;i++)
                {float t=i/21f;var uv=Vector2.Lerp(new Vector2(.856f,.90f),new Vector2(.905f,.80f),t);var p=RegionalVeldrathAuthor.Physical(uv);if(!Safe(p,14))continue;var go=TownModel(root.transform,models[i%models.Length],townGround.At(p)-Vector3.up*.12f,Unit()*360,5+Unit()*6,"EasternCoastRock_"+i,true);report.coastRocks++;report.positions.Add(go.transform.position);}
                if(report.coastRocks<8)throw new InvalidDataException("Coast geometry insufficient, no false frontier acceptance");var at=RegionalVeldrathAuthor.Physical(new Vector2(.86f,.83f));if(!Safe(at,8))throw new InvalidDataException("Reserved future transition conflicts with existing content");var marker=TownGo("FutureContinentalTransitionReserved_NoInteraction",root.transform);marker.transform.position=townGround.At(at);report.reservedTransition=marker.transform.position;
                Physics.SyncTransforms();nav.RemoveData();nav.navMeshData=null;nav.BuildNavMesh();AssetDatabase.CreateAsset(nav.navMeshData,folder+"/Navigation.asset");EditorSceneManager.MarkSceneDirty(townScene);EditorSceneManager.SaveScene(townScene);AssetDatabase.SaveAssets();File.WriteAllText(Evidence+"/NaturalRelief.json",JsonUtility.ToJson(report,true));
            }finally{EditorSceneManager.RestoreSceneManagerSetup(setup);}
        }
    }
}
