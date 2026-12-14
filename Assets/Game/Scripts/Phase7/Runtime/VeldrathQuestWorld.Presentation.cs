using System;
using System.Collections.Generic;
using Edrath.ArtTests;
using Edrath.Character;
using Edrath.Core;
using Edrath.Inventory;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Edrath.Veldrath
{
    public sealed partial class VeldrathQuestWorld
    {
        readonly Dictionary<GameObject,List<VeldrathQuestNode>> groups=new Dictionary<GameObject,List<VeldrathQuestNode>>();
        readonly Dictionary<GameObject,TextMesh> groupTexts=new Dictionary<GameObject,TextMesh>();
        readonly Dictionary<GameObject,string> displayedMarkers=new Dictionary<GameObject,string>();
        readonly Dictionary<string,GameObject> consequences=new Dictionary<string,GameObject>();
        Material questStone,questSap;
        GameObject rootShortcutGate,quarantinedWitness;
        VeldrathNpcMotionLibrary npcMotions;
        void AddNpcView(GameObject root,RegionalUrbanNpcCatalogue.Entry entry,int npc)
        {
            var plane=new GameObject("QuestNpcBillboard");plane.transform.SetParent(root.transform,false);plane.transform.localScale=Vector3.one*entry.Scale;
            plane.AddComponent<SpriteYBillboard>().Bind(Canonical.Host.Arena.Binding.CameraRig.Output);
            var pivot=new GameObject("GesturePivot");pivot.transform.SetParent(plane.transform,false);
            var leaf=new GameObject("GroundedSprite");leaf.transform.SetParent(pivot.transform,false);
            var body=leaf.AddComponent<SpriteRenderer>();body.sharedMaterial=Canonical.Host.Arena.SpriteMaterial;body.sprite=entry.Art.Frame(0,0);
            var view=root.AddComponent<VeldrathQuestNpcView>();view.World=this;view.Art=entry.Art;view.Body=body;view.Camera=Canonical.Host.Arena.Binding.CameraRig.Output;view.Npc=npc;view.Motion=npcMotions;view.PosePivot=pivot.transform;view.Initialize();
            root.AddComponent<HumanoidVisualGrounding>().Bind(body,entry.Art.Frame(0,0),root.transform);
        }
        Vector3 ResolvePosition(VeldrathQuestNode node)
        {
            var point=new Vector3(node.x,0,node.z);
            if(node.scene=="outside")
            {
                var entrance=VeldrathRegionalLocations.ExteriorXZ(node.chain);var ground=FindAnyObjectByType<VeldrathGround>();
                // Returned witnesses belong in the existing inhabited settlement. The original
                // threshold briefings and investigations retain their authored locations.
                Vector2? home=node.id=="r.returned"?new Vector2(246.6f,32.6f):node.id=="g.returned"?new Vector2(253.6f,35.6f):node.id=="p.returned"||node.id=="p.savedWitness"?new Vector2(248.6f,29.6f):(Vector2?)null;
                point=ground.At(home??entrance+new Vector2(node.x,node.z));
                // Catacombs face west. The old global +X inspection offset was
                // behind the facade and blocked its mandatory access investigation.
                if(node.id=="p.thresholdSurvey")point=Canonical.RegionalEntranceApproachPosition(node.chain,6);
            }
            if(NavMesh.SamplePosition(point+Vector3.up*.4f,out var hit,2,NavMesh.AllAreas))point=hit.position;
            return point;
        }
        void CreateQuestLocations()
        {
            var content=CanonicalVeldrathContent.Active;
            questStone=new Material(content.Stone);questStone.name="QuestStoneRuntime";ownedMaterials.Add(questStone);
            questSap=new Material(content.Sap);questSap.name="QuestSapRuntime";ownedMaterials.Add(questSap);
            var art=Resources.Load<RegionalUrbanNpcCatalogue>("VeldrathQuests/Npcs");
            npcMotions=Resources.Load<VeldrathNpcMotionLibrary>("VeldrathQuests/NpcMotion_v002");
            if(art==null||art.Entries.Length!=Catalogue.npcs.Length)throw new InvalidOperationException("Authored quest NPC bank required.");
            var roots=new Dictionary<string,GameObject>();
            foreach(var n in Catalogue.nodes)
            {
                if(n.scene!=SceneCode)continue;
                var point=ResolvePosition(n);positions.Add(n.id,point);
                string key=n.scene+":"+n.chain+":"+n.x+":"+n.z;
                if(!roots.TryGetValue(key,out var root))
                {
                    root=new GameObject("QuestLocation_"+n.id);SceneManager.MoveGameObjectToScene(root,gameObject.scene);root.transform.position=point;
                    roots.Add(key,root);groups.Add(root,new List<VeldrathQuestNode>());
                    // Distinct readable props use retained materials. Collision remains with the authored map.
                    var kind=n.kind;MakeProp(root.transform,kind);
                    var label=new GameObject("QuestLabel");label.transform.SetParent(root.transform,false);label.transform.localPosition=Vector3.up*(n.npc>=0?2.15f:1.15f);
                    var text=label.AddComponent<TextMesh>();text.text=n.label;text.fontSize=40;text.characterSize=.025f;text.anchor=TextAnchor.MiddleCenter;text.color=new Color32(221,215,176,255);label.AddComponent<CanonicalWorldLabel>();
                    labels.Add(key,text);
                    groupTexts.Add(root,text);
                    if(n.npc>=0)
                    {
                        AddNpcView(root,art.Entries[n.npc],n.npc);
                    }
                }
                views.Add(n.id,root);groups[root].Add(n);
            }
            CreateConsequenceViews(art);
        }
        void MakeProp(Transform parent,string kind)
        {
            if(kind=="npc"||kind=="report"||kind=="rescue")return;
            var baseProp=GameObject.CreatePrimitive(kind=="relic"?PrimitiveType.Cylinder:PrimitiveType.Cube);
            baseProp.name=kind=="echo"?"WhisperMemorial":kind=="mechanism"?"DryStoneLatch":"InscribedQuestStone";
            baseProp.transform.SetParent(parent,false);baseProp.transform.localPosition=Vector3.up*.35f;
            baseProp.transform.localRotation=Quaternion.Euler(0,kind=="echo"?25:0,kind=="mural"?-7:0);
            baseProp.transform.localScale=kind=="relic"?new Vector3(.4f,.18f,.4f):new Vector3(.55f,.7f,.25f);
            baseProp.GetComponent<Renderer>().sharedMaterial=questStone;Destroy(baseProp.GetComponent<Collider>());
            var seal=GameObject.CreatePrimitive(PrimitiveType.Sphere);seal.name="QuestDiscoverySeed";seal.transform.SetParent(parent,false);seal.transform.localScale=Vector3.one*.12f;seal.transform.localPosition=Vector3.up*.8f;
            seal.GetComponent<Renderer>().sharedMaterial=questSap;Destroy(seal.GetComponent<Collider>());
        }
        void CreateConsequenceViews(RegionalUrbanNpcCatalogue art)
        {
            if(SceneCode=="d0")
            {
                // Existing four-metre return loop. The other end remains available after the mural.
                rootShortcutGate=CanonicalSanctuaryGeometry.RootBarrier("StoryRootReturnShortcut",new Vector3(-20,0,26),3.2f,null);
                SceneManager.MoveGameObjectToScene(rootShortcutGate,gameObject.scene);
                var obstacle=rootShortcutGate.AddComponent<NavMeshObstacle>();obstacle.shape=NavMeshObstacleShape.Box;obstacle.center=Vector3.up;obstacle.size=new Vector3(3.2f,2,.8f);obstacle.carving=true;
            }
            if(SceneCode=="d0"||SceneCode=="d1")
            {
                string id=SceneCode=="d0"?"r.teren":"g.elian";
                if(views.TryGetValue(id,out var witness))
                {
                    var cage=CanonicalSanctuaryGeometry.RootBarrier("WitnessRootCage",witness.transform.position,1.2f,null);
                    SceneManager.MoveGameObjectToScene(cage,gameObject.scene);cage.transform.SetParent(witness.transform,true);
                    foreach(var collider in cage.GetComponentsInChildren<Collider>())collider.enabled=false;
                }
            }
            if(SceneCode=="d2")
            {
                quarantinedWitness=new GameObject("QuarantinedSelan");SceneManager.MoveGameObjectToScene(quarantinedWitness,gameObject.scene);quarantinedWitness.transform.position=new Vector3(-13,0,91);
                AddNpcView(quarantinedWitness,art.Entries[8],8);
                var memorial=new GameObject("RestoredGravesNames");SceneManager.MoveGameObjectToScene(memorial,gameObject.scene);memorial.transform.position=positions["p.graves"]+Vector3.up*.9f;
                var names=memorial.AddComponent<TextMesh>();names.text="Anel · Doria\nSus nombres permanecen";names.fontSize=36;names.characterSize=.028f;names.anchor=TextAnchor.MiddleCenter;names.color=new Color32(212,224,174,255);memorial.AddComponent<CanonicalWorldLabel>();consequences.Add("graves.restored",memorial);
            }
            if(SceneCode=="outside")
            {
                var marker=new GameObject("RestoredNamesMemorial");SceneManager.MoveGameObjectToScene(marker,gameObject.scene);
                var ground=FindAnyObjectByType<VeldrathGround>();var p=VeldrathRegionalLocations.ExteriorXZ(3)+new Vector2(0,-20);marker.transform.position=ground.At(p);MakeProp(marker.transform,"mural");
                var label=marker.AddComponent<TextMesh>();label.text="Los nombres vuelven a sus familias";label.fontSize=36;label.characterSize=.023f;label.anchor=TextAnchor.MiddleCenter;marker.AddComponent<CanonicalWorldLabel>();consequences.Add("memorial.open",marker);
            }
        }
        void RefreshQuestContent()
        {
            foreach(var group in groups)
            {
                bool available=false;foreach(var n in group.Value)available|=NodeAvailable(n)||!n.hiddenUntilPrerequisite&&n.npc<0&&n.kind!="rescue";
                var npc=group.Key.GetComponent<VeldrathQuestNpcView>();if(npc!=null)npc.RefreshRescue();
                group.Key.SetActive(available||npc!=null&&npc.IsDeparting);
            }
            foreach(var entry in consequences)entry.Value.SetActive(Session.VeldrathFact(entry.Key));
            if(rootShortcutGate!=null)rootShortcutGate.SetActive(!Session.VeldrathFact("route.root")&&!Session.VeldrathFact("r.secretTotem"));
            if(quarantinedWitness!=null)quarantinedWitness.SetActive(!Session.VeldrathFact("patients.alive")&&!Session.VeldrathFact("patient.saved")&&!Session.VeldrathFact("patient.gone"));
            foreach(string id in new[]{"r.tree","g.sisterA","g.sisterB"})if(views.TryGetValue(id,out var memory))
            {
                var seed=memory.transform.Find("QuestDiscoverySeed");if(seed!=null)seed.gameObject.SetActive(id=="r.tree"?!Session.VeldrathFact("r.treeLost"):!Session.VeldrathFact("lia.released"));
            }
            RefreshFieldWork();UpdateQuestTracker();if(journalMode&&questPanel.gameObject.activeSelf)RefreshJournal();
        }
        void LateUpdate()
        {
            if(!Ready)return;journalLaunch.transform.parent.gameObject.SetActive(!Canonical.Host.Panel.IsOpen);RefreshJournalBinding();RefreshObjectiveGuide();var nearest=NearestNode();
            foreach(var group in groups)
            {
                var text=groupTexts[group.Key];bool close=nearest!=null&&nearest.npc>=0&&views[nearest.id]==group.Key&&Vector3.ProjectOnPlane(transform.position-group.Key.transform.position,Vector3.up).sqrMagnitude<16;
                text.gameObject.SetActive(close&&group.Key.activeSelf);
                if(close)
                {
                    var show=nearest!=null&&views[nearest.id]==group.Key?nearest:group.Value[0];
                    var npc=group.Key.GetComponent<VeldrathQuestNpcView>();if(npc!=null&&npc.IsDeparting){text.text=Catalogue.npcs[npc.Npc].name+"\nRegresa hacia el umbral";continue;}
                    bool tracked=IsTrackedNode(show);
                    string marker=show.id+(tracked?":tracked":"")+(NodeAvailable(show)?":available":"")+":"+Edrath.InputSystem.EdrathControlPreferences.InteractionHint;
                    if(displayedMarkers.TryGetValue(group.Key,out var previous)&&marker==previous)continue;displayedMarkers[group.Key]=marker;
                    text.color=tracked?new Color32(239,207,122,255):new Color32(221,215,176,255);
                    text.text=show.npc>=0?Catalogue.npcs[show.npc].name:"";
                }
            }
        }
        bool IsTrackedNode(VeldrathQuestNode node)
        {
            var q=EffectiveTrackedQuest();if(q==null)return false;
            if(Session.VeldrathQuestStatus(q)==CampaignQuestStatus.Available&&Array.IndexOf(node.accepts,q.id)>=0)return true;
            foreach(var o in q.objectives)if(!Session.VeldrathObjectiveComplete(o)&&Array.IndexOf(o.events,node.eventId)>=0)return true;
            return false;
        }
        public bool NpcTalking(int id)=>currentNode!=null&&currentNode.npc==id&&questPanel!=null&&questPanel.gameObject.activeSelf;
    }
}
