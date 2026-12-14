using System;
using Edrath.Enemies;
using UnityEngine;

namespace Edrath.Veldrath
{
    public sealed partial class CanonicalVeldrathDirector
    {
        public VeldrathExteriorContent ExteriorContent{get;private set;}
        public int ActiveRegionalEncounter{get;private set;}=-1;
        ArenaWave[] exteriorLegacyWaves;EnemyDefinition[] exteriorLegacyProfiles;int exteriorLegacyCheckpoint;
        void InitializeExteriorContent()
        {
            if(InSanctuary||LocalDungeonIndex>=0)return;
            var settlements=Resources.Load<VeldrathSettlementContent>("F9Settlements");
            if(settlements!=null)
            {
                // Reuse the plaza bench as a real campaign rest. Previously the town
                // offered services but its nearest save was back in the old test forest.
                var restOwner=new GameObject("Descanso de la plaza");UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(restOwner,gameObject.scene);
                restOwner.transform.position=At(240.8f,30f);var rest=restOwner.AddComponent<Edrath.Persistence.RestPoint>();rest.BindContext("veldrath-town-plaza",World);
                var points=new System.Collections.Generic.List<Edrath.Persistence.RestPoint>(World.RestPoints);points.Add(rest);World.RestPoints=points.ToArray();
                settlements.Validate();var npcCatalogue=Resources.Load<RegionalUrbanNpcCatalogue>("F9UrbanNpcCatalogue");npcCatalogue?.Validate();
                foreach(var service in settlements.Services)
                {
                    Host.AddWorldSource(service.Id,service.Label,service.Kind,service.Position,service.Visual);
                    if(service.Kind==Edrath.Phase6.ResourceSourceKind.Workbench)continue;
                    var identity=npcCatalogue?.Find(service.Id);if(identity==null)continue;
                    var source=Host.Sources.Find(s=>s.PersistentId==service.Id);var npc=new GameObject("ServiceKeeperPixelArt");npc.transform.SetParent(source.transform,false);npc.transform.localPosition=identity.PresentationOffset;
                    npc.name=identity.Label;npc.transform.localRotation=Quaternion.Euler(0,180,0);
                    var plane=new GameObject("ServiceKeeperBillboardY");plane.transform.SetParent(npc.transform,false);plane.transform.localScale=Vector3.one*identity.Scale;var body=plane.AddComponent<SpriteRenderer>();body.sprite=identity.Art.Frame(0,0);plane.AddComponent<Edrath.ArtTests.SpriteYBillboard>().Bind(Host.Arena.Binding.CameraRig.Output);body.sharedMaterial=Host.Arena.SpriteMaterial;
                    var keeper=npc.AddComponent<RegionalServiceKeeperView>();keeper.Art=identity.Art;keeper.Body=body;keeper.View=Host.Arena.Binding.CameraRig.Output;
                    npc.AddComponent<HumanoidVisualGrounding>().Bind(body,identity.Art.Frame(0,0),npc.transform);
                }
            }
            var life=Resources.Load<UrbanLifeDefinition>("F9CitySliceLife");
            if(life!=null&&GetComponent<UrbanLifeDirector>()==null)gameObject.AddComponent<UrbanLifeDirector>().Initialize(life,Host.Arena.Binding.CameraRig.Output,Host.Actor.transform,Host.Arena.SpriteMaterial);
            ExteriorContent=Resources.Load<VeldrathExteriorContent>("F9ExteriorEncounters");if(ExteriorContent==null)return;
            ExteriorContent.Validate();exteriorLegacyWaves=Host.Arena.Waves;exteriorLegacyProfiles=Host.Arena.Profiles;
            foreach(var resource in ExteriorContent.Resources)
            {
                Host.AddWorldSource(resource.Id,resource.Label,resource.Kind,resource.Position);
                var source=Host.Sources.Find(s=>s.PersistentId==resource.Id);source.Grants=resource.Grants;source.Experience=resource.Experience;source.OneTime=true;
            }
        }
        public bool TryStartRegionalEncounter(int index)
        {
            if(ExteriorContent==null||index<0||index>=ExteriorContent.Zones.Length||ActiveRegionalEncounter>=0||!Usable||Host.Arena.State==ArenaState.Fighting)return false;
            var zone=ExteriorContent.Zones[index];if(((Facts.Regional?.exteriorEncounterMask??0)&1<<index)!=0||Vector3.ProjectOnPlane(Host.Actor.transform.position-zone.Centre,Vector3.up).sqrMagnitude>64)return false;
            exteriorLegacyCheckpoint=Completed;
            var waves=new ArenaWave[2+ExteriorContent.Zones.Length];Array.Copy(exteriorLegacyWaves,waves,2);
            for(int i=0;i<ExteriorContent.Zones.Length;i++)waves[i+2]=new ArenaWave{Label=ExteriorContent.Zones[i].Label,Enemies=ExteriorContent.Zones[i].Enemies};
            Host.Arena.Waves=waves;Host.Arena.Profiles=ExteriorContent.Profiles;ActiveRegionalEncounter=index;
            if(Host.Arena.RestoreEncounterCheckpoint(2+index)&&Host.Arena.StartNextWave()){World.SetNotice(zone.Label+" · nivel sugerido "+zone.SuggestedLevel);return true;}
            ResetExteriorEncounter();return false;
        }
        EnemyDefinition huntProfile;
        string huntClaim;
        internal bool StartHunt(int number,string species,string title,int level,string key,Vector3 centre)
        {
            if(ExteriorContent==null||number<0||number>=5||ActiveRegionalEncounter>=0||!Usable||
               Host.Arena.State==ArenaState.Fighting||Host.Actor.Session.HasClaimed(key)||
               (Host.Actor.transform.position-centre).sqrMagnitude>9)return false;
            var source=Array.Find(ExteriorContent.Profiles,p=>p.Id=="veldrath:"+species);
            if(source==null)return false;
            var player=Host.Actor.transform.position;
            Vector3 spawn=centre;
            bool found=false;
            for(int n=0;n<16;n++){
                var pos=centre+Quaternion.Euler(0,n*22.5f,0)*Vector3.back*5;
                if(!UnityEngine.AI.NavMesh.SamplePosition(pos,out var hit,1.5f,UnityEngine.AI.NavMesh.AllAreas)||
                   (player-hit.position).sqrMagnitude<12||UnityEngine.AI.NavMesh.Raycast(centre,hit.position,out _,UnityEngine.AI.NavMesh.AllAreas)||
                   Physics.Linecast(player+Vector3.up,hit.position+Vector3.up,Host.Arena.Player.Settings.GroundLayers,QueryTriggerInteraction.Ignore))continue;
                spawn=hit.position;found=true;break;
            }
            if(!found)return false;
            huntProfile=Instantiate(source);
            huntProfile.Vitals=Instantiate(source.Vitals);
            huntProfile.Vitals.MaximumHealth*=1.55f;
            huntProfile.Category=EnemyCategory.Miniboss;
            huntProfile.DisplayName=title;huntProfile.Level=level;
            huntProfile.PatrolOffsets=Array.Empty<Vector3>();huntProfile.PatrolWaits=Array.Empty<float>();
            huntProfile.SightRange=Mathf.Max(11,huntProfile.SightRange);
            huntProfile.KeepSightRange=Mathf.Max(14,huntProfile.KeepSightRange);
            huntProfile.LeashRadius=Mathf.Max(20,huntProfile.LeashRadius);
            huntProfile.Coins=6+number;huntProfile.Experience=16+number*2;
            huntProfile.BasicMaterials=1;huntProfile.EliteMaterials=0;huntProfile.BossMaterials=0;
            HuntBestiary.Prepare(huntProfile,number);
            huntProfile.Validate();
            exteriorLegacyCheckpoint=Completed;
            huntClaim=key;ActiveRegionalEncounter=ExteriorContent.Zones.Length+number;
            // Stable wave numbers outside the eight authored encounters keep reward keys distinct.
            int slot=2+ActiveRegionalEncounter;
            var wave=new ArenaWave{Label=title,Enemies=new[]{new EnemySpawn{
                Role=huntProfile.Role,DefinitionId=huntProfile.Id,Position=spawn,Yaw=Quaternion.LookRotation(player-spawn).eulerAngles.y}}};
            var waves=new ArenaWave[slot+1];Array.Copy(exteriorLegacyWaves,waves,2);
            for(int n=2;n<slot;n++)waves[n]=new ArenaWave{Label="Reserva",Enemies=Array.Empty<EnemySpawn>()};
            waves[slot]=wave;
            Host.Arena.Profiles=new[]{huntProfile};Host.Arena.Waves=waves;
            if(Host.Arena.RestoreEncounterCheckpoint(slot)&&Host.Arena.StartNextWave()){
                World.SetNotice(title+" · Minijefe · Nv. "+level);return true;
            }
            ResetExteriorEncounter();return false;
        }
        void ReleaseHunt()
        {
            huntClaim=null;
            if(huntProfile==null)return;
            HuntBestiary.Release(huntProfile.DirectionalArt);
            Destroy(huntProfile.Vitals);Destroy(huntProfile);huntProfile=null;
        }
        void ResetExteriorEncounter()
        {
            if(ActiveRegionalEncounter<0)return;
            ActiveRegionalEncounter=-1;Host.Arena.Waves=exteriorLegacyWaves;Host.Arena.Profiles=exteriorLegacyProfiles;Host.Arena.RestoreEncounterCheckpoint(exteriorLegacyCheckpoint);ReleaseHunt();
        }
        static readonly string[] watchNodes={"r.trail","g.edgevoice","p.resin","s.routeMark"};
        static readonly string[] watchBrief={"r.brief","g.brief","p.brief","s.brief"};
        static readonly string[] watchDone={"r.routeMarked","g.routeMarked","p.resinSealed","s.anchorSecured"};
        static readonly string[] watchLabels={"Huellas junto al mojón","La voz entre los helechos","El brote de la resina","Custodios del último testimonio"};
        static readonly int[][] watchPacks={new[]{0},new[]{0,1},new[]{1,0},new[]{0,1}};
        static readonly int[] packSources={0,2,4,7};
        bool StartQuestWatch()
        {
            var q=Host.Actor.GetComponent<VeldrathQuestWorld>();
            if(q==null||!q.Ready||q.SceneCode!="outside")return false;
            var player=Host.Actor.transform.position;
            for(int i=0;i<4;i++){
                if(!q.NodePositions.TryGetValue(watchNodes[i],out var at)||(player-at).sqrMagnitude>49||
                    !q.Session.VeldrathFact(watchBrief[i]))continue;
                string key="veldrath:watch:"+i;
                bool repeat=q.Session.HasClaimed(key)||q.Session.VeldrathFact(watchDone[i]);
                if(repeat){
                    if(q.Session.PatrolCycle==0)continue;
                    key+=":"+q.Session.PatrolCycle;
                    if(q.Session.HasClaimed(key))continue;
                }
                var pack=new EnemySpawn[watchPacks[i].Length+(repeat?1:0)];
                int found=0;
                for(int n=0;n<24&&found<pack.Length;n++){
                    var sample=at+Quaternion.Euler(0,137.5f*n,0)*Vector3.forward*6;
                    if(!UnityEngine.AI.NavMesh.SamplePosition(sample,out var hit,1.8f,UnityEngine.AI.NavMesh.AllAreas)||
                        (player-hit.position).sqrMagnitude<14||(player-hit.position).sqrMagnitude>71||
                        (found>0&&(pack[0].Position-hit.position).sqrMagnitude<9)||(found>1&&(pack[1].Position-hit.position).sqrMagnitude<9)||
                        UnityEngine.AI.NavMesh.Raycast(player,hit.position,out _,UnityEngine.AI.NavMesh.AllAreas)||
                        Physics.Linecast(player+Vector3.up,hit.position+Vector3.up,Host.Arena.Player.Settings.GroundLayers,QueryTriggerInteraction.Ignore))continue;
                    var template=ExteriorContent.Zones[packSources[i]].Enemies[watchPacks[i][found%watchPacks[i].Length]];
                    var extra=repeat&&found==pack.Length-1?Array.Find(ExteriorContent.Profiles,p=>p.Id=="veldrath:"+new[]{"lobo-corrupto","espora-saltarina","guardian-corteza","druida-marchito"}[i]):null;
                    pack[found++]=new EnemySpawn{Role=extra!=null?extra.Role:template.Role,DefinitionId=extra!=null?extra.Id:template.DefinitionId,Position=hit.position,Yaw=Quaternion.LookRotation(player-hit.position).eulerAngles.y};
                }
                if(found!=pack.Length)continue;
                exteriorLegacyCheckpoint=Completed;
                ActiveRegionalEncounter=ExteriorContent.Zones.Length+5+i;
                int slot=2+ActiveRegionalEncounter;
                var waves=new ArenaWave[slot+1];Array.Copy(exteriorLegacyWaves,waves,2);
                for(int k=2;k<slot;k++)waves[k]=new ArenaWave{Label="Reserva",Enemies=Array.Empty<EnemySpawn>()};
                waves[slot]=new ArenaWave{Label=(repeat?"Rastro · ":"")+watchLabels[i],Enemies=pack};
                huntClaim=key;
                Host.Arena.Waves=waves;Host.Arena.Profiles=ExteriorContent.Profiles;
                if(Host.Arena.RestoreEncounterCheckpoint(slot)&&Host.Arena.StartNextWave()){
                    World.SetNotice(watchLabels[i]);return true;
                }
                ResetExteriorEncounter();return false;
            }
            return false;
        }
        void TickExteriorEncounters()
        {
            if(ExteriorContent==null)return;
            if(ActiveRegionalEncounter>=0)
            {
                if(!Usable||Host.Arena.EnemiesAlive>0||Host.Arena.State==ArenaState.Fighting)return;
                        if(huntClaim!=null){
                    if(Host.Arena.State!=ArenaState.Victory)return;
                    if(!Host.Actor.Session.HasClaimed(huntClaim)&&!Host.Actor.Session.Claim(huntClaim,0,Array.Empty<Edrath.Inventory.ItemStack>()))return;
                    bool road=huntClaim.StartsWith("veldrath:road:",StringComparison.Ordinal);bool patrol=huntClaim.StartsWith("veldrath:watch:",StringComparison.Ordinal);ResetExteriorEncounter();World.SetNotice(road?"Camino despejado":patrol?"Sendero despejado · Podés continuar la investigación":"Guarida despejada · Recogé el botín en el paraje");return;
                }
                int index=ActiveRegionalEncounter;var zone=ExteriorContent.Zones[index];
                if(!Host.Actor.Session.HasClaimed(zone.Id+":cleared")&&!Host.Actor.Session.Claim(zone.Id+":cleared",zone.CompletionExperience,Array.Empty<Edrath.Inventory.ItemStack>()))return;
                Facts.EnableRegionalCampaign();Facts.Regional.exteriorEncounterMask|=1<<index;ResetExteriorEncounter();World.SetNotice(zone.Label+" despejado · +"+zone.CompletionExperience+" EXP");return;
            }
            if(!AutomaticEncounters||!Usable||Host.Arena.State==ArenaState.Fighting)return;
            if(StartQuestWatch())return;for(int i=0;i<ExteriorContent.Zones.Length;i++)if(TryStartRegionalEncounter(i))break;
        }
    }
}
