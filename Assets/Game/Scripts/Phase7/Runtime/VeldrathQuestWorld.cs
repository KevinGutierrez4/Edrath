using System;
using System.Collections;
using System.Collections.Generic;
using Edrath.Character;
using Edrath.Core;
using Edrath.Enemies;
using Edrath.Exploration;
using Edrath.Inventory;
using Edrath.Mandate;
using Edrath.SceneFlow;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Edrath.Veldrath
{
    // Content adapter on the existing campaign actor. InventorySession owns all facts and rewards.
    [DefaultExecutionOrder(910)]
    public sealed partial class VeldrathQuestWorld:MonoBehaviour,ICampaignInteraction,Edrath.UI.ICampaignPage
    {
        int Edrath.UI.ICampaignPage.PageSlot=>1;
        string Edrath.UI.ICampaignPage.PageTitle=>"Misiones y diario";
        bool Edrath.UI.ICampaignPage.OpenPage()=>OpenJournal();

        public CanonicalVeldrathDirector Canonical{get;private set;}
        public VeldrathQuestCatalogue Catalogue{get;private set;}
        public InventorySession Session=>Canonical.Host.Actor.Session;
        public bool Ready{get;private set;}
        public string RegionHeading=>null;
        public string Prompt=>!Ready||Canonical.Host.Panel.IsOpen?null:NearestNode()?.label??(NearbySite() is Forage spot?SitePrompt(spot):null);
        public string SceneCode{get;private set;}
        public IReadOnlyDictionary<string,Vector3> NodePositions=>positions;
        readonly Dictionary<string,Vector3> positions=new Dictionary<string,Vector3>();
        readonly Dictionary<string,GameObject> views=new Dictionary<string,GameObject>();
        readonly Dictionary<string,TextMesh> labels=new Dictionary<string,TextMesh>();
        readonly List<VeldrathQuestNode> sceneNodes=new List<VeldrathQuestNode>();
        readonly List<Material> ownedMaterials=new List<Material>();
        InventorySession boundSession;InventoryPanel boundPanel;CharacterVitals boundVitals;
        VeldrathQuestNode currentNode;float nextSync;bool dirty,processing;
        public void Bind(CanonicalVeldrathDirector canonical)
        {
            if(Ready)return;Canonical=canonical;Catalogue=VeldrathQuestCatalogue.Load();
            SceneCode=canonical.LocalDungeonIndex>=0?"d"+canonical.LocalDungeonIndex:canonical.InSanctuary?"d3":"outside";
            foreach(var n in Catalogue.nodes)if(n.scene==SceneCode)sceneNodes.Add(n);
            boundSession=Session;boundPanel=canonical.Host.Panel;boundVitals=canonical.Host.Arena.PlayerVitals;
            boundSession.Changed+=Changed;boundPanel.ContextClosed+=CloseQuestContext;boundVitals.Damaged+=QuestContextDamaged;
            CreateQuestInterface();CreateQuestLocations();CreateFieldWork();Ready=true;(canonical.GetComponent<VeldrathSoundscape>()??canonical.gameObject.AddComponent<VeldrathSoundscape>()).Bind(canonical);canonical.NarrativeJournalOwned=true;SyncExistingCampaign();RefreshQuestContent();BindMurmurs();
        }
        void Changed(){dirty=true;NoticeMurmurs();}
        void QuestContextDamaged(DamageHit hit,float damage)
        {
            
            CancelFieldWork();if(hit.Source==null||!QuestContextOpen)return;
            bool unfinished=Investigating, kiln=currentNode?.id=="p.cremation";
            Canonical.Host.Panel.Close();
            Canonical.World.SetNotice(unfinished?(kiln?"El polen interrumpió la investigación. Ventilá la sala antes de volver.":"Investigación interrumpida. Volvé cuando estés a salvo."):"El peligro interrumpió la lectura. El testimonio queda en el diario.");
        }
        bool Usable=>Ready&&!FieldWorkBusy&&Time.timeScale>0&&Canonical.Host.Arena.PlayerVitals.Alive&&
            !Canonical.Host.Panel.IsOpen&&!Canonical.Host.Arena.Player.InputSuspended&&
            Canonical.Host.Arena.State!=ArenaState.Fighting&&Canonical.Host.Actor.Use.Phase==InventoryUsePhase.Idle&&
            !Canonical.Host.Arena.Player.GetComponent<CharacterActions>().Busy;
        public bool RequirementsMet(string[] facts)
        {foreach(var id in facts)if(!Session.VeldrathFact(id))return false;return true;}
        public bool NodeAvailable(VeldrathQuestNode n)
        {
            bool requirements=RequirementsMet(n.requires)||n.id=="s.secret"&&Session.VeldrathFact("route.sanctuary");
            if(n.scene!=SceneCode||!positions.ContainsKey(n.id)||!requirements||Canonical.Completed<n.minimumEncounters)return false;
            if(n.npc==8&&Session.VeldrathFact("patient.gone"))return false;
            if(n.speaker=="Teren"&&n.scene!="outside"&&(n.npc>=0||n.kind=="rescue")&&(Session.VeldrathFact("teren.alive")||Session.VeldrathFact("teren.gone")))return false;
            if(n.speaker=="Elian"&&n.scene!="outside"&&(Session.VeldrathFact("elian.alive")||Session.VeldrathFact("elian.lost"))&&(n.kind=="npc"||n.kind=="rescue"))return false;
            return true;
        }
        bool NearNode(VeldrathQuestNode n)
        {
            var position=positions[n.id];var player=Canonical.Host.Actor.transform.position;
            if(Vector3.ProjectOnPlane(player-position,Vector3.up).sqrMagnitude>5.3f||Mathf.Abs(player.y-position.y)>2.2f)return false;
            return !Physics.Linecast(player+Vector3.up,position+Vector3.up,Canonical.Host.Arena.Player.Settings.GroundLayers,QueryTriggerInteraction.Ignore);
        }
        VeldrathQuestNode NearestNode()
        {
            VeldrathQuestNode best=null;float score=float.MaxValue;
            foreach(var n in sceneNodes)
            {
                if(!NodeAvailable(n)||!NearNode(n))continue;
                float distance=Vector3.ProjectOnPlane(transform.position-positions[n.id],Vector3.up).sqrMagnitude;
                // Co-located NPC conversations progress from greeting to a newly available consequence.
                if(Session.VeldrathFact(n.eventId))distance+=10;
                if(n.choices.Length>0&&!Session.VeldrathFact("choice."+n.id))distance-=.25f;
                if(distance<score){score=distance;best=n;}
            }
            return best;
        }
        public bool TryInteract(){var node=Ready?NearestNode():null;return node!=null?OpenNode(node.id):Ready&&Gather();}
        public bool OpenNode(string id)
        {
            var n=Array.Find(Catalogue.nodes,x=>x.id==id);
            if(!Usable||n==null||!NodeAvailable(n)||!NearNode(n)||!Canonical.Host.Panel.BeginContext(n.label))return false;
            currentNode=n;journalMode=false;questPanel.gameObject.SetActive(true);
            foreach(string quest in n.accepts)Session.AcceptVeldrathQuest(Catalogue.Find(quest));
            traceStep=0;traceRevision=Session.RestoreRevision;if(n.choices.Length==0&&!WorkPending(n)&&!UnreadTrace(n))Session.RecordVeldrathFact(n.eventId);
            ResolveQuests();ShowNode(n);PlayInteraction(n);return true;
        }
        public bool CanChoose(int index)
        {
            if(Investigating)return index>=0&&index<2&&Session.RestoreRevision==traceRevision&&NodeAvailable(currentNode)&&NearNode(currentNode)&&Canonical.Host.Arena.PlayerVitals.Alive&&Time.timeScale>0;
            if(index==0&&FieldWorkPending)return !FieldWorkBusy&&QuestContextOpen&&NearNode(currentNode)&&Canonical.Host.Arena.PlayerVitals.Alive&&Time.timeScale>0;
            if(currentNode==null||index<0||index>=currentNode.choices.Length||Session.VeldrathFact("choice."+currentNode.id)||
                !Canonical.Host.Panel.IsOpen||Time.timeScale<=0||!Canonical.Host.Arena.PlayerVitals.Alive||!NearNode(currentNode))return false;
            var c=currentNode.choices[index];if(!RequirementsMet(c.requires))return false;
            foreach(var cost in c.costs)if(Session.Count(cost.id)<cost.count)return false;
            if(!Session.CanCommitVeldrathChoice(currentNode,index))return false;
            return !Array.Exists(currentNode.choices,x=>x.resistMandate)||Canonical.Host.Mandate.Session.PendingOrder==null;
        }
        public bool Choose(int index)
        {
            if(Investigating)return InspectTrace(index);
            if(index==0&&FieldWorkPending)return BeginFieldWork();
            if(!CanChoose(index))return false;var node=currentNode;var c=node.choices[index];
            if(Array.Exists(node.choices,x=>x.resistMandate))
            {
                string key="veldrath:order:"+node.id;
                var order=new MandateOrder{Id=key,Mandatory=false,Technical=false,Prompt=node.id=="s.will"?"Entrega una ofrenda al cuenco. Continúa.":"Continúa. No te detengas por el explorador.",
                    ResistAccumulation=8,ResistEffects=new[]{CurseEffect.NumbHands},ObeyConsequence=key+":obey",ResistConsequence=key+":resist",
                    ObeyFeedback="Continúas.",ResistFeedback="Resististe la orden para conservar a un testigo."};
                if(!Canonical.Host.Mandate.Issue(order)||!Canonical.Host.Mandate.Decide(c.resistMandate?MandateChoice.Resist:MandateChoice.Obey))return false;
            }
            if(!Session.CommitVeldrathChoice(node,index)){Canonical.World.SetNotice("Revisa los objetos necesarios y el espacio en la mochila. La decisión sigue pendiente.");return false;}
            ResolveQuests();if(QuestContextOpen&&currentNode==node){ShowNode(node);PlayInteraction(node);}RefreshQuestContent();return true;
        }
        public void SyncExistingCampaign()
        {
            var f=Canonical.Facts;int local=Canonical.LocalDungeonIndex;
            if(local>=0)Session.RecordVeldrathFact("enter"+local);else if(Canonical.InSanctuary)Session.RecordVeldrathFact("enter3");
            if(f.Regional!=null)for(int i=0;i<3;i++)
            {
                for(int step=1;step<=f.Regional.clearedEncounters[i];step++)Session.RecordVeldrathFact("d"+i+".cleared"+step);
                if(f.Regional.clearedEncounters[i]>=3)Session.RecordVeldrathFact("d"+i+".boss");
                if(f.Regional.mechanismProgress[i]==3)Session.RecordVeldrathFact("d"+i+".mechanism");
                if(Session.HasClaimed("campaign:f9:dungeon:"+(i+1)+":secret"))Session.RecordVeldrathFact("d"+i+".secret");
                if(i==1&&f.Regional.mechanismProgress[i]>=1)Session.RecordVeldrathFact("g.firstTruth");
            }
            // These are existing one-time resource/encounter ledgers, not synthetic victories.
            int[] zones={1,2,4,6},resources={1,2,4,6};
            for(int c=0;c<4;c++)
            {
                if(Session.HasClaimed("campaign:f9:resource:"+resources[c]))Session.RecordVeldrathFact("prep"+c+".resource");
                if(((f.Regional?.exteriorEncounterMask??0)&(1<<zones[c]))!=0||Session.HasClaimed("campaign:f9:exterior:"+zones[c]+":cleared"))Session.RecordVeldrathFact("prep"+c+".clear");
            }
            for(int step=1;step<=f.sanctuaryCleared;step++)Session.RecordVeldrathFact("d3.cleared"+step);
            if(f.totemMask==7)Session.RecordVeldrathFact("d3.mechanism");
            if(f.BossDefeated)Session.RecordVeldrathFact("d3.boss");
            if(f.coreClaimed&&Session.HasClaimed(CanonicalVeldrathDirector.CoreReward))Session.RecordVeldrathFact("s.core");
            if(f.Regional?.sanctuaryMemoryRevealed==true)Session.RecordVeldrathFact("s.central");
            if(Session.QuestComplete(CanonicalVeldrathDirector.ApothecaryQuest))Session.RecordVeldrathFact("p.apothecary");
            if(Session.VeldrathFact("teren.abandoned")&&Session.VeldrathFact("d0.boss"))Session.RecordVeldrathFact("teren.gone");
            if(Session.VeldrathFact("patient.abandoned")&&Session.VeldrathFact("d2.boss"))Session.RecordVeldrathFact("patient.gone");
            if(local==1&&Canonical.CurrentWhisper!=null)Session.RecordVeldrathFact("g.voiceRead");
            ResolveQuests();
        }
        void ResolveQuests()
        {
            if(processing)return;processing=true;
            try
            {
                var pending=new List<VeldrathQuestDefinition>();foreach(var q in Catalogue.quests)if(!Session.QuestComplete(q.id))pending.Add(q);
                int count=Session.ResolveVeldrathQuests(Catalogue);
                if(count>0)
                {
                    var tracked=Catalogue.Find(Session.TrackedVeldrathQuest);
                    bool needsNext=tracked==null||tracked.type=="Secreto"&&!JournalNarrativeKnown(tracked)||Session.VeldrathQuestStatus(tracked)==CampaignQuestStatus.Completed||Session.VeldrathQuestStatus(tracked)==CampaignQuestStatus.Locked;
                    var next=needsNext?EffectiveTrackedQuest():tracked;
                    if(needsNext&&next!=null)Session.TrackVeldrathQuest(next);
                    var closed=pending.FindLast(q=>Session.QuestComplete(q.id));bool chapter=closed!=null&&closed.id.EndsWith(":main:8",StringComparison.Ordinal);
                    Canonical.World.SetNotice((chapter?"Capítulo completado · ":"Misión completada · ")+(closed!=null?closed.name:count.ToString())+(next!=null?"\nSiguiente: "+next.name:"\nConsulta los testimonios pendientes en el diario."));
                }
            }
            finally{processing=false;}
        }
        void Update()
        {
            if(!Ready)return;
            if(TickDeath())return;
            TickLine();UpdateMurmurs();ShowBrand(MandateSpeaking);
            if(Canonical.Host.Arena.Player.InputSource is Edrath.InputSystem.GameplayInputReader reader)
            {
                reader.EnableJournalControls();if(reader.ConsumeJournalPressed()){if(QuestContextOpen)Canonical.Host.Panel.Close();else OpenJournal();}
            }
            if(questPanel.gameObject.activeSelf&&!Canonical.Host.Arena.PlayerVitals.Alive)Canonical.Host.Panel.Close();
            if(questPanel.gameObject.activeSelf&&!journalMode&&currentNode!=null&&!NearNode(currentNode))Canonical.Host.Panel.Close();
            if(Time.timeScale<=0||!Canonical.Host.Arena.PlayerVitals.Alive)return;
            if(Time.time>=nextSync){nextSync=Time.time+.25f;SyncExistingCampaign();if(dirty){dirty=false;ResolveQuests();RefreshQuestContent();}}
            ScaleQuestPanel();
        }
        void PlayInteraction(VeldrathQuestNode n)
        {
            if(WorkPending(n)||UnreadTrace(n))return;
            int voice=n.npc>=0?Catalogue.npcs[n.npc].voice:n.chain;
            if(Session.VeldrathFact("lia.released")&&(n.id=="g.sisterA"||n.id=="g.sisterB"))return;
            Edrath.Audio.NpcConversationAudio.For(Canonical.Host.gameObject).Speak(voice,n.text,positions[n.id],()=>this!=null&&currentNode==n&&questPanel.gameObject.activeSelf&&Canonical.Host.Arena.PlayerVitals.Alive);
            foreach(var renderer in views[n.id].GetComponentsInChildren<Renderer>())
                if(renderer is MeshRenderer){var block=new MaterialPropertyBlock();block.SetColor("_BaseColor",new Color(.5f,.7f,.38f));renderer.SetPropertyBlock(block);}
        }
        void OnDestroy()
        {
            if(deathCanvas!=null)Destroy(deathCanvas.gameObject);
            foreach(var place in galleries)if(place!=null)Destroy(place.gameObject);
            if(brand)Destroy(brand);
            if(crag!=null)Destroy(crag);
            CancelFieldWork();if(Canonical!=null)Canonical.NarrativeJournalOwned=false;
            if(boundSession!=null)boundSession.Changed-=Changed;
            if(boundVitals!=null)boundVitals.Damaged-=QuestContextDamaged;
            if(boundPanel!=null){boundPanel.ContextClosed-=CloseQuestContext;if(QuestContextOpen)boundPanel.Close();}
            foreach(var group in groups)if(group.Key!=null)Destroy(group.Key);foreach(var view in consequences)if(view.Value!=null)Destroy(view.Value);
            if(rootShortcutGate!=null)Destroy(rootShortcutGate);if(quarantinedWitness!=null)Destroy(quarantinedWitness);
            if(questCanvas!=null)Destroy(questCanvas.gameObject);foreach(var material in ownedMaterials)if(material!=null)Destroy(material);
        }
    }
    public sealed class VeldrathQuestSceneInstaller:MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]static void Register()
        {SceneManager.sceneLoaded-=Loaded;SceneManager.sceneLoaded+=Loaded;}
        static void Loaded(Scene scene,LoadSceneMode mode)
        {
            if(scene.path!=PhaseSevenScenes.Reference&&scene.path!=PhaseSevenScenes.Sanctuary&&PhaseSevenScenes.LocalDungeonIndex(scene.path)<0)return;
            var owner=new GameObject("VeldrathQuestContentBinding");SceneManager.MoveGameObjectToScene(owner,scene);owner.AddComponent<VeldrathQuestSceneInstaller>();
        }
        IEnumerator Start()
        {
            float end=Time.realtimeSinceStartup+65;VeldrathWorldDirector world=null;
            while(Time.realtimeSinceStartup<end)
            {
                foreach(var root in gameObject.scene.GetRootGameObjects()){world=root.GetComponentInChildren<VeldrathWorldDirector>();if(world!=null)break;}
                if(world!=null&&world.Ready)break;yield return null;
            }
            if(world==null||!world.Ready||world.Canonical==null||!world.Host.IsCampaign)yield break;
            var quests=world.Host.Actor.GetComponent<VeldrathQuestWorld>()??world.Host.Actor.gameObject.AddComponent<VeldrathQuestWorld>();quests.Bind(world.Canonical);
        }
    }
}
