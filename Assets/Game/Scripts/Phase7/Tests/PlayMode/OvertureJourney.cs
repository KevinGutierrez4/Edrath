using System;
using System.Collections;
using System.IO;
using System.Linq;
using Edrath.Character;
using Edrath.Core;
using Edrath.Exploration;
using Edrath.InputSystem;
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
    public sealed class OvertureJourney
    {
        sealed class EchoDriver:IGameplayInputSource {
            public Vector2 move;
            public GameplayInputFrame Frame=>new GameplayInputFrame(move,Vector3.forward,InputCommand.None);
            public InputCommand ConsumePressed()=>InputCommand.None;
        }
        string prior,appearance;VeldrathWorldDirector world;
        IEnumerator Wait(Func<bool> ready,string label)
        {float until=Time.realtimeSinceStartup+90;while(!ready()){Assert.That(Time.realtimeSinceStartup,Is.LessThan(until),label);yield return null;}}
        IEnumerator Ready(string scene)
        {
            yield return Wait(()=>{world=Object.FindObjectsByType<VeldrathWorldDirector>().FirstOrDefault(w=>w.gameObject.scene.path==scene);return world!=null&&world.Ready&&world.Canonical!=null&&!Bootstrap.Instance.Scenes.IsLoading;},scene);
            world.Canonical.AutomaticEncounters=false;world.AutomaticEncounters=false;
            var control=world.Host.Arena.Binding.OrbitControl;control.ApplyApplicationFocus(true);control.ResumeWorld();control.enabled=false;
            var art=Object.FindObjectsByType<DungeonInteriorPresentation>().FirstOrDefault(a=>a.gameObject.scene==world.gameObject.scene);
            if(art!=null)yield return Wait(()=>art.GatesReady,"Presentation follows existing gates");
        }
        static void CheckBossMeshes(string folder)
        {
            var geometry=new Edrath.Enemies.RepertoireMeshBuilder();
            var shape=new Edrath.Enemies.EnemyRepertoireChoreography();
            int moves=0,frames=0,peak=0;
            foreach(var who in Edrath.Enemies.EnemyRepertoireCatalogue.Board.items)
            foreach(var move in who.actions)
            {
                var id=move.pattern;
                if(!id.StartsWith("new_auto_vigia_")&&!id.StartsWith("new_auto_widow_")&&!id.StartsWith("new_auto_grave_")&&!id.StartsWith("new_auto_stag_"))continue;
                moves++;
                foreach(float distance in new[]{2f,6f,11f})
                for(int stage=0;stage<3;stage++)
                for(int tick=0;tick<=30;tick++){
                    float p=tick/30f;
                    shape.Evaluate(who,move,stage,p,distance);
                    int contacts=shape.Contacts.Count;
                    geometry.Clear();geometry.Paint(shape,Matrix4x4.identity,id,stage,p);
                    Assert.AreEqual(contacts,shape.Contacts.Count);
                    Assert.False(geometry.Overflowed||shape.Overflowed,id);
                    Assert.Less(geometry.Count+12*8*72,Edrath.Enemies.RepertoireMeshBuilder.VertexLimit,id);
                    peak=Mathf.Max(peak,geometry.Count);frames++;
                }
            }
            File.WriteAllText(folder+"/Bounds.txt",$"moves={moves} samples={frames} peak={peak}");
            Assert.AreEqual(24,moves);
        }
        [UnityTest,Timeout(600000)]public IEnumerator FourChambers()
        {
            string folder=Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT");Directory.CreateDirectory(folder);
            prior=Bootstrap.TestPersistenceRoot;appearance=AppearanceProfileStore.TestRoot;
            Bootstrap.TestPersistenceRoot=Path.GetFullPath(folder+"/IsolatedSave");AppearanceProfileStore.TestRoot=Bootstrap.TestPersistenceRoot;
            CheckBossMeshes(folder);
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));
            yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Boot menu loaded");Assert.That(Bootstrap.Instance.BeginCampaign(),Is.True,"Normal campaign entry from ready menu");yield return Ready(PhaseSevenScenes.Reference);
            var scenes=new[]{PhaseSevenScenes.FirstLament,PhaseSevenScenes.WhisperGrove,PhaseSevenScenes.BlackPollen,PhaseSevenScenes.Sanctuary};
            var sites=new[]{new[]{new Vector3(0,0,7),new Vector3(0,0,29),new Vector3(0,0,94)},new[]{new Vector3(0,0,8),new Vector3(24,0,62),new Vector3(16,0,128)},new[]{new Vector3(0,0,8),new Vector3(0,0,60),new Vector3(0,0,124)},new[]{new Vector3(0,0,8),new Vector3(0,0,36),new Vector3(0,0,65)}};
            for(int dungeon=0;dungeon<4;dungeon++)
            {
                var save=world.Host.CaptureSnapshot();save.canonicalVeldrath.EnableRegionalCampaign();save.sceneId=dungeon<3?PhaseSevenScenes.LocalDungeonId(dungeon):PhaseSevenScenes.SanctuaryId;
                save.restPointId=dungeon<3?PhaseSevenScenes.LocalRestId(dungeon):"sanctuary-entry";save.referenceWorld=new ReferenceWorldState{sceneId=save.sceneId,completedEncounters=0};
                Assert.That(Bootstrap.Instance.TravelCampaign(save),Is.True);yield return Ready(scenes[dungeon]);
                var rig=world.Host.Arena.Binding.CameraRig;var actor=world.Host.Actor.transform;var capsule=actor.GetComponent<CharacterController>();
                var arena=world.Host.Arena;
                var hud=arena.GetComponent<Edrath.Enemies.ArenaHud>().Canvas;
                var bar=hud.transform.Find("Boss");
                hud.renderMode=RenderMode.ScreenSpaceCamera;hud.worldCamera=rig.Output;
                hud.planeDistance=rig.Output.nearClipPlane+.15f;
                var scaler=hud.GetComponent<UnityEngine.UI.CanvasScaler>();
                scaler.uiScaleMode=UnityEngine.UI.CanvasScaler.ScaleMode.ConstantPixelSize;
                scaler.scaleFactor=1;
                rig.Output.cullingMask|=1<<hud.gameObject.layer;
                Assert.True(arena.RestoreEncounterCheckpoint(2));
                var spawn=arena.Waves[2].Enemies[0].Position;
                Assert.True(NavMesh.SamplePosition(spawn-Vector3.forward*6,out var point,4,NavMesh.AllAreas));
                capsule.enabled=false;actor.position=point.position+Vector3.up*.04f;capsule.enabled=true;Physics.SyncTransforms();
                var composition=Object.FindObjectsByType<DungeonCompositionPresentation>().Single(x=>x.gameObject.scene==world.gameObject.scene);
                yield return Wait(()=>composition.Ready,"Dressing and visibility ready");
                var chamber=composition.transform.Find("Cámara del guardián");
                Assert.NotNull(chamber);
                Assert.IsEmpty(chamber.GetComponentsInChildren<Collider>());
                var decoration=chamber.GetComponentsInChildren<MeshRenderer>();
                Assert.Greater(decoration.Length,10);
                Assert.True(decoration.All(r=>r.sharedMaterial!=null&&r.sharedMaterial.shader.isSupported));
                File.WriteAllLines(folder+"/Decor"+dungeon+".txt",decoration.Select(m=>m.name+" "+m.bounds));
                var shrine=dungeon==3?world.Canonical.SanctuaryMemoryPosition:VeldrathDungeonDefinition.Load(dungeon).SecretPosition;
                bool inspect=Environment.GetEnvironmentVariable("EDRATH_ECHO_TEST")=="1";
                if(inspect){
                    yield return null;
                    var facts=world.Canonical.Facts;
                    var clue=chamber.Find("Eco disponible").GetComponent<MeshRenderer>();
                    Assert.False(clue.enabled);
                    if(dungeon<3){
                        Assert.AreEqual(2,facts.Regional.clearedEncounters[dungeon]);
                        for(int k=0;k<3;k++){
                            bool ok=dungeon==0?VeldrathDungeonRules.ActivateRootTotem(facts.Regional,VeldrathDungeonRules.MuralTotem(k)):
                                dungeon==1?VeldrathDungeonRules.FollowWhisper(facts.Regional,k,VeldrathDungeonRules.TrueWhisper(k)):
                                VeldrathDungeonRules.RedirectAir(facts.Regional,k,k!=1);
                            Assert.True(ok);
                        }
                    }else facts.totemMask=7;
                    yield return null;yield return null;
                    Assert.True(clue.enabled);
                }

                var corridor=new[]{new Vector3(1,0,16),new Vector3(0,0,17),new Vector3(0,0,24),new Vector3(0,0,19)}[dungeon];
                foreach(var target in new[]{shrine,corridor}){
                    var yaw=target!=shrine?0:dungeon==2?90:0;
                    var direction=Quaternion.Euler(0,yaw,0)*Vector3.forward;
                    Assert.True(NavMesh.SamplePosition(target+(target==shrine?Vector3.Cross(Vector3.up,direction)*.94f:Vector3.zero)-direction*(target==shrine?(dungeon==0?1.8f:2.8f):5),out var stand,3,NavMesh.AllAreas));
                    capsule.enabled=false;actor.position=stand.position+Vector3.up*.04f;capsule.enabled=true;Physics.SyncTransforms();
                    rig.SetOrbitAngles(yaw,target==shrine?31:12);
                    yield return new WaitForSecondsRealtime(.55f);
                    VeldrathCapture.RenderInteger(rig.Output,folder+"/D"+dungeon+(target==shrine?"-nicho":"-paso")+".png",1280,720);
                    if(inspect&&target==shrine&&dungeon<3){
                        arena.Player.Teleport(shrine-direction*1.2f,Quaternion.identity);
                        yield return null;
                        Assert.True(world.Canonical.InteractSpecial(),"Open chest "+dungeon);
                        yield return null;yield return null;
                        Assert.True(world.Canonical.LocalSecretRecovered);
                        Assert.False(chamber.Find("Eco disponible").GetComponent<MeshRenderer>().enabled);
                        Assert.False(world.Canonical.InteractSpecial(),"No duplicate claim");
                    }

                }
                capsule.enabled=false;actor.position=point.position+Vector3.up*.04f;capsule.enabled=true;Physics.SyncTransforms();

                rig.SetOrbitAngles(0,21);
                yield return new WaitForSecondsRealtime(.34f);
                var intro=world.Canonical.gameObject.AddComponent<VeldrathOverture>();
                float oldDelta=Time.captureDeltaTime;
                try{
                    bool record=Environment.GetEnvironmentVariable("EDRATH_RECORD_ROOM")=="1";
                    Time.captureDeltaTime=record?1f/24:1f/15;
                    yield return null;
                    int frames=0;
                    while(!intro.Advance(arena,dungeon))
                    {
                        Assert.Less(frames,record?82:55);Assert.IsTrue(intro.Showing);
                        yield return null;
                        if(record)Capture(rig.Output,folder,dungeon,frames);
                        else if(frames%10==6)VeldrathCapture.RenderInteger(rig.Output,folder+"/D"+dungeon+"-"+frames+".png",1280,720);
                        frames++;
                    }
                    Assert.True(intro.Finished);
                    Assert.IsTrue(intro.GetComponentsInChildren<AudioSource>().Any(s=>s.clip!=null&&s.clip.name=="Herald"+dungeon));Assert.True(arena.StartNextWave());
                    if(record)File.WriteAllText(folder+"/start"+dungeon+".txt",frames.ToString());
                    for(int k=0;k<(record?140:12);k++){
                        yield return null;
                        if(k==6){
                            Assert.True(bar.gameObject.activeInHierarchy,"boss HUD "+dungeon);
                            Assert.True(bar.Find("Guardian").GetComponent<UnityEngine.UI.Image>().enabled);
                            var boss=arena.Actors.First(a=>a.Category==Edrath.Enemies.EnemyCategory.Boss);
                            Assert.Greater(boss.GetComponent<Edrath.Enemies.EnemyPresentation>().BodyRenderer.transform.localScale.x,1.4f);
                        }
                        if(record)Capture(rig.Output,folder,dungeon,frames++);
                        else if(k==10){
                            Capture(rig.Output,folder,dungeon,10);
                            File.AppendAllText(folder+"/metrics.csv",dungeon+","+UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()+","+System.GC.GetTotalMemory(false)+","+arena.Actors.Count+"\n");
                        }
                    }
                    VeldrathCapture.RenderInteger(rig.Output,folder+"/D"+dungeon+"-combat.png",1280,720);
                    string bed=new[]{"Lamento","Susurros","Polen","Santuario"}[dungeon];
                    Assert.True(UnityEngine.Object.FindObjectsByType<AudioSource>().Any(s=>s.clip!=null&&s.clip.name==bed&&s.isPlaying),bed);
                    File.AppendAllText(folder+"/Music.txt",bed+"\n");
                    var rite=Object.FindObjectsByType<AudioSource>().FirstOrDefault(s=>s.clip!=null&&s.clip.name=="Rite");
                    Assert.NotNull(rite);Assert.True(rite.isPlaying,"Boss music in room "+dungeon);
                    if(!record){
                        var leader=arena.Actors.Single(e=>e.Category==Edrath.Enemies.EnemyCategory.Boss);
                        var branches=chamber.GetComponentsInChildren<MeshRenderer>(true).Where(r=>r.name=="Segunda estación").ToArray();
                        Assert.AreEqual(2,branches.Length);
                        Assert.True(branches.All(r=>!r.gameObject.activeSelf));
                        leader.Vitals.Health.Drain(leader.Vitals.Health.Maximum*.7f,Time.time);
                        yield return Wait(()=>leader.Brain.Phase==2,"Real boss threshold");
                        yield return Wait(()=>branches.All(r=>r.gameObject.activeSelf&&r.transform.localScale.y>.99f),"Both flanks unfurl");
                        VeldrathCapture.RenderInteger(rig.Output,folder+"/D"+dungeon+"-fase2.png",1280,720);
                    }
                }finally{Time.captureDeltaTime=oldDelta;}
                if(inspect){
                    Assert.True(arena.RestoreEncounterCheckpoint(3));
                    yield return null;
                    if(dungeon==3){
                        world.Canonical.Facts.Regional.sanctuaryMemoryRevealed=true;
                        arena.Player.Teleport(new Vector3(0,.04f,63),Quaternion.identity);yield return null;
                        Assert.True(world.Canonical.ClaimCore());
                    }
                    yield return null;
                    Assert.True(world.Canonical.CompletedDungeonExitAvailable);
                    var path=new NavMeshPath();
                    var driver=new EchoDriver();
                    arena.Player.BindInput(driver,null);
                    float startTime=Time.time;
                    for(int n=0;n<3;n++){
                        var at=composition.EchoPoint(n);
                        if(n>0)Assert.True(NavMesh.CalculatePath(composition.EchoPoint(n-1),at,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete);
                        if(n==0)arena.Player.Teleport(at+Vector3.up*.04f,Quaternion.identity);
                        else{
                            foreach(var corner in path.corners.Skip(1)){
                                while(composition.EchoCount==n&&Vector3.ProjectOnPlane(corner-actor.position,Vector3.up).magnitude>.28f){
                                    Assert.Less(Time.time-startTime,12f,"Route "+dungeon+" stalled at "+actor.position);
                                    var delta=corner-actor.position;
                                    driver.move=new Vector2(delta.x,delta.z).normalized;
                                    yield return null;
                                }
                            }
                            driver.move=Vector2.zero;
                        }
                        yield return null;yield return null;
                        Assert.AreEqual(n+1,composition.EchoCount);
                        if(n==0){
                            rig.SetOrbitAngles(dungeon%2==0?67:-67,17);
                            yield return new WaitForSecondsRealtime(.55f);
                            VeldrathCapture.RenderInteger(rig.Output,folder+"/D"+dungeon+"-reto.png",1280,720);
                        }
                    }
                    File.AppendAllText(folder+"/Echoes.tsv",dungeon+"\t"+(Time.time-startTime)+"\n");
                    yield return new WaitForSeconds(4.2f);
                    Assert.AreEqual(0,composition.EchoCount);
                }
            }
        }
        static void Capture(Camera view,string folder,int index,int frame)
        {
            var old=view.targetTexture;
            var active=RenderTexture.active;
            var aspect=view.aspect;
            var rt=RenderTexture.GetTemporary(1280,720,24,RenderTextureFormat.ARGB32);
            var pixels=new Texture2D(1280,720,TextureFormat.RGB24,false);
            try
            {
                view.targetTexture=rt;view.aspect=16f/9;
                Canvas.ForceUpdateCanvases();view.Render();RenderTexture.active=rt;
                pixels.ReadPixels(new Rect(0,0,1280,720),0,0,false);
                File.WriteAllBytes(Path.Combine(folder,$"Room{index}-{frame:D3}.jpg"),pixels.EncodeToJPG(95));
            }
            finally
            {
                view.targetTexture=old;view.aspect=aspect;RenderTexture.active=active;
                RenderTexture.ReleaseTemporary(rt);Object.Destroy(pixels);
            }
        }
        [UnityTearDown]public IEnumerator Cleanup()
        {
            Time.timeScale=1;if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();while(Bootstrap.Instance.Scenes.IsLoading)yield return null;}
            Bootstrap.TestPersistenceRoot=prior;AppearanceProfileStore.TestRoot=appearance;
        }
    }
}



