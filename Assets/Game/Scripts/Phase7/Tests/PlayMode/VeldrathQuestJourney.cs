using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.Character;
using Edrath.Core;
using Edrath.Enemies;
using Edrath.InputSystem;
using Edrath.Inventory;
using Edrath.Persistence;
using Edrath.SceneFlow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath.Tests
{
    public sealed class VeldrathQuestJourney
    {
        sealed class Driver:IGameplayInputSource
        {public Vector2 Move;public Vector3 Aim=Vector3.forward;public InputCommand Press;public GameplayInputFrame Frame=>new GameplayInputFrame(Move,Aim,Press);public InputCommand ConsumePressed(){var p=Press;Press=InputCommand.None;return p;}}
        [Serializable]sealed class Entry{public string action,node,scene;public int completed,xp;public Vector3 point;}
        [Serializable]sealed class Evidence{public bool checkpointFixtures,actualGuardianCombat;public List<Entry> timeline;}
        readonly Driver driver=new Driver();readonly List<Entry> timeline=new List<Entry>();readonly HashSet<string> visited=new HashSet<string>();
        readonly List<string> consoleErrors=new List<string>();
        VeldrathWorldDirector world;VeldrathQuestWorld quests;string priorRoot,priorAppearance,root;bool actualCombatScope;
        CanonicalVeldrathDirector C=>world.Canonical;
        Edrath.Phase6.InventoryDemoHost Host=>world.Host;
        IEnumerator Wait(Func<bool> ready,string label,float timeout=180)
        {float end=Time.realtimeSinceStartup+timeout;while(!ready()){Assert.That(Time.realtimeSinceStartup,Is.LessThan(end),label);yield return null;}}
        void Record(string action,string id="")
        {
            timeline.Add(new Entry{action=action,node=id,scene=quests.SceneCode,completed=quests.Catalogue.quests.Count(q=>quests.Session.QuestComplete(q.id)),xp=quests.Session.Experience,point=Host.Actor.transform.position});
            File.WriteAllText(root+"/Timeline.json",JsonUtility.ToJson(new Evidence{checkpointFixtures=true,actualGuardianCombat=actualCombatScope,timeline=timeline},true));
        }
        void ConsoleMessage(string message,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)consoleErrors.Add(type+": "+message+"\n"+stack);}
        IEnumerator WorldReady(string scene)
        {
            yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();quests=Object.FindAnyObjectByType<VeldrathQuestWorld>();return world!=null&&world.Ready&&world.Canonical!=null&&quests!=null&&quests.Ready&&world.gameObject.scene.path==scene&&!Bootstrap.Instance.Scenes.IsLoading;},"Quest content binding in "+scene);
            C.AutomaticEncounters=false;var orbit=Host.Arena.Binding.OrbitControl;orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;Host.Arena.Player.BindInput(driver,null);driver.Move=Vector2.zero;driver.Press=InputCommand.None;
            yield return Wait(()=>!Host.Arena.Player.InputSuspended&&!Host.Arena.Player.GetComponent<CharacterActions>().Busy,"Controls after content binding");
            Record("world-ready");
        }
        int previousMip;
        [UnitySetUp]public IEnumerator Setup()
        {
            previousMip=QualitySettings.globalTextureMipmapLimit;if(Environment.GetEnvironmentVariable("EDRATH_LOW_MEMORY")=="1")QualitySettings.globalTextureMipmapLimit=2;
            priorRoot=Bootstrap.TestPersistenceRoot;priorAppearance=AppearanceProfileStore.TestRoot;
            root=Path.Combine(Environment.GetEnvironmentVariable("EDRATH_VELDRATH_QUEST_EVIDENCE")??"Docs/VeldrathQuests_20261209/Evidence","Journey-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);
            consoleErrors.Clear();Application.logMessageReceived+=ConsoleMessage;
            Bootstrap.TestPersistenceRoot=root;AppearanceProfileStore.TestRoot=root;Time.timeScale=1;CanonicalVeldrathContent.UseHistoricalReferenceHarness=false;timeline.Clear();visited.Clear();actualCombatScope=false;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));
            yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Object.FindAnyObjectByType<Edrath.UI.MainMenuView>()!=null,"Boot normal menu");
            Assert.That(Bootstrap.Instance.BeginCampaign(),Is.True);yield return WorldReady(PhaseSevenScenes.Reference);
        }
        IEnumerator Stand(Vector3 point)
        {
            driver.Move=Vector2.zero;driver.Press=InputCommand.None;Host.Arena.Player.Teleport(point+Vector3.up*.035f,Quaternion.identity);Physics.SyncTransforms();yield return null;yield return null;
        }
        IEnumerator ApproachLegacy(Vector3 point)
        {
            yield return Wait(()=>!Host.Arena.Player.GetComponent<CharacterActions>().Busy,"Action recovery");
            yield return Stand(point+Vector3.back*1.3f);
            bool arrivalHit=Host.Arena.Player.GetComponent<CharacterActions>().Busy;
            yield return Wait(()=>!Host.Arena.Player.GetComponent<CharacterActions>().Busy,"Hit recovery after reaching legacy interaction");
            if(arrivalHit)Record("legacy-arrival-hit-recovery",point.ToString());
        }
        bool PollenValveWithDiagnostics(int index)
        {
            var point=C.TotemPositions[index];var player=Host.Actor.transform.position;
            bool covered=Physics.Linecast(player+Vector3.up,point+Vector3.up+Vector3.ProjectOnPlane(player-point,Vector3.up).normalized*.65f,out var hit,Host.Arena.Player.Settings.GroundLayers,QueryTriggerInteraction.Ignore);
            var actions=Host.Arena.Player.GetComponent<CharacterActions>();
            string state="valve="+index+" action="+actions.Action+" busy="+actions.Busy+" alive="+Host.Arena.PlayerVitals.Alive+" health="+Host.Arena.PlayerVitals.Health.Value+" modal="+Host.Panel.IsOpen+" inputSuspended="+Host.Arena.Player.InputSuspended+" distance="+Vector3.Distance(player,point)+" covered="+covered+" blocker="+(covered?hit.collider.name:"")+" completed="+C.Completed;
            bool result=C.InteractSpecial();File.AppendAllText(root+"/PollenValveDiagnostics.txt",state+" result="+result+" airflow="+C.Facts.Regional.airflowMask+" progress="+C.Facts.Regional.mechanismProgress[2]+"\n");return result;
        }
        IEnumerator ReadNode(VeldrathQuestNode node,int preferredChoice=-1)
        {
            var point=quests.NodePositions[node.id];bool opened=false;
            yield return Wait(()=>!Host.Panel.IsOpen&&!Host.Arena.Player.GetComponent<CharacterActions>().Busy&&!Host.Arena.Player.InputSuspended,"Recover before "+node.id);
            for(int i=0;i<8&&!opened;i++)
            {
                Assert.That(Host.Arena.PlayerVitals.Alive,Is.True,"Read driver cannot interact after death: "+node.id);
                yield return Wait(()=>!Host.Arena.Player.GetComponent<CharacterActions>().Busy,"Hit recovery between approach attempts "+node.id);
                var desired=point+Quaternion.Euler(0,i*45,0)*Vector3.back*1.25f;
                if(NavMesh.SamplePosition(desired,out var hit,1,NavMesh.AllAreas))desired=hit.position;
                yield return Stand(desired);
                // The route fixture teleports between rooms. Wait out the actual residual
                // poison after ventilation, rather than requiring a lucky tick-free frame.
                if(node.id=="p.sample"||node.id=="p.stabilize"||node.id=="p.cremation")yield return Wait(()=>!Host.Arena.Player.GetComponent<CombatStatusReceiver>().Poisoned,"Residual poison expires in the ventilated room "+node.id,6);
                yield return Wait(()=>!Host.Arena.Player.GetComponent<CharacterActions>().Busy,"Poison/hit recovery before reading "+node.id);opened=quests.OpenNode(node.id);
            }
            Assert.That(opened,Is.True,"Actual distance/line-of-sight interaction unavailable: "+node.id+" at "+point+" player "+Host.Actor.transform.position);
            Assert.That(Host.Arena.Player.InputSuspended,Is.True);Assert.That(Cursor.visible,Is.True);
            if(quests.Investigating){
                if(node.id=="r.seal"||node.id=="g.silk"||node.id=="p.cremation"||node.id=="s.inscription"){
                    yield return new WaitForSecondsRealtime(1.1f);yield return CaptureQuestUi("Trace-"+node.id);
                }
                SolveTrace(quests,node.id);Record("investigation",node.id);
            }
            if(quests.FieldWorkPending)
            {
                Assert.That(quests.Session.VeldrathFact(node.eventId),Is.False,"Reading does not perform the operation");CaptureWork(node.id,"Before");Assert.That(quests.Choose(0),Is.True,"Confirm physical operation "+node.id);Assert.That(quests.Choose(0),Is.False,"Duplicate operation rejected");
                yield return Wait(()=>!quests.FieldWorkBusy,"Physical operation "+node.id,6);Assert.That(quests.Session.VeldrathFact(node.eventId),Is.True,node.id);Assert.That(quests.FieldWorkViews[node.id].Progress,Is.EqualTo(1));CaptureWork(node.id,"After");Record("physical-operation",node.id);
            }
            else Assert.That(quests.DisplayedText,Does.Contain(node.text));
            if(node.choices.Length>0&&!quests.Session.VeldrathFact("choice."+node.id))
            {
                if(preferredChoice>=0)Assert.That(quests.CanChoose(preferredChoice),Is.True,"Requested branch is genuinely available: "+node.id);
                int index=preferredChoice>=0&&quests.CanChoose(preferredChoice)?preferredChoice:-1;for(int i=0;i<node.choices.Length&&index<0;i++)if(quests.CanChoose(i)){index=i;break;}
                if(index>=0){Assert.That(quests.Choose(index),Is.True,node.id);Assert.That(quests.Choose(index),Is.False,"No duplicate branch");}
            }
            visited.Add(node.id);Record("interaction",node.id);Host.Panel.Close();yield return null;
        }
        internal static void SolveTrace(VeldrathQuestWorld quests,string id)
        {
            int first,second;
            switch(id){
                case "r.seal": first=1;second=0;break;
                case "r.offering": first=0;second=1;break;
                case "r.secretTotem": first=0;second=0;break;
                case "g.silk": first=1;second=1;break;
                case "g.sisterB": first=0;second=1;break;
                case "g.hideoutRemains": first=1;second=0;break;
                case "p.cremation": first=1;second=0;break;
                case "p.pageB": first=0;second=0;break;
                case "p.margin": first=1;second=1;break;
                case "s.inscription": first=1;second=0;break;
                case "s.child": first=0;second=1;break;
                case "s.secret": first=0;second=1;break;
                default:Assert.Fail("Unexpected investigation "+id);return;
            }
            Assert.False(quests.Session.VeldrathFact(id));
            Assert.False(quests.Choose(2));
            Assert.True(quests.Choose(1-first),"First clue "+id);
            Assert.False(quests.Session.VeldrathFact(id));
            Assert.True(quests.Choose(first));
            Assert.True(quests.Choose(1-second));
            Assert.False(quests.Session.VeldrathFact(id));
            Assert.True(quests.Choose(second));
            Assert.True(quests.Session.VeldrathFact(id));
            Assert.False(quests.Choose(second));
        }
        void CaptureWork(string id,string moment)
        {
            if(!quests.FieldWorkViews.TryGetValue(id,out var view))return;var camera=Host.Arena.Binding.CameraRig.Output;var brain=camera.GetComponent("CinemachineBrain") as Behaviour;bool enabled=brain!=null&&brain.enabled;if(brain!=null)brain.enabled=false;
            var position=camera.transform.position;var rotation=camera.transform.rotation;float fov=camera.fieldOfView;bool ortho=camera.orthographic;
            try{camera.orthographic=false;camera.fieldOfView=72;camera.transform.position=Host.Actor.transform.position+Vector3.up*2.15f;camera.transform.LookAt(view.transform.position+Vector3.up*.55f);VeldrathCapture.Render(camera,root+"/"+id.Replace('.','-')+"-"+moment+".png",1280,720);}
            finally{camera.transform.SetPositionAndRotation(position,rotation);camera.fieldOfView=fov;camera.orthographic=ortho;if(brain!=null)brain.enabled=enabled;}
        }
        [UnityTest]public IEnumerator PathWatchCombat()=>WatchAt(0);
        [UnityTest]public IEnumerator PathWatchGrove()=>WatchAt(1);
        [UnityTest]public IEnumerator PathWatchPollen()=>WatchAt(2);
        [UnityTest]public IEnumerator PathWatchSanctuary()=>WatchAt(3);
        [UnityTest]public IEnumerator RenewTrail()=>WatchAt(0,true);
        [UnityTest]public IEnumerator RenewGrove()=>WatchAt(1,true);
        [UnityTest]public IEnumerator RenewPollen()=>WatchAt(2,true);
        [UnityTest]public IEnumerator RenewSanctuary()=>WatchAt(3,true);
        IEnumerator WatchAt(int i,bool renewal=false)
        {
            yield return ReadNode(quests.Catalogue.nodes.First(n=>n.id=="r.alda"));
            var ids=new[]{"r.trail","g.edgevoice","p.resin","s.routeMark"};
            var facts=new[]{"r.brief","g.brief","p.brief","s.brief"};
            {
                if(i>0)quests.Session.RecordVeldrathFact(facts[i]);
                if(renewal){
                    Assert.IsTrue(quests.Session.Claim("veldrath:watch:"+i,0,Array.Empty<ItemStack>()));
                    quests.Session.RenewPatrol();
                }
                var point=quests.NodePositions[ids[i]];
                yield return Stand(point+Vector3.back);
                C.AutomaticEncounters=true;
                yield return Wait(()=>Host.Arena.State==ArenaState.Fighting&&Host.Arena.EnemiesAlive>0,"Watch "+ids[i],6);
                Assert.AreEqual(C.ExteriorContent.Zones.Length+5+i,C.ActiveRegionalEncounter);
                Assert.False(world.RestPanel.Routes());
                if(renewal)Assert.AreEqual(i==0?2:3,Host.Arena.Waves[Host.Arena.WaveIndex].Enemies.Length);
                int before=quests.Session.FindSerial,coins=quests.Session.Count("material.coins"),xp=quests.Session.Experience;
                Record("patrol-start",ids[i]);
                yield return new WaitForSecondsRealtime(.45f);
                VeldrathCapture.Render(Host.Arena.Binding.CameraRig.Output,root+(renewal?"/Rastro":"/Patrol")+i+".png",1280,720);
                if(i==0){
                    float next=0,until=Time.realtimeSinceStartup+60;
                    while(Host.Arena.EnemiesAlive>0){
                        Assert.True(Host.Arena.PlayerVitals.Alive);
                        Assert.Less(Time.realtimeSinceStartup,until);
                        var foe=Host.Arena.Actors.First(x=>x!=null&&x.Vitals.Alive);
                        var delta=Vector3.ProjectOnPlane(foe.transform.position-Host.Actor.transform.position,Vector3.up);
                        driver.Aim=delta.normalized;driver.Move=delta.magnitude>1.3f?new Vector2(delta.x,delta.z).normalized:Vector2.zero;
                        if(Time.time>=next){driver.Press=InputCommand.AttackBasic;next=Time.time+.48f;}
                        yield return null;
                    }
                    driver.Move=Vector2.zero;driver.Press=InputCommand.None;
                    yield return Wait(()=>C.ActiveRegionalEncounter<0,"Watch reward",10);
                    Assert.True(quests.Session.HasClaimed("veldrath:watch:0"));
                    Assert.AreEqual(before+(renewal?2:1),quests.Session.FindSerial);
                    if(renewal){
                        Assert.AreEqual(coins,quests.Session.Count("material.coins"));
                        Assert.AreEqual(xp,quests.Session.Experience);
                        Assert.True(quests.Session.HasClaimed("veldrath:watch:0:1"));
                    }
                    Record("patrol-win",ids[i]);
                    yield return Stand(point+Vector3.back);yield return new WaitForSeconds(.6f);
                    Assert.AreEqual(-1,C.ActiveRegionalEncounter);
                }
                else {Assert.AreEqual(renewal?3:2,Host.Arena.EnemiesAlive);}
                C.AutomaticEncounters=false;
            }
        }

        [UnityTest] public IEnumerator VeldrathWays()
        {
            var rest=world.RestPanel;
            var map=Host.Actor.GetComponent<Edrath.Atlas.AtlasSceneBinding>();
            yield return Wait(()=>rest!=null&&rest.Exterior&&map!=null&&map.Ready,"Map ready",15);
            var plaza=world.RestPoints.First(p=>p.Id=="veldrath-town-plaza");
            yield return Stand(plaza.transform.position);
            Assert.True(rest.Open(plaza));Assert.True(rest.Discovered(0));Assert.True(rest.Routes());
            Assert.False(rest.SelectStop(1));rest.Close();yield return null;
            for(int i=0;i<4;i++){
                var p=world.RestPoints.First(x=>x.Id==VeldrathRegionalLocations.EntranceRestId(i));
                yield return Stand(p.transform.position);
                Assert.True(rest.Open(p),"Open "+i);Assert.True(rest.Discovered(i+1));rest.Close();yield return null;
            }
            yield return Stand(plaza.transform.position);
            Assert.True(world.TryRest(plaza,out var error),error);
            var checkpoint=Host.CheckpointId;
            var save=Host.Saves.Load();Assert.True(save.Success);
            var savedFacts=save.Data.inventory;
            for(int i=1;i<=5;i++){
                int slot=i%5;
                Assert.True(map.Open());yield return null;
                if(i==1)yield return CaptureQuestUi("TravelAtlas");
                Assert.True(map.Panel.MapStopScreen(slot,out var screen),"Visible icon "+slot);
                Assert.True(map.Panel.AimLocalMap(screen));Assert.AreEqual(slot,map.Panel.AimedStop);
                if(i==1)yield return CaptureQuestUi("TravelAtlasTarget");
                Assert.True(map.Panel.ChooseMapStop(),"Map icon to confirmation");yield return null;
                Assert.True(rest.Browsing);
                if(i==1)yield return CaptureQuestUi("TravelList");
                Assert.True(rest.Travel(),"Travel "+slot);yield return null;
                var destination=slot==0?plaza:world.RestPoints.First(x=>x.Id==VeldrathRegionalLocations.EntranceRestId(slot-1));
                Assert.Less(Vector3.Distance(Host.Actor.transform.position,destination.transform.position),2.2f);
                Assert.False(Host.Arena.Player.InputSuspended);Assert.AreEqual(checkpoint,Host.CheckpointId);
                Record("viaje",destination.Id);
            }
            quests.Session.Restore(savedFacts);
            for(int i=0;i<5;i++)Assert.True(rest.Discovered(i),"Persist "+i);
            string[][] paths={new[]{"r.alda","r.trail","r.iria","r.routeMark"},new[]{"g.mara","g.edgevoice","g.routeMark"},new[]{"p.maela","p.resin","p.resinSeal"},new[]{"s.alda","s.routeMark"}};
            foreach(var ids in paths){
                float total=0;
                for(int i=1;i<ids.Length;i++){
                    var path=new NavMeshPath();
                    var from=quests.NodePositions[ids[i-1]];var to=quests.NodePositions[ids[i]];
                    bool ok=NavMesh.CalculatePath(from,to,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete;
                    float len=0;var points=path.corners;for(int k=1;k<points.Length;k++)len+=Vector3.Distance(points[k-1],points[k]);
                    File.AppendAllText(root+"/Routes.txt",ids[i-1]+" -> "+ids[i]+" nav="+ok+" path="+len+" direct="+Vector3.Distance(from,to)+"\n");
                    Assert.True(ok,ids[i]);total+=len;
                }
                Assert.Less(total,110f,ids[0]);
            }
        }
        [UnityTest]public IEnumerator LivingConsequencesAndConversation()
        {
            var gates=Object.FindAnyObjectByType<DungeonThresholdPresentation>();
            yield return Wait(()=>gates!=null&&gates.Ready,"Exterior",15);
            var at=quests.NodePositions["r.alda"];
            yield return ApproachLegacy(at);Assert.True(quests.OpenNode("r.alda"));
            yield return new WaitForSecondsRealtime(1.2f);yield return CaptureQuestUi("Alda");
            Host.Panel.Close();yield return Wait(()=>quests.MandateSpeaking,"Voice",8);
            yield return new WaitForSecondsRealtime(.4f);yield return CaptureQuestUi("Marca");
            yield return Wait(()=>!quests.MandateSpeaking,"Release",9);
            var n=quests.Catalogue.nodes.Single(o=>o.id=="r.readyReport");
            foreach(var f in n.requires)quests.Session.RecordVeldrathFact(f);
            yield return ApproachLegacy(quests.NodePositions[n.id]);Assert.True(quests.OpenNode(n.id));
            yield return new WaitForSecondsRealtime(1.2f);yield return CaptureQuestUi("Eleccion");
            Assert.True(quests.Choose(0));Host.Panel.Close();
            var terrain=Object.FindAnyObjectByType<VeldrathGround>();
            var cam=Host.Arena.Binding.CameraRig.Output;
            var brain=cam.GetComponent("CinemachineBrain") as Behaviour;
            var town=terrain.At(new Vector2(250,32));
            IEnumerator Shot(string label,Vector3 focus,Vector3 offset){
                bool enabled=brain&&brain.enabled;if(brain)brain.enabled=false;
                var pos=cam.transform.position;var rot=cam.transform.rotation;
                try{
                    cam.transform.position=focus+offset;cam.transform.LookAt(focus);
                    VeldrathCapture.Render(cam,root+"/"+label+".png",1280,720);
                }finally{cam.transform.SetPositionAndRotation(pos,rot);if(brain)brain.enabled=enabled;}
                yield return null;
            }
            yield return Stand(town);yield return new WaitForSecondsRealtime(.75f);
            yield return Shot("Plaza-antes",town+Vector3.up,new Vector3(0,5,-11));
            foreach(var fact in new[]{"teren.alive","elian.alive","patients.alive","pledge.thread","pledge.cloth"})quests.Session.RecordVeldrathFact(fact);
            for(int i=0;i<4;i++){
                var gate=gates.Entries[i];
                yield return Stand(C.RegionalEntranceApproachPosition(i,10));yield return new WaitForSecondsRealtime(.7f);
                var old=gates.transform.Find("Cuenca monumental D"+(i+1));Assert.IsNotNull(old);
                var eye=gate.Outward*16+Vector3.up*2;
                yield return Shot("D"+i+"-antes",gate.Portal+Vector3.up*2,eye);
                quests.Session.RecordVeldrathFact("d"+i+".boss");
                yield return Wait(()=>old==null,"Restored appearance "+i,5);
                var after=gates.transform.Find("Cuenca monumental D"+(i+1));Assert.IsNotNull(after);
                Assert.AreEqual(0,after.GetComponentsInChildren<Collider>(true).Length);
                yield return Shot("D"+i+"-despues",gate.Portal+Vector3.up*2,eye);
            }
            yield return Stand(town);yield return new WaitForSecondsRealtime(.75f);
            var district=gates.transform.Find("Veldrath · Memoria de la plaza");Assert.NotNull(district);
            Assert.True(district.gameObject.activeInHierarchy);
            yield return Shot("Plaza-despues",town+Vector3.up,new Vector3(0,5,-11));
            quests.Session.RecordVeldrathFact("s.alternative");
            yield return Wait(()=>quests.MandateSpeaking&&quests.LastMurmur=="s.alternative","Secret echo",14);
        }
        [UnityTest]public IEnumerator WitnessBranchesSurviveRestoreWithoutRewritingOldReports()
        {
            var session=quests.Session;var baseline=JsonUtility.ToJson(session.Capture());int paths=0;
            foreach(var n in quests.Catalogue.nodes.Where(n=>n.choices.Any(c=>!string.IsNullOrEmpty(c.witness))))
            {
                for(int i=0;i<2;i++){
                    session.Restore(JsonUtility.FromJson<InventorySaveState>(baseline));
                    foreach(var fact in n.requires)session.RecordVeldrathFact(fact);
                    var choice=n.choices[i];int who=Array.FindIndex(quests.Catalogue.npcs,p=>p.id==choice.witness);
                    Assert.GreaterOrEqual(who,0);
                    Assert.True(session.CommitVeldrathChoice(n,i),n.id);
                    Assert.False(session.CommitVeldrathChoice(n,1-i));
                    if(choice.at!=n.eventId)Assert.That(quests.NpcReaction(who),Does.Not.Contain(choice.followUp));
                    session.RecordVeldrathFact(choice.at);
                    session.Restore(JsonUtility.FromJson<InventorySaveState>(JsonUtility.ToJson(session.Capture())));
                    Assert.That(quests.NpcReaction(who),Does.Contain(choice.followUp));
                    Assert.That(quests.NpcReaction(who),Does.Not.Contain(n.choices[1-i].followUp));paths++;
                }
                session.Restore(JsonUtility.FromJson<InventorySaveState>(baseline));
                foreach(var fact in n.requires)session.RecordVeldrathFact(fact);
                session.RecordVeldrathFact(n.eventId);
                Assert.False(session.CommitVeldrathChoice(n,0));Assert.False(session.CommitVeldrathChoice(n,1));
            }
            Assert.AreEqual(16,paths);session.Restore(JsonUtility.FromJson<InventorySaveState>(baseline));yield return null;
        }
        [UnityTest]public IEnumerator AldaWhisperRespectsDialogueAndDecisions()
        {
            var node=quests.Catalogue.nodes.Single(n=>n.eventId=="r.brief");
            yield return ApproachLegacy(quests.NodePositions[node.id]);
            Assert.IsTrue(quests.OpenNode(node.id));
            yield return new WaitForSecondsRealtime(.8f);
            Assert.IsNull(quests.LastMurmur);
            Host.Panel.Close();
            yield return Wait(()=>quests.MandateSpeaking,"Alda whisper",10);
            Assert.AreEqual("r.brief",quests.LastMurmur);
            // Isolated scheduling check. This does not resolve the rescue quest.
            quests.Session.RecordVeldrathFact("r.saved");
            quests.Session.RecordVeldrathFact("r.cup");
            yield return Wait(()=>quests.LastMurmur=="r.saved","Decision precedes clue",20);
            Assert.IsTrue(quests.MandateSpeaking);
        }
        [UnityTest]public IEnumerator MandateSpeaksAfterInspectionOnly()
        {
            var clips=Resources.LoadAll<AudioClip>("MandatoInterior");
            Assert.AreEqual(40,clips.Length);
            foreach(var row in Resources.Load<TextAsset>("MandatoInterior/Lines").text.Trim().TrimStart('\uFEFF').Split('\n')){
                var clip=Resources.Load<AudioClip>("MandatoInterior/"+row.Split('|')[0]);
                Assert.IsNotNull(clip,row);Assert.Greater(clip.length,2f);
            }
            Assert.IsNull(quests.LastMurmur);
            var node=quests.Catalogue.nodes.Single(n=>n.id=="r.trail");
            yield return ApproachLegacy(quests.NodePositions[node.id]);
            Assert.IsTrue(quests.OpenNode(node.id));Assert.IsTrue(quests.Choose(0));
            yield return Wait(()=>!quests.FieldWorkBusy,"Inspection",6);
            if(Host.Panel.IsOpen)Host.Panel.Close();
            yield return Wait(()=>quests.MandateSpeaking,"Voice after inspection",12);
            Assert.AreEqual("r.trail",quests.LastMurmur);
            var source=Object.FindObjectsByType<AudioSource>().Single(x=>x.clip!=null&&x.clip.name=="r.trail");
            yield return Wait(()=>source.isPlaying&&source.time>.28f,"Actual audio clock",5);
            CaptureWork(node.id,"Voz");
            Time.timeScale=0;yield return null;yield return null;
            Assert.False(quests.MandateSpeaking);Assert.False(source.isPlaying);
            Time.timeScale=1;yield return Wait(()=>source.isPlaying,"Resume",5);
            yield return Wait(()=>!quests.MandateSpeaking,"Fade out",8);
            Assert.False(quests.Session.RecordVeldrathFact(node.eventId));
            Assert.False(source.isPlaying);
        }
        [UnityTest]public IEnumerator FieldOperationNeedsConfirmationCancelsPausesAndRestoresItsSavedPose()
        {
            var node=quests.Catalogue.nodes.Single(n=>n.id=="r.trail");yield return ApproachLegacy(quests.NodePositions[node.id]);Assert.That(quests.OpenNode(node.id),Is.True);Assert.That(quests.FieldWorkPending,Is.True);Assert.That(quests.Session.VeldrathFact(node.eventId),Is.False);Host.Panel.Close();yield return null;
            Assert.That(quests.Session.VeldrathFact(node.eventId),Is.False,"Closing inspection is not completion");Assert.That(quests.OpenNode(node.id),Is.True);Assert.That(quests.Choose(0),Is.True);Assert.That(quests.Choose(0),Is.False);yield return Stand(quests.NodePositions[node.id]+Vector3.back*10);yield return Wait(()=>!quests.FieldWorkBusy,"Cancel on leaving reach",4);
            Assert.That(quests.Session.VeldrathFact(node.eventId),Is.False);Assert.That(quests.FieldWorkViews[node.id].Progress,Is.EqualTo(0));
            yield return ApproachLegacy(quests.NodePositions[node.id]);var beforeWork=quests.Session.Capture();Assert.That(quests.OpenNode(node.id),Is.True);Assert.That(quests.Choose(0),Is.True);quests.Session.Restore(beforeWork);yield return Wait(()=>!quests.FieldWorkBusy,"Checkpoint replacement cancels in-flight operation",4);Assert.That(quests.Session.VeldrathFact(node.eventId),Is.False);Assert.That(quests.FieldWorkViews[node.id].Progress,Is.EqualTo(0));
            Assert.That(quests.OpenNode(node.id),Is.True);Assert.That(quests.Choose(0),Is.True);var danger=new GameObject("FieldWorkDamageFixture");
            try{Assert.That(Host.Arena.PlayerVitals.Receive(new DamageHit(1,danger,Host.Arena.PlayerVitals.Team+1,attackId:987654321,kind:DamageKind.Magic)),Is.True);yield return null;Assert.That(quests.FieldWorkBusy,Is.False,"Damage cancels the operation");Assert.That(quests.Session.VeldrathFact(node.eventId),Is.False);Assert.That(quests.FieldWorkViews[node.id].Progress,Is.EqualTo(0));}
            finally{Object.Destroy(danger);}yield return Wait(()=>!Host.Arena.Player.GetComponent<CharacterActions>().Busy,"Damage recovery before retry",4);
            Assert.That(quests.OpenNode(node.id),Is.True);Assert.That(quests.Choose(0),Is.True);Time.timeScale=0;float held=quests.FieldWorkViews[node.id].Progress;for(int i=0;i<12;i++)yield return null;Assert.That(quests.FieldWorkViews[node.id].Progress,Is.EqualTo(held));Assert.That(quests.Session.VeldrathFact(node.eventId),Is.False);Time.timeScale=1;yield return Wait(()=>!quests.FieldWorkBusy,"Finish after pause",5);
            Assert.That(quests.Session.VeldrathFact(node.eventId),Is.True);Assert.That(quests.FieldWorkViews[node.id].Progress,Is.EqualTo(1));CaptureWork(node.id,"Completed");var saved=quests.Session.Capture();int xp=saved.experience;quests.Session.Restore(JsonUtility.FromJson<InventorySaveState>(JsonUtility.ToJson(saved)));quests.SyncExistingCampaign();for(int i=0;i<4;i++)yield return null;Assert.That(quests.FieldWorkViews[node.id].Progress,Is.EqualTo(1));Assert.That(quests.Session.Experience,Is.EqualTo(xp));Assert.That(quests.OpenNode(node.id),Is.True);Assert.That(quests.FieldWorkPending,Is.False);Assert.That(quests.Choose(0),Is.False);Host.Panel.Close();Record("operation-cancellation-pause-save");
        }
        IEnumerator VisitSceneNodes()
        {
            for(int pass=0;pass<4;pass++)foreach(var node in quests.Catalogue.nodes)
            {
                if(visited.Contains(node.id)||!quests.NodeAvailable(node))continue;
                // The kiln is in the toxic corridor. Use the actual ventilation valves before stopping to read.
                if(node.id=="p.cremation"&&!quests.Session.VeldrathFact("d2.mechanism"))continue;
                // A puzzle with a missing evidence requirement is revisited after finding the evidence.
                if(node.choices.Length>0&&!quests.RequirementsMet(node.choices[0].requires))continue;
                yield return ReadNode(node);
            }
            quests.SyncExistingCampaign();yield return null;
        }
        IEnumerator ResolveLegacyMechanism(int dungeon)
        {
            // Explicit checkpoint fixture isolates quests from repeated old trash encounters.
            // The mechanisms themselves use their actual interaction contracts.
            Host.Arena.RestoreEncounterCheckpoint(dungeon==3?2:1);if(dungeon==3)C.Facts.sanctuaryCleared=2;else C.Facts.Regional.clearedEncounters[dungeon]=1;
            if(dungeon==0)foreach(int i in new[]{0,2,1}){yield return ApproachLegacy(C.TotemPositions[i]);Assert.That(C.InteractSpecial(),Is.True,"Root totem "+i);}
            if(dungeon==1)for(int crossing=0;crossing<3;crossing++)
            {
                var hint=Resources.Load<GroveWhisperLibrary>("F9GroveWhispers").Hints.First(h=>h.Crossing==crossing&&h.TrueHint);
                yield return ApproachLegacy(C.TotemPositions[crossing*2+hint.Route]);Assert.That(C.InteractSpecial(),Is.True);yield return null;quests.SyncExistingCampaign();Assert.That(C.FollowCurrentWhisper(),Is.True);
            }
            if(dungeon==2)for(int i=0;i<3;i++)
            {
                if(i==1){Host.Arena.RestoreEncounterCheckpoint(2);C.Facts.Regional.clearedEncounters[2]=2;}
                yield return ApproachLegacy(C.TotemPositions[i]);Assert.That(PollenValveWithDiagnostics(i),Is.True,"Pollen valve "+i);
                // First touch selects extraction; the middle duct must be switched to intake.
                if(i==1&&(C.Facts.Regional.airflowMask&2)!=0)Assert.That(C.InteractSpecial(),Is.True);
            }
            if(dungeon==3)for(int i=0;i<3;i++){yield return ApproachLegacy(C.TotemPositions[i]);Assert.That(C.ActivateTotem(i),Is.True);}
            quests.SyncExistingCampaign();Record("legacy-mechanism-actual",dungeon.ToString());
            Assert.That(quests.Session.VeldrathFact("d"+dungeon+".mechanism"),Is.True);
            Host.Arena.RestoreEncounterCheckpoint(2);if(dungeon==3)C.Facts.sanctuaryCleared=2;else C.Facts.Regional.clearedEncounters[dungeon]=2;
            if(dungeon==3)
            {
                yield return ApproachLegacy(C.SanctuaryMemoryPosition);Assert.That(C.ExamineSanctuaryMemory(),Is.True);Host.Panel.Close();yield return null;
            }
            else
            {
                var definition=VeldrathDungeonDefinition.Load(dungeon);yield return ApproachLegacy(definition.SecretPosition);Assert.That(C.InteractSpecial(),Is.True,"Existing secret chest");
            }
            quests.SyncExistingCampaign();yield return null;
        }
        IEnumerator CompleteBossFixture(int dungeon)
        {
            // Reward and quest integration only. Separate combat regression is required for actual guardian fights.
            Host.Arena.RestoreEncounterCheckpoint(3);if(dungeon==3)C.Facts.sanctuaryCleared=3;else C.Facts.Regional.clearedEncounters[dungeon]=3;
            yield return null;quests.SyncExistingCampaign();yield return null;
            if(dungeon==3){yield return ApproachLegacy(new Vector3(0,Host.Actor.transform.position.y,63));Assert.That(C.ClaimCore(),Is.True);Assert.That(C.ClaimCore(),Is.False);quests.SyncExistingCampaign();}
            Record("explicit-guardian-checkpoint-fixture",dungeon.ToString());
        }
        IEnumerator SaveAndReload(string label)
        {
            Host.Panel.Close();yield return Wait(()=>!Host.Arena.Player.GetComponent<CharacterActions>().Busy,"Before save");
            quests.SyncExistingCampaign();quests.Session.ResolveVeldrathQuests(quests.Catalogue);
            yield return Stand(world.RestPoints[0].transform.position);Assert.That(world.TryRest(world.RestPoints[0],out var error),Is.True,error);
            var before=quests.Session.Capture();int xp=before.experience;int count=quests.Catalogue.quests.Count(q=>quests.Session.QuestComplete(q.id));
            Assert.That(world.LoadSaved(),Is.True);yield return null;yield return null;quests.SyncExistingCampaign();
            Assert.That(quests.Session.Experience,Is.EqualTo(xp));Assert.That(quests.Catalogue.quests.Count(q=>quests.Session.QuestComplete(q.id)),Is.EqualTo(count));
            foreach(string id in before.questFlags)Assert.That(quests.Session.Capture().questFlags,Does.Contain(id));Record("save-reload",label);
        }
        [UnityTest]public IEnumerator AllSeventyFourQuestsUseCampaignInteractionsFourActualMechanismsAndPersistentBranches()
        {
            yield return ApproachLegacy(C.ApothecaryPosition);Assert.That(C.TalkToApothecary(),Is.True);Assert.That(C.AcceptApothecaryQuest(),Is.True);Host.Panel.Close();yield return null;
            for(int dungeon=0;dungeon<4;dungeon++)
            {
                yield return VisitSceneNodes();
                // This large branch/save journey already uses encounter checkpoints. Actual
                // approach combat is separately exercised by VeldrathProgressionJourney.
                int[] zones={1,2,4,6},resources={1,2,4,6};
                var prepSource=Host.Sources.First(s=>s!=null&&s.PersistentId=="campaign:f9:resource:"+resources[dungeon]);
                yield return ApproachLegacy(prepSource.transform.position);Assert.That(prepSource.TryCollect(Host.Actor),Is.True,"Existing preparation resource");
                C.Facts.EnableRegionalCampaign();C.Facts.Regional.exteriorEncounterMask|=1<<zones[dungeon];quests.SyncExistingCampaign();
                yield return VisitSceneNodes();
                if(dungeon<3)
                {
                    var source=Host.Sources.First(s=>s!=null&&s.PersistentId==CanonicalVeldrathDirector.ApothecarySourceId(dungeon));
                    yield return ApproachLegacy(source.transform.position);Assert.That(Host.Interact(),Is.True,"Original ingredient collection");
                }
                yield return ApproachLegacy(C.RegionalEntrancePosition(dungeon));Assert.That(C.TravelRegionalDungeon(dungeon),Is.True,"Actual regional doorway "+dungeon);
                yield return WorldReady(dungeon==3?PhaseSevenScenes.Sanctuary:PhaseSevenScenes.LocalDungeonPath(dungeon));
                yield return VisitSceneNodes();yield return ResolveLegacyMechanism(dungeon);yield return VisitSceneNodes();yield return CompleteBossFixture(dungeon);yield return VisitSceneNodes();yield return SaveAndReload("dungeon"+dungeon);
                if(dungeon==1)
                {
                    Assert.That(quests.NodeAvailable(quests.Catalogue.nodes.First(n=>n.id=="g.elian")),Is.False,"Rescued Elian leaves his captivity");
                    Assert.That(quests.NodeAvailable(quests.Catalogue.nodes.First(n=>n.id=="g.rescue")),Is.False,"Resolved rescue cannot keep the captive body visible");
                    var rescued=world.gameObject.scene.GetRootGameObjects().First(g=>g.name=="QuestLocation_g.elian");Assert.That(!rescued.activeSelf||rescued.GetComponent<VeldrathQuestNpcView>().IsDeparting,Is.True,"Elian has left captivity or is walking to the exit");
                }
                Assert.That(quests.OpenJournal(),Is.True);Canvas.ForceUpdateCanvases();
                var scroll=Object.FindObjectsByType<UnityEngine.UI.ScrollRect>().First(s=>s.name=="ScrollText");Assert.That(scroll.content.rect.height,Is.GreaterThan(100));
                Host.Panel.Close();yield return ApproachLegacy(C.PortalPosition);Assert.That(C.InteractSpecial(),Is.True,"Actual return doorway");yield return WorldReady(PhaseSevenScenes.Reference);
                if(dungeon==2){yield return ApproachLegacy(C.ApothecaryPosition);Assert.That(C.TalkToApothecary(),Is.True);Assert.That(C.DeliverApothecaryIngredients(),Is.True);Host.Panel.Close();yield return null;quests.SyncExistingCampaign();}
                yield return VisitSceneNodes();yield return SaveAndReload("outside"+dungeon);
            }
            quests.Session.ResolveVeldrathQuests(quests.Catalogue);var pending=quests.Catalogue.quests.Where(q=>!quests.Session.QuestComplete(q.id)).Select(q=>q.name+": "+string.Join(",",q.objectives.Where(o=>!quests.Session.VeldrathObjectiveComplete(o)).SelectMany(o=>o.events))).ToArray();
            File.WriteAllLines(root+"/Unresolved.txt",pending);Assert.That(pending,Is.Empty,string.Join("\n",pending));
            Assert.That(quests.Session.Count("quest.nucleus_sap"),Is.EqualTo(1));Assert.That(C.Facts.RegionCompleted,Is.True);
            Assert.That(quests.Session.VeldrathFact("teren.alive"),Is.True);Assert.That(quests.Session.VeldrathFact("elian.alive"),Is.True);Assert.That(quests.Session.VeldrathFact("patients.alive"),Is.True);Assert.That(quests.Session.VeldrathFact("sira.peace"),Is.True);
            int finalXp=quests.Session.Experience;quests.Session.ResolveVeldrathQuests(quests.Catalogue);Assert.That(quests.Session.Experience,Is.EqualTo(finalXp));Record("all-74-completed");
        }
        [UnityTest]public IEnumerator QuestModalRejectsPauseDeathDistanceAndResumesWithoutDuplicatedFacts()
        {
            var n=quests.Catalogue.nodes.First(x=>x.id=="r.alda");yield return ReadNode(n);
            yield return Stand(quests.NodePositions[n.id]+Vector3.back*1.2f);Time.timeScale=0;Assert.That(quests.OpenNode(n.id),Is.False);yield return null;Time.timeScale=1;
            Assert.That(quests.OpenNode(n.id),Is.True);int xp=quests.Session.Experience;Host.Panel.Close();yield return null;Assert.That(quests.OpenJournal(),Is.True);Host.Panel.Close();yield return null;
            Assert.That(quests.Session.Experience,Is.EqualTo(xp));yield return Stand(quests.NodePositions[n.id]+Vector3.back*20);Assert.That(quests.OpenNode(n.id),Is.False);
            yield return Stand(quests.NodePositions[n.id]+Vector3.back*1.2f);Assert.That(quests.OpenJournal(),Is.True);
            var danger=new GameObject("QuestModalDamageFixture");Assert.That(Host.Arena.PlayerVitals.Receive(new DamageHit(1,danger,2,991111,point:Host.Actor.transform.position,kind:DamageKind.Magic)),Is.True);yield return null;
            Assert.That(quests.QuestContextOpen,Is.False,"Hostile damage releases the modal");Object.Destroy(danger);
            yield return SaveAndReload("before-death-contract");Assert.That(quests.OpenJournal(),Is.True);
            // Explicit lethal-damage fixture checks the modal/death contract, not a combat victory.
            Host.Arena.PlayerVitals.ApplyInternalDamage(100000,Time.time);yield return null;yield return null;
            Assert.That(Host.Arena.PlayerVitals.Alive,Is.False);Assert.That(quests.QuestContextOpen,Is.False);Assert.That(quests.OpenJournal(),Is.False);
            Assert.That(world.LoadSaved(),Is.True);yield return null;Assert.That(Host.Arena.PlayerVitals.Alive,Is.True);
            Record("pause-distance-modal");
        }
        [UnityTest,Timeout(600000)]public IEnumerator FourExistingGuardiansFightThePlayerAndPublishRealQuestEvents()
        {
            actualCombatScope=true;
            // First two encounters and mechanisms are isolated setup fixtures for this combat regression.
            // Each guardian is spawned normally and defeated with the existing player weapon/input.
            for(int dungeon=0;dungeon<4;dungeon++)
            {
                yield return ApproachLegacy(C.RegionalEntrancePosition(dungeon));Assert.That(C.TravelRegionalDungeon(dungeon),Is.True);yield return WorldReady(dungeon==3?PhaseSevenScenes.Sanctuary:PhaseSevenScenes.LocalDungeonPath(dungeon));
                if(dungeon<3){C.Facts.Regional.mechanismProgress[dungeon]=3;C.Facts.Regional.clearedEncounters[dungeon]=2;if(dungeon==2){C.Facts.Regional.airflowMask=5;C.Facts.Regional.airflowTouchedMask=7;}}
                else{C.Facts.totemMask=7;C.Facts.sanctuaryCleared=2;}
                Assert.That(Host.Arena.RestoreEncounterCheckpoint(2),Is.True);yield return null;yield return null;
                Vector3 centre=dungeon==0?new Vector3(0,0,96):dungeon==1?new Vector3(16,0,130):dungeon==2?new Vector3(0,0,124):new Vector3(0,0,63);
                if(dungeon==3)centre.y=world.RestPoints[1].transform.position.y;
                yield return Stand(centre+Vector3.back*7);Host.Arena.PlayerVitals.RestoreAtRest();
                Assert.That(Host.Arena.StartNextWave(),Is.True);yield return Wait(()=>Host.Arena.State==ArenaState.Fighting&&Host.Arena.Actors.Any(a=>a!=null&&a.Vitals.Alive),"Guardian spawned");
                float until=Time.realtimeSinceStartup+180,nextAttack=0,angle=0,nextTrace=0;int attacks=0;float initialHealth=Host.Arena.Actors.First(a=>a!=null&&a.Vitals.Alive).Vitals.Health.Value;
                while(Host.Arena.State==ArenaState.Fighting)
                {
                    Assert.That(Time.realtimeSinceStartup,Is.LessThan(until),"Actual guardian fight timed out "+dungeon);Assert.That(Host.Arena.PlayerVitals.Alive,Is.True,"Real guardian damage defeated the player "+dungeon);
                    var target=Host.Arena.Actors.FirstOrDefault(a=>a!=null&&a.Vitals.Alive);if(target==null){yield return null;continue;}
                    attacks=Math.Max(attacks,target.Attack.AttacksStarted);Vector3 aim=Vector3.ProjectOnPlane(target.transform.position-Host.Actor.transform.position,Vector3.up);driver.Aim=aim.normalized;
                    angle+=Time.deltaTime*.22f;var goal=centre+new Vector3(Mathf.Sin(angle)*6.5f,0,-Mathf.Cos(angle)*6.5f);var move=Vector3.ProjectOnPlane(goal-Host.Actor.transform.position,Vector3.up);driver.Move=move.magnitude>.5f?new Vector2(move.x,move.z).normalized:Vector2.zero;
                    if(aim.magnitude>11)driver.Move=new Vector2(aim.x,aim.z).normalized;if(Time.time>=nextAttack&&aim.magnitude<13&&attacks>0){driver.Press|=InputCommand.AttackBasic;nextAttack=Time.time+.19f;}
                    if(Time.realtimeSinceStartup>=nextTrace){nextTrace=Time.realtimeSinceStartup+1;File.AppendAllText(root+"/GuardianCombat.txt",dungeon+" time="+Time.time+" hp="+Host.Arena.PlayerVitals.Health.Value+" bossHp="+target.Vitals.Health.Value+" attacks="+attacks+" player="+Host.Actor.transform.position+" boss="+target.transform.position+"\n");}
                    yield return null;
                }
                driver.Move=Vector2.zero;driver.Press=InputCommand.None;yield return Wait(()=>!Host.Arena.Player.GetComponent<CharacterActions>().Busy,"Guardian combat recovery");yield return null;
                Assert.That(attacks,Is.GreaterThan(0));Assert.That(C.Completed,Is.EqualTo(3));Assert.That(Host.Actor.Session.HasClaimed("campaign:enemy:"+C.SceneId+":2:0"),Is.True,"Existing enemy reward provenance");
                quests.SyncExistingCampaign();Assert.That(quests.Session.VeldrathFact("d"+dungeon+".boss"),Is.True);
                Record("actual-guardian-combat",dungeon+" hp="+initialHealth+" attacks="+attacks);
                yield return SaveAndReload("real-guardian-"+dungeon);yield return ApproachLegacy(C.PortalPosition);Assert.That(C.InteractSpecial(),Is.True);yield return WorldReady(PhaseSevenScenes.Reference);
            }
            File.WriteAllText(root+"/ActualGuardianResult.json","{\"success\":true,\"actualGuardiansDefeated\":4,\"guardianDeathsInjected\":false,\"setupSkippedTrashEncounters\":true,\"mechanismsPreconfiguredInThisTest\":true}");
        }
        [UnityTest] public IEnumerator ForestGallery()
        {
            var bag=Host.Actor.Session;
            var smith=Host.Sources.First(x=>x.Kind==Edrath.Phase6.ResourceSourceKind.Blacksmith);
            yield return Stand(smith.transform.position+Vector3.back*1.25f);
            Assert.IsTrue(Host.Stations.Open(smith));
            Host.Stations.Select("forge.chest");yield return CaptureQuestUi("Forja-Bloqueo");Host.Stations.Close();yield return null;
            for(int n=0;n<4;n++){
                var key="test:boss:"+n;
                string species="veldrath:"+new[]{"vigia","viuda","sepulturero","ciervo"}[n];
                Assert.IsTrue(bag.ClaimForest(key,0,new List<ItemStack>(),species,4+n,5,false));
                Assert.IsFalse(bag.ClaimForest(key,0,new List<ItemStack>(),species,4+n,5,false));
                Assert.IsTrue(bag.SealOwned(n));
            }
            for(int j=0;j<12;j++)Assert.IsTrue(bag.Claim("veldrath:trade:"+j,0,Array.Empty<ItemStack>()));
            bag.RecordVeldrathFact("s.secret");
            foreach(string id in ForestSmith.Forged)
                Assert.IsTrue(bag.Claim("test:"+id,0,CraftingCatalogue.Get(id).Cost));
            Assert.IsTrue(Host.Stations.Open(smith));Host.Stations.Select("forge.gloves");yield return CaptureQuestUi("Forja-Guantes");
            Host.Stations.Select("forge.mark");yield return CaptureQuestUi("Forja-Mandato");var create=Host.Stations.Canvas.GetComponentsInChildren<UnityEngine.UI.Button>().First(b=>b.name=="CraftRecipe");Assert.IsTrue(create.interactable);create.onClick.Invoke();Assert.AreEqual(1,bag.Count("forge.mark"));Host.Stations.Close();yield return null;
            for(int j=0;j<7;j++){
                var id=ForestSmith.Forged[j];if(j!=6)Assert.IsTrue(bag.Craft(id),id);Assert.IsFalse(bag.Craft(id));
                Assert.IsTrue(bag.Wear(j==6?GearSlot.Amulet:(GearSlot)j,id));
            }
            Assert.AreEqual(6,bag.ForestSet);bag.NextStyle(false);bag.NextStyle(true);
            bag.Restore(bag.Capture());Assert.AreEqual(6,bag.ForestSet);Assert.AreEqual(1,bag.OutfitStyle);
            Assert.IsTrue(Host.Panel.Open());
            Host.Panel.Canvas.GetComponentsInChildren<UnityEngine.UI.Button>().First(b=>b.name=="Loadout"||b.transform.parent.name=="Loadout").onClick.Invoke();
            yield return CaptureQuestUi("Bolsa-Guardia");
            Host.Panel.Select("forge.chest");yield return CaptureQuestUi("Bolsa-Peto");Host.Panel.Close();
            var drop=ItemCatalogue.All.First(x=>x.Id.StartsWith("find.")&&bag.Count(x.Id)>0);
            var shards=bag.Count("trophy.shard");
            Assert.IsTrue(bag.Recycle(drop.Id));Assert.AreEqual(shards+1+(int)drop.Rarity,bag.Count("trophy.shard"));
            Assert.IsFalse(bag.Recycle("forge.chest"));
            for(int j=0;j<3;j++)Assert.IsTrue(bag.ClaimForest("test:rune:"+j,0,new List<ItemStack>(),"veldrath:druida-marchito",9,2,true));
            Assert.Greater(bag.Count("trophy.rune"),0);
            Assert.IsTrue(bag.ClaimForest("test:mini",0,new List<ItemStack>(),"veldrath:guardian-corteza",7,4,false));
            Assert.Greater(bag.Count("trophy.ember"),0);
        }
        IEnumerator CaptureQuestUi(string label)
        {
            var camera=Host.Arena.Binding.CameraRig.Output;Host.Arena.Binding.CameraRig.SnapToTarget();yield return null;
            var canvas=label.StartsWith("Bolsa")?Host.Panel.Canvas:label.StartsWith("Forja")?Host.Stations.Canvas:Object.FindObjectsByType<Canvas>().First(c=>c.name==(label.StartsWith("TravelAtlas")?"WorldAtlas":label=="TravelList"?"VeldrathRestPanel":"VeldrathCampaignQuests"));
            var previousMode=canvas.renderMode;var previousCamera=canvas.worldCamera;float distance=canvas.planeDistance;
            try
            {
                canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=camera.nearClipPlane+.25f;Canvas.ForceUpdateCanvases();yield return null;
                VeldrathCapture.Render(camera,root+"/"+label+"-offscreen-game-camera.png",1600,1000);
            }
            finally{canvas.renderMode=previousMode;canvas.worldCamera=previousCamera;canvas.planeDistance=distance;Canvas.ForceUpdateCanvases();}
        }
        [UnityTest]public IEnumerator JournalDialogueNpcBanksAndScopedFrameCostAreMeasured()
        {
            var data=quests.Catalogue;var bank=Resources.Load<RegionalUrbanNpcCatalogue>("VeldrathQuests/Npcs");Assert.That(bank.Entries.Length,Is.EqualTo(9));
            foreach(var entry in bank.Entries){entry.Art.Complete.ToString();Assert.That(entry.Art.Complete,Is.True);Assert.That(entry.Scale,Is.GreaterThan(0));}
            var node=data.nodes.First(n=>n.id=="r.alda");yield return Stand(quests.NodePositions[node.id]+Vector3.back*1.2f);Assert.That(quests.OpenNode(node.id),Is.True);
            yield return CaptureQuestUi("Alda-dialogue");Host.Panel.Close();yield return null;Assert.That(quests.OpenJournal(),Is.True);yield return CaptureQuestUi("Journal");Host.Panel.Close();yield return null;
            var sampler=Host.gameObject.AddComponent<VeldrathQuestFrameSampler>();
            for(int state=0;state<2;state++)for(int repeat=0;repeat<3;repeat++)
            {
                quests.enabled=state==1;sampler.Begin((state==0?"quest-tick-disabled":"quest-tick-enabled")+"-"+repeat,root+"/ProfilerCounters.txt");yield return Wait(()=>sampler.Done,"90 actual frame samples",40);
                Assert.That(sampler.Result.samples,Is.EqualTo(90));File.WriteAllText(root+"/FrameWindow-"+state+"-"+repeat+".json",JsonUtility.ToJson(sampler.Result,true));
            }
            quests.enabled=true;Object.Destroy(sampler);
            File.WriteAllText(root+"/PerformanceScope.txt","Six warm windows, 30 warmup + 90 frames each. Same scene and position, quest logic/label tick enabled vs disabled; scenery and NPC banks stay loaded. Editor batchmode D3D11. Not native GPU performance, not human balance/art approval. Counters enumerated in this actual run.");
        }
        readonly List<string> navigationFailures=new List<string>();
        IEnumerator CheckQuestApproaches()
        {
            foreach(var n in quests.Catalogue.nodes.Where(n=>n.scene==quests.SceneCode))
            {
                var point=quests.NodePositions[n.id];Vector3 from=quests.SceneCode=="outside"?C.RegionalEntranceRestPosition(n.chain):C.PortalPosition+Vector3.forward*1.5f;
                if(!NavMesh.SamplePosition(from,out var origin,4,NavMesh.AllAreas)){navigationFailures.Add("No source for "+n.id);continue;}
                NavMeshPath chosen=null;Vector3 goal=default;
                for(int i=0;i<8&&chosen==null;i++)
                {
                    var desired=point+Quaternion.Euler(0,i*45,0)*Vector3.back*1.25f;
                    if(!NavMesh.SamplePosition(desired,out var hit,.8f,NavMesh.AllAreas))continue;
                    if(Vector3.ProjectOnPlane(hit.position-point,Vector3.up).magnitude>1.7f)continue;
                    var candidate=new NavMeshPath();if(NavMesh.CalculatePath(origin.position,hit.position,NavMesh.AllAreas,candidate)&&candidate.status==NavMeshPathStatus.PathComplete&&candidate.corners.Length>=2){chosen=candidate;goal=hit.position;}
                }
                if(chosen==null){navigationFailures.Add("No connected approach for "+n.id+" at "+point);File.WriteAllLines(root+"/NavigationFailures.txt",navigationFailures);continue;}
                var corners=chosen.corners;var back=corners[corners.Length-2]-goal;float distance=Mathf.Min(2.2f,back.magnitude*.8f);
                Vector3 start=goal+back.normalized*distance;yield return Stand(start);float end=Time.realtimeSinceStartup+6;
                while(Vector3.ProjectOnPlane(Host.Actor.transform.position-goal,Vector3.up).sqrMagnitude>.09f)
                {
                    if(Time.realtimeSinceStartup>=end){navigationFailures.Add("Physical approach blocked for "+n.id+" at "+Host.Actor.transform.position+" goal "+goal);File.WriteAllLines(root+"/NavigationFailures.txt",navigationFailures);break;}
                    Vector3 move=goal-Host.Actor.transform.position;driver.Move=new Vector2(move.x,move.z).normalized;yield return null;
                }
                driver.Move=Vector2.zero;yield return null;if(Vector3.ProjectOnPlane(Host.Actor.transform.position-point,Vector3.up).magnitude>=2.25f){navigationFailures.Add("Final interaction range not reached for "+n.id);File.WriteAllLines(root+"/NavigationFailures.txt",navigationFailures);}
                File.AppendAllText(root+"/Approaches.txt",n.id+" scene="+quests.SceneCode+" pathCorners="+corners.Length+" setupStart="+start+" actualFinal="+Host.Actor.transform.position+" node="+point+"\n");
            }
        }
        [UnityTest]public IEnumerator EveryAuthoredLocationHasAConnectedRouteAndARealMotorApproach()
        {
            navigationFailures.Clear();
            yield return CheckQuestApproaches();
            for(int dungeon=0;dungeon<4;dungeon++)
            {
                if(dungeon==3){C.Facts.EnableRegionalCampaign();for(int i=0;i<3;i++){C.Facts.Regional.clearedEncounters[i]=3;C.Facts.Regional.mechanismProgress[i]=3;}C.Facts.Regional.airflowMask=5;C.Facts.Regional.airflowTouchedMask=7;}
                yield return ApproachLegacy(C.RegionalEntrancePosition(dungeon));Assert.That(C.TravelRegionalDungeon(dungeon),Is.True);yield return WorldReady(dungeon==3?PhaseSevenScenes.Sanctuary:PhaseSevenScenes.LocalDungeonPath(dungeon));
                if(dungeon<3){C.Facts.Regional.mechanismProgress[dungeon]=3;C.Facts.Regional.clearedEncounters[dungeon]=2;if(dungeon==2){C.Facts.Regional.airflowMask=5;C.Facts.Regional.airflowTouchedMask=7;}}
                else{C.Facts.totemMask=7;C.Facts.sanctuaryCleared=2;}Host.Arena.RestoreEncounterCheckpoint(2);
                for(int i=0;i<10;i++)yield return null;yield return CheckQuestApproaches();yield return ApproachLegacy(C.PortalPosition);Assert.That(C.InteractSpecial(),Is.True);yield return WorldReady(PhaseSevenScenes.Reference);
            }
            File.WriteAllText(root+"/NavigationScope.txt",quests.Catalogue.nodes.Length+" authored nodes. Full NavMesh connectivity from existing regional rest/entry and final <=2.2m traversal by the actual player motor. Setup teleports position the motor at the last route segment. Existing encounter and gate completion fixtures isolate access. Not a human full-continent walk.");
            Assert.That(navigationFailures,Is.Empty,string.Join("\n",navigationFailures));
        }
        [UnityTest]public IEnumerator JournalWithholdsLockedRevelationsAndUndiscoveredSecrets()
        {
            Assert.That(quests.OpenJournal(),Is.True);
            var canvas=Object.FindObjectsByType<Canvas>().First(c=>c.name=="VeldrathCampaignQuests");
            UnityEngine.UI.Button Button(string name)=>canvas.GetComponentsInChildren<UnityEngine.UI.Button>(true).Single(b=>b.name==name);
            Button("Filter1").onClick.Invoke();
            var locked=quests.Catalogue.quests.First(q=>q.type=="Principal"&&q.chain==0&&q.requires.Length>0);
            Assert.That(quests.Session.VeldrathQuestStatus(locked),Is.EqualTo(CampaignQuestStatus.Locked));
            var row=canvas.GetComponentsInChildren<UnityEngine.UI.Button>().First(b=>b.name.StartsWith("QuestRow")&&b.GetComponentInChildren<UnityEngine.UI.Text>().text.Contains(locked.name));
            row.onClick.Invoke();Assert.That(quests.DisplayedText,Does.Contain("Requisitos"));Assert.That(quests.DisplayedText,Does.Not.Contain(locked.story));Assert.That(quests.DisplayedText,Does.Not.Contain(locked.description));
            Button("Filter3").onClick.Invoke();Assert.IsFalse(Button("QuestRow0").gameObject.activeInHierarchy);
            Assert.That(quests.DisplayedText,Does.Contain("SECRETO POR DESCUBRIR"));Assert.That(Button("TrackQuest").interactable,Is.False);
            foreach(var q in quests.Catalogue.quests.Where(q=>q.type=="Secreto"))Assert.That(quests.DisplayedText,Does.Not.Contain(q.story));
            var hidden=quests.Catalogue.quests.Where(q=>q.type=="Secreto").OrderBy(q=>q.id,StringComparer.Ordinal).First();
            Assert.That(hidden.objectives[0].events.Length,Is.GreaterThan(1),"Discovery fixture supplies the first fragment, not the complete secret");
            quests.Session.RecordVeldrathFact(hidden.objectives[0].events[0]);quests.SyncExistingCampaign();
            yield return Wait(()=>Button("QuestRow0").gameObject.activeInHierarchy,"First clue reveals an actual journal entry",4);
            Button("QuestRow0").onClick.Invoke();Assert.That(quests.DisplayedText,Does.Not.Contain("SECRETO POR DESCUBRIR"));
            Assert.That(quests.DisplayedText,Does.Contain(hidden.story));Host.Panel.Close();yield return null;Record("journal-discovery-and-spoiler-gate");
        }
        [UnityTest]public IEnumerator JournalKeyUsesExistingReaderOnceAndRestoresGameplayPointer()
        {
            var inputSystem=UnityEngine.InputSystem.InputSystem.settings;
            var isolated=Object.Instantiate(inputSystem);isolated.backgroundBehavior=UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;isolated.editorInputBehaviorInPlayMode=UnityEngine.InputSystem.InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            UnityEngine.InputSystem.InputSystem.settings=isolated;var keyboard=UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>();
            try
            {
                var reader=Object.FindObjectsByType<GameplayInputReader>().First(r=>r.gameObject.scene==Host.Actor.gameObject.scene);
                reader.Initialize(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.InputSystem.InputActionAsset>("Assets/InputSystem_Actions.inputactions"),Host.Actor.transform,Host.Arena.Binding.CameraRig.Output,new UnityEngine.InputSystem.InputDevice[]{keyboard});
                Host.Arena.Player.BindInput(reader,Host.Arena.Binding.CameraRig.Output.transform);yield return null;reader.EnableJournalControls();
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new UnityEngine.InputSystem.LowLevel.KeyboardState(UnityEngine.InputSystem.Key.J));yield return null;yield return null;
                Assert.That(quests.QuestContextOpen,Is.True);Assert.That(Host.Arena.Player.InputSuspended,Is.True);Assert.That(Cursor.visible,Is.True);
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new UnityEngine.InputSystem.LowLevel.KeyboardState());yield return null;yield return null;
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new UnityEngine.InputSystem.LowLevel.KeyboardState(UnityEngine.InputSystem.Key.J));yield return null;yield return null;
                Assert.That(quests.QuestContextOpen,Is.False);Assert.That(Host.Arena.Player.InputSuspended,Is.False);Assert.That(reader.ConsumeJournalPressed(),Is.False,"One consumer, no stale key latch");
                Record("actual-J-input-open-close");
            }
            finally{Host.Arena.Player.BindInput(driver,null);UnityEngine.InputSystem.InputSystem.RemoveDevice(keyboard);UnityEngine.InputSystem.InputSystem.settings=inputSystem;Object.Destroy(isolated);}
        }
        [UnityTest]public IEnumerator AlternateMedicalFatePrivateRecordsAndObedienceHaveVisiblePersistentConsequences()
        {
            VeldrathQuestNode Node(string id)=>quests.Catalogue.nodes.First(n=>n.id==id);
            // Explicit prior-tablet discovery fixture; choices below use the actual dialogue/transaction.
            quests.Session.RecordVeldrathFact("r.tablet");yield return ReadNode(Node("r.report"),1);Assert.That(quests.Session.VeldrathFact("archive.private"),Is.True);
            yield return ApproachLegacy(C.RegionalEntrancePosition(0));Assert.That(C.TravelRegionalDungeon(0),Is.True);yield return WorldReady(PhaseSevenScenes.FirstLament);
            yield return ReadNode(Node("r.teren"));int decisions=Host.Mandate.Session.DecisionCount;float accumulation=Host.Mandate.Session.Accumulation;
            yield return ReadNode(Node("r.rescue"),1);Assert.That(Host.Mandate.Session.DecisionCount,Is.EqualTo(decisions+1));Assert.That(Host.Mandate.Session.Accumulation,Is.EqualTo(accumulation),"Obedience is recorded without resistance punishment");
            C.Facts.Regional.mechanismProgress[0]=3;yield return CompleteBossFixture(0);Assert.That(quests.Session.VeldrathFact("teren.gone"),Is.True);
            yield return ApproachLegacy(C.PortalPosition);Assert.That(C.InteractSpecial(),Is.True);yield return WorldReady(PhaseSevenScenes.Reference);
            yield return ApproachLegacy(C.RegionalEntrancePosition(2));Assert.That(C.TravelRegionalDungeon(2),Is.True);yield return WorldReady(PhaseSevenScenes.BlackPollen);yield return ResolveLegacyMechanism(2);
            yield return ReadNode(Node("p.patients"),0);yield return ApproachLegacy(C.PortalPosition);Assert.That(C.InteractSpecial(),Is.True);yield return WorldReady(PhaseSevenScenes.Reference);
            var aliveWitness=world.gameObject.scene.GetRootGameObjects().First(g=>g.name=="QuestLocation_p.returned");Assert.That(aliveWitness.activeSelf,Is.True,"Selan initially returns with the evacuated group");
            yield return ApproachLegacy(C.RegionalEntrancePosition(2));Assert.That(C.TravelRegionalDungeon(2),Is.True);yield return WorldReady(PhaseSevenScenes.BlackPollen);
            yield return ReadNode(Node("p.sample"));yield return ReadNode(Node("p.stabilize"));yield return ReadNode(Node("p.antidoteChoice"),1);yield return CompleteBossFixture(2);
            Assert.That(quests.Session.VeldrathFact("patient.gone"),Is.True);yield return ApproachLegacy(C.PortalPosition);Assert.That(C.InteractSpecial(),Is.True);yield return WorldReady(PhaseSevenScenes.Reference);
            var lostWitness=world.gameObject.scene.GetRootGameObjects().First(g=>g.name=="QuestLocation_p.returned");Assert.That(lostWitness.activeSelf,Is.False,"Preserving the only medicinal sample has a visible loss");Assert.That(quests.NpcReaction(5),Does.Contain("no sobrevivió"));
            yield return SaveAndReload("alternate-fates");Assert.That(lostWitness.activeSelf,Is.False);
            // Other prior guardians and Sanctuary entry are fixtures for the branch-reading contract.
            C.Facts.Regional.clearedEncounters[1]=3;C.Facts.Regional.mechanismProgress[1]=3;C.Facts.sanctuaryCleared=2;C.Facts.totemMask=7;
            yield return ApproachLegacy(C.RegionalEntrancePosition(3));Assert.That(C.TravelRegionalDungeon(3),Is.True);yield return WorldReady(PhaseSevenScenes.Sanctuary);
            yield return ReadNode(Node("s.privateArchive"));Assert.That(quests.Session.VeldrathFact("s.privateArchive"),Is.True);
            quests.Session.RecordVeldrathFact("g.sisterA");quests.Session.RecordVeldrathFact("g.sisterB");Assert.That(quests.Session.CommitVeldrathChoice(Node("g.sisterChoice"),1),Is.True,"Previously heard song fixture uses the real branch transaction");
            yield return ReadNode(Node("s.voiceArchive"));Assert.That(quests.Session.VeldrathFact("s.voiceArchive"),Is.True);yield return SaveAndReload("reserved-readings");
            int held=quests.Session.Count("material.biome");Assert.That(quests.Session.Acquire("material.biome",1000000-held),Is.True);yield return Stand(quests.NodePositions["s.will"]+Vector3.back*1.2f);
            Assert.That(quests.OpenNode("s.will"),Is.True);int beforeDecision=Host.Mandate.Session.DecisionCount;
            Assert.That(quests.CanChoose(1),Is.False,"Full-wallet grant preflight");Assert.That(quests.Choose(1),Is.False);Assert.That(Host.Mandate.Session.DecisionCount,Is.EqualTo(beforeDecision),"Failed inventory preflight must not commit a Mandate decision");
            Assert.That(quests.Choose(0),Is.True,"Non-granting resistance remains available");Host.Panel.Close();yield return null;
            Record("alternate-choices-and-world-state");
        }
        [UnityTest]public IEnumerator EachStartingWeaponAttacksUsesTheNewJournalAndRestoresItsOwnCampaign()
        {
            int index=0;foreach(Edrath.Weapons.WeaponKind weapon in Enum.GetValues(typeof(Edrath.Weapons.WeaponKind)))
            {
                if(index++>0){Assert.That(Bootstrap.Instance.Scenes.TryLoadMenu(),Is.True);yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading&&Object.FindAnyObjectByType<Edrath.UI.MainMenuView>()!=null,"Menu between starting weapons");Bootstrap.Instance.SetStartingWeapon(weapon);Assert.That(Bootstrap.Instance.BeginCampaign(),Is.True);yield return WorldReady(PhaseSevenScenes.Reference);}
                Assert.That(Host.Arena.PlayerCombat.Equipped,Is.EqualTo(weapon));foreach(Edrath.Weapons.WeaponKind other in Enum.GetValues(typeof(Edrath.Weapons.WeaponKind)))Assert.That(Host.Arena.PlayerCombat.Known(other),Is.EqualTo(other==weapon));
                driver.Aim=Vector3.forward;driver.Press=InputCommand.AttackBasic;yield return Wait(()=>Host.Arena.Player.GetComponent<CharacterActions>().Busy,"Actual basic attack with "+weapon,5);yield return Wait(()=>!Host.Arena.Player.GetComponent<CharacterActions>().Busy,"Actual attack recovery with "+weapon,5);
                Assert.That(quests.OpenJournal(),Is.True);Host.Panel.Close();yield return null;yield return SaveAndReload("starting-weapon-"+weapon);
                Assert.That(Host.Arena.PlayerCombat.Equipped,Is.EqualTo(weapon));Record("starting-weapon-attack-journal-save",weapon.ToString());
            }
        }
        [UnityTest]public IEnumerator SelectedQuestSurvivesActualDoorwayCheckpointAndReload()
        {
            Assert.That(quests.OpenJournal(),Is.True);var canvas=Object.FindObjectsByType<Canvas>().Single(c=>c.name=="VeldrathCampaignQuests");
            UnityEngine.UI.Button Button(string name)=>canvas.GetComponentsInChildren<UnityEngine.UI.Button>(true).Single(b=>b.name==name);
            Button("Filter2").onClick.Invoke();Button("QuestRow0").onClick.Invoke();Button("TrackQuest").onClick.Invoke();yield return null;
            string tracked=quests.TrackedQuestId;Assert.That(tracked,Is.Not.Null.And.Not.Empty);Assert.That(quests.JournalOpen,Is.False);
            yield return ApproachLegacy(C.RegionalEntrancePosition(0));Assert.That(C.TravelRegionalDungeon(0),Is.True);yield return WorldReady(PhaseSevenScenes.FirstLament);Assert.That(quests.TrackedQuestId,Is.EqualTo(tracked));
            yield return SaveAndReload("tracked-quest");Assert.That(quests.TrackedQuestId,Is.EqualTo(tracked));yield return ApproachLegacy(C.PortalPosition);Assert.That(C.InteractSpecial(),Is.True);yield return WorldReady(PhaseSevenScenes.Reference);Assert.That(quests.TrackedQuestId,Is.EqualTo(tracked));Record("tracked-quest-real-doors-and-save");
            // Explicit story-completion fixture isolates HUD/marker fallback; not a traversal claim.
            Assert.That(quests.Session.TrackVeldrathQuest(quests.Catalogue.quests.First(q=>q.chain==0&&q.type=="Principal")),Is.True);
            foreach(var q in quests.Catalogue.quests.Where(q=>q.chain==0&&q.type=="Principal")){foreach(var o in q.objectives)foreach(string e in o.events)quests.Session.RecordVeldrathFact(e);quests.Session.ResolveVeldrathQuests(quests.Catalogue);}
            quests.SyncExistingCampaign();var nextMain=quests.Catalogue.quests.First(q=>q.chain==1&&q.type=="Principal"&&quests.Session.VeldrathQuestStatus(q)==CampaignQuestStatus.Active);
            yield return Wait(()=>C.QuestJournalView.text.Contains(nextMain.name),"Completed tracked chapter falls back to next regional story",4);
            var mara=Object.FindObjectsByType<VeldrathQuestNpcView>().First(v=>v.Npc==3);yield return Stand(mara.transform.position+Vector3.back*1.25f);yield return Wait(()=>mara.GetComponentInChildren<TextMesh>(true).text.StartsWith("◆"),"HUD and world mark the same next objective",4);Record("completed-selection-next-region-hud-marker-consistency");
        }
        [UnityTest]public IEnumerator NpcMotionUsesRealFramesFacesConversationPausesAndRescuedWitnessWalksOut()
        {
            var motions=Resources.Load<VeldrathNpcMotionLibrary>("VeldrathQuests/NpcMotion_v002");Assert.That(motions,Is.Not.Null);foreach(var bank in motions.Idle){Assert.That(bank.Complete,Is.True);Assert.That(bank.Frames.Distinct().Count(),Is.GreaterThan(16));}
            Assert.That(motions.Walk[1].Frames.Distinct().Count(),Is.EqualTo(64));Assert.That(motions.Walk[4].Frames.Distinct().Count(),Is.EqualTo(64));
            var alda=Object.FindObjectsByType<VeldrathQuestNpcView>().First(v=>v.Npc==0);var poses=new HashSet<Sprite>();
            yield return Stand(alda.transform.position+Vector3.back*1.25f);Assert.That(quests.OpenNode("r.alda"),Is.True);float until=Time.time+2;while(Time.time<until){poses.Add(alda.Body.sprite);yield return null;}
            Assert.That(alda.ActingState,Is.EqualTo("Speaking"));Assert.That(poses.Count,Is.GreaterThanOrEqualTo(3));Halt();
            void Halt(){Time.timeScale=0;}
            var pose=alda.Body.sprite;var rotation=alda.PosePivot.localRotation;for(int i=0;i<12;i++)yield return null;Assert.That(alda.Body.sprite,Is.SameAs(pose));Assert.That(alda.PosePivot.localRotation,Is.EqualTo(rotation));Time.timeScale=1;Host.Panel.Close();yield return null;
            yield return ApproachLegacy(C.RegionalEntrancePosition(0));Assert.That(C.TravelRegionalDungeon(0),Is.True);yield return WorldReady(PhaseSevenScenes.FirstLament);
            yield return SaveAndReload("before-rescue-rollback");yield return ReadNode(quests.Catalogue.nodes.First(n=>n.id=="r.teren"));var witness=Object.FindObjectsByType<VeldrathQuestNpcView>().First(v=>v.Npc==1);var before=witness.transform.position;
            yield return ReadNode(quests.Catalogue.nodes.First(n=>n.id=="r.rescue"),0);yield return Wait(()=>witness.IsDeparting||!witness.gameObject.activeSelf,"Rescue transition",3);
            Assert.That(witness.IsDeparting,Is.True,"Complete existing route starts a real departure");yield return Wait(()=>Vector3.Distance(before,witness.transform.position)>.8f,"Witness walks with NavMeshAgent",8);
            Time.timeScale=0;var paused=witness.transform.position;for(int i=0;i<12;i++)yield return null;Assert.That(witness.transform.position,Is.EqualTo(paused));Time.timeScale=1;
            yield return Wait(()=>!witness.gameObject.activeSelf,"Bounded witness exit",105);Record("npc-motion-speaking-pause-and-real-rescue-exit");
            Assert.That(world.LoadSaved(),Is.True);yield return Wait(()=>witness.gameObject.activeSelf&&!witness.IsDeparting,"Pre-rescue checkpoint restores captive",4);Assert.That(Vector3.Distance(witness.transform.position,before),Is.LessThan(.05f));Assert.That(witness.transform.Find("WitnessRootCage").gameObject.activeSelf,Is.True);Assert.That(quests.Session.VeldrathFact("teren.alive"),Is.False);Record("rescue-rollback-restores-home-and-cage");
        }
        [UnityTest,Timeout(240000)]public IEnumerator ElianReturnsToCaptivityWhenLoadingBeforeRescueDuringDepartureAndAfterExit()
        {
            yield return ApproachLegacy(C.RegionalEntrancePosition(1));Assert.That(C.TravelRegionalDungeon(1),Is.True);
            yield return WorldReady(PhaseSevenScenes.WhisperGrove);
            // Existing mechanism fixture opens the legal exit route; rescue and
            // rollback themselves use real dialogue, NavMesh motion and disk save.
            yield return ResolveLegacyMechanism(1);
            yield return ReadNode(quests.Catalogue.nodes.First(n=>n.id=="g.buckle"));
            yield return ReadNode(quests.Catalogue.nodes.First(n=>n.id=="g.elian"));
            Assert.That(quests.Session.VeldrathFact("g.firstTruth"),Is.True);
            yield return SaveAndReload("elian-before-rescue");
            var witness=Object.FindObjectsByType<VeldrathQuestNpcView>().First(v=>v.Npc==4);
            var home=witness.transform.position;int savedXp=quests.Session.Experience;
            Assert.That(witness.transform.Find("WitnessRootCage").gameObject.activeSelf,Is.True);
            for(int pass=0;pass<2;pass++)
            {
                yield return ReadNode(quests.Catalogue.nodes.First(n=>n.id=="g.rescue"),0);
                yield return Wait(()=>witness.IsDeparting,"Elian has a complete route and starts departure",3);
                yield return Wait(()=>Vector3.Distance(home,witness.transform.position)>.8f,"Elian really walks out",8);
                Assert.That(witness.GetComponents<NavMeshAgent>().Count(a=>a.enabled),Is.EqualTo(1));
                if(pass==1)
                {
                    yield return Wait(()=>!witness.gameObject.activeSelf,"Elian reaches the exit",105);
                    Assert.That(Vector3.ProjectOnPlane(witness.transform.position-C.PortalPosition,Vector3.up).magnitude,Is.LessThan(2.8f),"Elian reaches the portal rather than disappearing through the stuck timeout");
                }
                Assert.That(world.LoadSaved(),Is.True);
                yield return Wait(()=>witness.gameObject.activeSelf&&!witness.IsDeparting,"Elian returns after loading before rescue",4);
                yield return null;yield return null;
                Assert.That(Vector3.Distance(witness.transform.position,home),Is.LessThan(.05f));
                Assert.That(witness.transform.Find("WitnessRootCage").gameObject.activeSelf,Is.True);
                Assert.That(witness.GetComponents<NavMeshAgent>(),Is.Empty,"Cancelled departure leaves no duplicate movement owner");
                Assert.That(quests.Session.VeldrathFact("elian.alive"),Is.False);
                Assert.That(quests.Session.VeldrathFact("choice.g.rescue"),Is.False);
                Assert.That(quests.Session.Experience,Is.EqualTo(savedXp));
                yield return new WaitForSeconds(.25f);
                Assert.That(Vector3.Distance(witness.transform.position,home),Is.LessThan(.05f),"No residual walking after checkpoint load");
                Record(pass==0?"elian-rollback-during-departure":"elian-rollback-after-exit");
            }
        }

        [UnityTearDown]public IEnumerator Cleanup()
        {
            driver.Move=Vector2.zero;driver.Press=InputCommand.None;Time.timeScale=1;
            if(world!=null&&world.Host!=null)world.Host.Panel.Close();
            if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Cleanup menu");}
            QualitySettings.globalTextureMipmapLimit=previousMip;Bootstrap.TestPersistenceRoot=priorRoot;AppearanceProfileStore.TestRoot=priorAppearance;
            Application.logMessageReceived-=ConsoleMessage;File.WriteAllLines(root+"/ConsoleErrors.txt",consoleErrors);Assert.That(consoleErrors,Is.Empty,"Runtime console errors; see isolated evidence");
        }
    }
}
