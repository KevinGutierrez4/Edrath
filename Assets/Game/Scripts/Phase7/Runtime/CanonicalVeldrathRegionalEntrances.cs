using System;
using System.Collections.Generic;
using Edrath.Core;
using Edrath.Persistence;
using Edrath.SceneFlow;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Edrath.Veldrath
{
    public sealed partial class CanonicalVeldrathDirector
    {
        public bool RegionalEntrancesReady{get;private set;}
        public Vector3 RegionalEntrancePosition(int index)
        {var p=VeldrathRegionalLocations.ExteriorXZ(index);return At(p.x,p.y);}
        public Vector3 RegionalEntranceRestPosition(int index)
        =>RegionalEntranceApproachPosition(index,12);
        public Vector3 RegionalEntranceApproachPosition(int index,float minimumDistance)
        {
            // The monumental entrances no longer face world -Z. A fixed west offset
            // placed return saves behind facades. Use their existing authored access road.
            foreach(var root in gameObject.scene.GetRootGameObjects())
            foreach(var threshold in root.GetComponentsInChildren<DungeonThresholdPresentation>())
            {
                var entry=Array.Find(threshold.Entries,e=>e.Index==index);if(entry==null||entry.Approach==null)continue;
                for(int n=entry.Approach.Length-1;n>=0;n--)
                    if(Vector3.ProjectOnPlane(entry.Approach[n]-entry.Portal,Vector3.up).sqrMagnitude>=minimumDistance*minimumDistance)
                        return At(entry.Approach[n].x,entry.Approach[n].z);
            }
            var p=VeldrathRegionalLocations.ExteriorXZ(index)+new Vector2(-6,-5);return At(p.x,p.y);
        }
        void InitializeRegionalEntrances()
        {
            if(InSanctuary||LocalDungeonIndex>=0||RegionalEntrancesReady)return;
            var ground=FindAnyObjectByType<VeldrathGround>();if(ground?.RegionalSurface==null)return;
            var rests=new List<RestPoint>(World.RestPoints);
            for(int i=0;i<4;i++)
            {
                string id=VeldrathRegionalLocations.SiteId(i);Transform anchor=null;
                foreach(var root in gameObject.scene.GetRootGameObjects())foreach(var t in root.GetComponentsInChildren<Transform>(true))if(t.name=="RegionalSite_"+id)anchor=t;
                if(anchor==null||anchor.childCount!=0)throw new InvalidOperationException("Missing or already populated regional anchor: "+id);
                var portal=CanonicalSanctuaryGeometry.Portal("RegionalDungeonEntrance_"+(i+1),RegionalEntrancePosition(i),null,VeldrathRegionalLocations.DungeonName(i));
                // Put a short two-line sign beside the arch, below the screen-space HUD.
                // Changing its size alone leaves the original overhead sign behind the HUD.
                var sign=portal.GetComponentInChildren<TextMesh>();sign.characterSize=.045f;sign.anchor=TextAnchor.MiddleRight;sign.transform.localPosition=new Vector3(-2.1f,1.7f,0);
                sign.text=i==0?"Raíces del\nPrimer Lamento":i==1?"Arboleda de\nlos Susurros":i==2?"Catacumbas del\nPolen Negro":"Santuario de\nlas Raíces";
                SceneManager.MoveGameObjectToScene(portal,gameObject.scene);portal.transform.SetParent(anchor,true);
                var restRoot=new GameObject("RegionalEntranceRest_"+(i+1));SceneManager.MoveGameObjectToScene(restRoot,gameObject.scene);
                restRoot.transform.SetParent(anchor,true);restRoot.transform.position=RegionalEntranceRestPosition(i);
                var rest=restRoot.AddComponent<RestPoint>();rest.BindContext(VeldrathRegionalLocations.EntranceRestId(i),World);rests.Add(rest);
                var restLabel=LocalLabel(restRoot.transform,new Vector3(-1.7f,1.3f,0),"Descanso\nEntrada D"+(i+1));restLabel.characterSize=.035f;restLabel.anchor=TextAnchor.MiddleRight;
                // Reuse the preserved F7 rest stone's mesh/material/collision; no new art pack.
                GameObject stoneSource=null;foreach(var sceneRoot in gameObject.scene.GetRootGameObjects())foreach(var t in sceneRoot.GetComponentsInChildren<Transform>(true))if(t.name=="RestStone_0")stoneSource=t.gameObject;
                if(stoneSource==null)throw new InvalidOperationException("Preserved F7 rest stone is required.");
                var stone=Instantiate(stoneSource,anchor);stone.name="RegionalRestStone_"+(i+1);var entryPoint=RegionalEntrancePosition(i);var outward=Vector3.ProjectOnPlane(restRoot.transform.position-entryPoint,Vector3.up).normalized;
                var stonePoint=restRoot.transform.position+Vector3.Cross(Vector3.up,outward)*3;var restXZ=new Vector2(stonePoint.x,stonePoint.z);
                stone.transform.position=At(restXZ.x,restXZ.y)-Vector3.up*.08f;
                var box=stone.GetComponent<BoxCollider>();if(box==null)throw new InvalidOperationException("Preserved stone collision required.");
                var obstacle=stone.AddComponent<UnityEngine.AI.NavMeshObstacle>();obstacle.shape=UnityEngine.AI.NavMeshObstacleShape.Box;obstacle.center=box.center;obstacle.size=box.size;obstacle.carving=true;
            }
            // Preserve the save anchors and the four cloned regional stones. Only retire the prototype props.
            foreach(var root in gameObject.scene.GetRootGameObjects()){
                if(root.name!="VeldrathGeometry")continue;
                root.transform.Find("RestStone_0")?.gameObject.SetActive(false);
                root.transform.Find("RestStone_1")?.gameObject.SetActive(false);
            }
            World.RestPoints=rests.ToArray();RegionalEntrancesReady=true;
        }
        int NearbyRegionalEntrance()
        {if(RegionalEntrancesReady)for(int i=0;i<4;i++)if(Near(RegionalEntrancePosition(i),3))return i;return -1;}
        bool SanctuaryEntryAllowed=>Facts.sliceSanctuaryAccess||Facts.PreviousDungeonsCompleted==3;
        public bool RegionalMissionEntryAllowed(int index)
        {
            bool historical=index==3?(Facts.sliceSanctuaryAccess||Facts.sanctuaryCleared>0||Facts.BossDefeated||Facts.coreClaimed):Facts.Regional!=null&&(Facts.Regional.clearedEncounters[index]>0||Facts.Regional.mechanismProgress[index]>0);
            return Host.Actor.Session.VeldrathDungeonAccess(index,historical);
        }
        string RegionalEntranceLabel(int index)=>!RegionalMissionEntryAllowed(index)?"Acceso sellado · completa la investigación principal (Diario)":index==3&&!SanctuaryEntryAllowed?"Santuario cerrado · completa las tres mazmorras":"Entrar · "+VeldrathRegionalLocations.DungeonName(index);
        string RegionalExteriorObjective()
        {
            int index=NearbyRegionalEntrance();if(index>=0)return RegionalEntranceLabel(index);
            var p=Host.Actor.transform.position;
            if(RegionalEntrancesReady&&!VeldrathRegionalTerrainGrid.InLegacy(new Vector2(p.x,p.z)))return "Atlas · D1–D3 completadas: "+Facts.PreviousDungeonsCompleted+"/3";
            return !SanctuaryEntryAllowed&&Completed>=2?"Atlas · busca las tres mazmorras de Veldrath":null;
        }
        public bool TravelRegionalDungeon(int index)
        {
            if(!VeldrathRegionalLocations.ValidDungeon(index)||!RegionalEntrancesReady||!Usable||Host.Arena.State==Edrath.Enemies.ArenaState.Fighting||!Near(RegionalEntrancePosition(index),3))return false;
            if(index==3&&!SanctuaryEntryAllowed){World.SetNotice("El Santuario requiere las tres mazmorras de Veldrath.");return false;}
            if(!RegionalMissionEntryAllowed(index)){World.SetNotice("Completa la preparación secundaria y la investigación principal de este acceso. Consulta los requisitos en el diario.");return false;}
            Facts.EnableRegionalCampaign();bool prior=Facts.Regional.sanctuaryRegionalEntrance;
            if(index==3)Facts.Regional.sanctuaryRegionalEntrance=true;
            Host.Actor.Session.RecordVeldrathFact("pilgrim."+(index+1)+".entry");
            var saved=Host.CaptureSnapshot();saved.sceneId=index==3?PhaseSevenScenes.SanctuaryId:PhaseSevenScenes.LocalDungeonId(index);
            saved.restPointId=index==3?"sanctuary-entry":PhaseSevenScenes.LocalRestId(index);
            saved.referenceWorld=new ReferenceWorldState{sceneId=saved.sceneId,completedEncounters=index==3?Facts.sanctuaryCleared:Facts.Regional.clearedEncounters[index]};
            if(Bootstrap.Instance.TravelCampaign(saved))return true;
            Facts.Regional.sanctuaryRegionalEntrance=prior;return false;
        }
    }
}
