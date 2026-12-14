#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using Edrath.Core;
using Edrath.Character;
using Edrath.Inventory;
using Edrath.Weapons;
using Edrath.Enemies;
using Edrath.InputSystem;
using Edrath.SceneFlow;
using Edrath.UI;
using Edrath.Atlas;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
namespace Edrath.Veldrath.Tests
{
    [Explicit("Isolated cumulative Veldrath acceptance and fresh visual evidence")]
    public sealed class VeldrathProgressionJourney
    {
        VeldrathWorldDirector world;VeldrathQuestWorld quests;string folder,priorSave,priorAppearance;readonly Driver input=new Driver();readonly List<string> errors=new List<string>();
        Edrath.Phase6.InventoryDemoHost H=>world.Host;CanonicalVeldrathDirector C=>world.Canonical;
        sealed class Driver:IGameplayInputSource{public Vector2 Move;public Vector3 Aim=Vector3.forward;public InputCommand Press;public GameplayInputFrame Frame=>new GameplayInputFrame(Move,Aim,Press);public InputCommand ConsumePressed(){var p=Press;Press=InputCommand.None;return p;}}
        IEnumerator Wait(Func<bool> condition,string label,float limit=180){float end=Time.realtimeSinceStartup+limit;while(!condition()){Assert.Less(Time.realtimeSinceStartup,end,label);yield return null;}}
        void Error(string text,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)errors.Add(text+"\n"+stack);}
        void Note(string value){File.AppendAllText(folder+"/Journey.txt",Time.time.ToString("F2")+" "+value+"\n");Debug.Log("[VELDRATH-PROGRESSION] "+value);}
        IEnumerator Ready(string scene)
        {
            yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();quests=Object.FindAnyObjectByType<VeldrathQuestWorld>();return world!=null&&world.Ready&&quests!=null&&quests.Ready&&!Bootstrap.Instance.Scenes.IsLoading&&world.gameObject.scene.path==scene;},scene);
            C.AutomaticEncounters=false;world.AutomaticEncounters=false;var orbit=H.Arena.Binding.OrbitControl;orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;H.Arena.Player.BindInput(input,null);
            yield return Wait(()=>!H.Arena.Player.InputSuspended,"World input lease");
        }
        IEnumerator Stand(Vector3 point){input.Move=Vector2.zero;input.Press=InputCommand.None;H.Arena.Player.Teleport(point+Vector3.up*.03f,Quaternion.identity);Physics.SyncTransforms();yield return null;yield return null;}
        IEnumerator Node(string id)
        {
            yield return Wait(()=>!H.Arena.Player.GetComponent<CharacterActions>().Busy,"Action recovery");
            var target=quests.NodePositions[id];bool opened=false;
            for(int i=0;i<16&&!opened;i++)
            {
                var p=target+Quaternion.Euler(0,i*22.5f,0)*Vector3.back*1.3f;
                if(!NavMesh.SamplePosition(p,out var hit,1.2f,NavMesh.AllAreas))continue;yield return Stand(hit.position);opened=quests.OpenNode(id);
            }
            Assert.True(opened,"Readable, reachable node "+id);Note("node "+id);
            if(id=="r.readyReport"){
                Assert.False(quests.Session.VeldrathFact(id));
                Assert.True(quests.Choose(1));Assert.False(quests.Choose(0));
                Assert.True(quests.Session.VeldrathFact("pledge.notches"));
            }
            if(quests.Investigating)VeldrathQuestJourney.SolveTrace(quests,id);
            if(quests.FieldWorkPending){Assert.True(quests.Choose(0));yield return Wait(()=>!quests.FieldWorkBusy,"Work "+id,6);Assert.True(quests.Session.VeldrathFact(quests.Catalogue.nodes.First(n=>n.id==id).eventId));}yield return null;H.Panel.Close();yield return null;
        }
        IEnumerator Fight()
        {
            float end=Time.realtimeSinceStartup+90,next=0;var priorHp=H.Arena.PlayerVitals.Health.Value;
            while(H.Arena.EnemiesAlive>0)
            {
                Assert.True(H.Arena.PlayerVitals.Alive,"Original player survives approach encounter");Assert.Less(Time.realtimeSinceStartup,end,"Combat timeout: offers "+H.Arena.PlayerCombat.World.Offers);
                var e=H.Arena.Actors.Where(a=>a!=null&&a.Vitals.Alive).OrderBy(a=>(a.transform.position-H.Actor.transform.position).sqrMagnitude).First();
                var delta=Vector3.ProjectOnPlane(e.transform.position-H.Actor.transform.position,Vector3.up);input.Aim=delta.normalized;
                input.Move=delta.magnitude>5?new Vector2(delta.x,delta.z).normalized:delta.magnitude<2?-new Vector2(delta.x,delta.z).normalized:Vector2.zero;
                if(Time.time>=next){input.Press=InputCommand.AttackBasic;next=Time.time+.48f;}
                yield return null;
            }
            input.Move=Vector2.zero;input.Press=InputCommand.None;yield return Wait(()=>H.Arena.State!=ArenaState.Fighting&&!H.Arena.Player.GetComponent<CharacterActions>().Busy,"Encounter settled");
            yield return null;quests.SyncExistingCampaign();Note("actual encounter won; HP "+priorHp+" -> "+H.Arena.PlayerVitals.Health.Value+" hits "+H.Arena.PlayerCombat.World.AcceptedHits);
        }
        Canvas QuestCanvas=>Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include).Single(c=>c.name=="VeldrathCampaignQuests");
        IEnumerator Shot(Canvas canvas,string name,int width=1920,int height=1080)
        {
            yield return new WaitForSecondsRealtime(1);
            var scaler=canvas.GetComponent<UnityEngine.UI.CanvasScaler>();var mode=canvas.renderMode;var priorCamera=canvas.worldCamera;var sizing=scaler.uiScaleMode;float factor=scaler.scaleFactor,plane=canvas.planeDistance;
            var transforms=canvas.GetComponentsInChildren<Transform>(true);var layers=transforms.Select(t=>t.gameObject.layer).ToArray();foreach(var t in transforms)t.gameObject.layer=30;
            var go=new GameObject("UiEvidenceCamera");var camera=go.AddComponent<Camera>();camera.transform.position=new Vector3(0,0,-10000);camera.orthographic=true;camera.orthographicSize=height*.5f;camera.nearClipPlane=.1f;camera.farClipPlane=20;camera.cullingMask=1<<30;camera.enabled=false;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.025f,.03f,.035f);
            var rt=new RenderTexture(width,height,24);rt.Create();camera.targetTexture=rt;
            try{canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=10;var reference=scaler.referenceResolution;scaler.uiScaleMode=UnityEngine.UI.CanvasScaler.ScaleMode.ConstantPixelSize;scaler.scaleFactor=Mathf.Min(width/reference.x,height/reference.y);for(int i=0;i<3;i++)yield return null;UnityEngine.Canvas.ForceUpdateCanvases();foreach(var art in canvas.GetComponentsInChildren<EdrathBotanicalOrnament>()){Assert.NotNull(art.GetComponent<CanvasRenderer>());Assert.False(art.raycastTarget);Note("ornament "+art.transform.parent.name+" size "+art.rectTransform.rect.size);}camera.Render();var active=RenderTexture.active;RenderTexture.active=rt;var image=new Texture2D(width,height,TextureFormat.RGB24,false);try{image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();File.WriteAllBytes(folder+"/"+name+".png",image.EncodeToPNG());}finally{RenderTexture.active=active;Object.Destroy(image);}}
            finally{canvas.renderMode=mode;canvas.worldCamera=priorCamera;canvas.planeDistance=plane;scaler.uiScaleMode=sizing;scaler.scaleFactor=factor;for(int i=0;i<transforms.Length;i++)if(transforms[i]!=null)transforms[i].gameObject.layer=layers[i];camera.targetTexture=null;rt.Release();Object.Destroy(rt);Object.Destroy(go);}yield return null;
        }

        [UnityTest,Timeout(900000)]public IEnumerator PreparationCombatAccessAndPresentation()
        {
            folder=Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT");Assert.IsNotEmpty(folder);Directory.CreateDirectory(folder);priorSave=Bootstrap.TestPersistenceRoot;priorAppearance=AppearanceProfileStore.TestRoot;
            bool oldAudioPause=AudioListener.pause;float oldVolume=AudioListener.volume;Bootstrap.TestPersistenceRoot=folder+"/Save";AppearanceProfileStore.TestRoot=folder+"/Appearance";Application.logMessageReceived+=Error;
            try
            {
                yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));
                yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Object.FindAnyObjectByType<MainMenuPresentation>()?.Ready==true,"Boot menu");
                yield return Shot(Object.FindAnyObjectByType<MainMenuView>().GetComponent<Canvas>(),"01-Menu");
                var options=EdrathOptionsView.Open();yield return null;Assert.NotNull(options.GetComponentInChildren<EdrathBotanicalOrnament>());yield return Shot(options.GetComponent<Canvas>(),"02-Opciones");options.Close();yield return null;
                Bootstrap.Instance.SetStartingWeapon(WeaponKind.Staff);Assert.True(Bootstrap.Instance.BeginCampaign());yield return Ready(PhaseSevenScenes.Reference);AudioListener.pause=false;AudioListener.volume=1;
                for(int c=0;c<4;c++)Assert.False(C.RegionalMissionEntryAllowed(c));
                yield return Node("r.alda");yield return Node("r.trail");yield return Node("r.iria");yield return Node("r.routeMark");Assert.True(quests.Session.QuestComplete("veldrath:q:1:main:1"));
                Assert.True(quests.Session.QuestAccepted("veldrath:q:1:preparation"));Assert.False(quests.Session.QuestAccepted("veldrath:q:2:main:1"));
                Assert.True(quests.OpenJournal());Assert.True(UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject.transform.IsChildOf(QuestCanvas.transform),"Journal owns keyboard/gamepad focus");yield return Shot(QuestCanvas,"03-Diario-Preparacion");H.Panel.Close();yield return null;
                Assert.True(quests.TryGetTrackedDestination(out var destination,out var label));Note("next destination "+label+" "+destination);
                var resource=H.Sources.Single(s=>s.PersistentId=="campaign:f9:resource:1");bool collected=false;
                for(int i=0;i<16&&!collected;i++){var p=resource.transform.position+Quaternion.Euler(0,i*22.5f,0)*Vector3.back*1.1f;if(!NavMesh.SamplePosition(p,out var hit,1,NavMesh.AllAreas))continue;yield return Stand(hit.position);collected=resource.TryCollect(H.Actor);}
                Assert.True(collected,"Real preparation resource");quests.SyncExistingCampaign();Assert.True(quests.Session.VeldrathFact("prep0.resource"));
                yield return Stand(C.ExteriorContent.Zones[1].Centre);Assert.True(C.TryStartRegionalEncounter(1));yield return Fight();
                yield return Wait(()=>quests.Session.VeldrathFact("prep0.clear"),"Original encounter completion ledger");
                yield return Node("r.readyReport");Assert.True(quests.Session.QuestComplete("veldrath:q:1:preparation"));Assert.False(C.RegionalMissionEntryAllowed(0));
                yield return Node("r.relief");yield return Node("r.thresholdSurvey");Assert.True(quests.Session.QuestComplete("veldrath:q:1:main:2"));Assert.True(C.RegionalMissionEntryAllowed(0));
                Assert.True(quests.OpenJournal());yield return Shot(QuestCanvas,"04-Diario-Acceso-Abierto");H.Panel.Close();yield return null;
                Assert.True(H.Panel.Open());yield return Shot(H.Panel.Canvas,"05-Inventario");H.Panel.Close();yield return null;
                var atlas=Object.FindObjectsByType<AtlasSceneBinding>().First(a=>a.gameObject.scene==world.gameObject.scene);yield return Wait(()=>atlas.Ready,"Atlas ready");Assert.True(atlas.Open());yield return Shot(atlas.Panel.Canvas,"06-Mapa");atlas.Panel.Close();yield return null;
                var sound=C.GetComponent<VeldrathSoundscape>();Assert.NotNull(sound);yield return new WaitForSeconds(.6f);Assert.True(sound.Score.isPlaying);Assert.True(sound.Ambience.isPlaying);Assert.AreEqual(1,Object.FindObjectsByType<AudioListener>().Count(l=>l.enabled));
                Assert.Greater(sound.Score.volume,.1f);Note("native score "+sound.Score.clip.name+" volume "+sound.Score.volume+" air "+sound.Ambience.volume);
                yield return CaptureAudio();
                yield return Stand(C.RegionalEntrancePosition(0)+Vector3.back*1.2f);Assert.True(C.TravelRegionalDungeon(0));yield return Ready(PhaseSevenScenes.LocalDungeonPath(0));
                yield return new WaitForSeconds(1.2f);
                foreach(var root in world.gameObject.scene.GetRootGameObjects())foreach(var text in root.GetComponentsInChildren<TextMesh>())Assert.False(text.GetComponent<Renderer>().enabled,"Distant dungeon text remains: "+text.name);
                Note("D0 entered through unlocked quest access; world labels hidden");
                var combat=H.Arena.PlayerCombat;var camera=H.Arena.Binding.CameraRig.Output;var brain=camera.GetComponent("CinemachineBrain") as Behaviour;bool brainOn=brain!=null&&brain.enabled;if(brain!=null)brain.enabled=false;
                try
                {
                    var weaponSizes=new List<string>{"weapon\tembeddedIdle\tvisualScale\theldHeight\tcharacterHeight"};
                    foreach(WeaponKind kind in Enum.GetValues(typeof(WeaponKind)))
                    {
                        combat.UnlockForTraining(kind);H.Arena.PlayerVitals.RestoreAtRest();Assert.True(combat.TryEquip(kind));
                        camera.transform.position=H.Actor.transform.position+new Vector3(0,1.5f,4.5f);camera.transform.LookAt(H.Actor.transform.position+Vector3.up*.95f);
                        for(int frame=0;frame<6;frame++)yield return null;var hand=H.Actor.GetComponent<WeaponHandSockets>();var avatar=H.Actor.GetComponent<Edrath.ArtTests.PixelMotionAvatar>();
                        weaponSizes.Add(kind+"\t"+hand.Embedded+"\t"+hand.WeaponRenderer.transform.localScale+"\t"+hand.WeaponRenderer.bounds.size.y+"\t"+avatar.Portrait.bounds.size.y);VeldrathCapture.Render(camera,folder+"/Arma-"+kind+".png",1440,900);
                        Assert.True(combat.TryUse(WeaponMove.Basic,Vector3.forward,Time.time));yield return Wait(()=>H.Arena.Player.GetComponent<CharacterActions>().NormalizedTime>.36f,"Attack pose");VeldrathCapture.Render(camera,folder+"/Ataque-"+kind+".png",1440,900);yield return Wait(()=>!H.Arena.Player.GetComponent<CharacterActions>().Busy,"Attack recovery");
                    }
                    File.WriteAllLines(folder+"/WeaponSizes.tsv",weaponSizes);
                }
                finally{if(brain!=null)brain.enabled=brainOn;}
                File.WriteAllText(folder+"/Verified.json","{\"success\":true,\"actualExteriorCombat\":true,\"resourceCollected\":true,\"mainAccessOpened\":true,\"productionSaveUntouched\":true,\"newBuildCreated\":false}");Assert.IsEmpty(errors,string.Join("\n",errors));
            }
            finally{Application.logMessageReceived-=Error;Bootstrap.TestPersistenceRoot=priorSave;AppearanceProfileStore.TestRoot=priorAppearance;AudioListener.pause=oldAudioPause;AudioListener.volume=oldVolume;Time.timeScale=1;}
        }
        [UnityTest,Timeout(600000)]public IEnumerator EveryWeaponConnectsInEightDirectionsWithoutHittingThroughWalls()
        {
            folder=Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT");Directory.CreateDirectory(folder);priorSave=Bootstrap.TestPersistenceRoot;priorAppearance=AppearanceProfileStore.TestRoot;
            Bootstrap.TestPersistenceRoot=folder+"/CombatSave";AppearanceProfileStore.TestRoot=folder+"/CombatAppearance";GameObject floor=null,target=null,wall=null;
            try
            {
                yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Object.FindAnyObjectByType<MainMenuView>()!=null,"Boot");Assert.True(Bootstrap.Instance.BeginCampaign());yield return Ready(PhaseSevenScenes.Reference);
                // Spatial combat fixture above the map: original motor, weapon clock and receivers;
                // no terrain clutter, AI, rewards or production scene changes in these 32 cases.
                floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.name="CombatSpatialFixture";floor.transform.position=new Vector3(0,999.85f,0);floor.transform.localScale=new Vector3(30,.3f,30);
                int mask=H.Arena.Player.Settings.GroundLayers;for(int bit=0;bit<32;bit++)if((mask&(1<<bit))!=0){floor.layer=bit;break;}
                yield return Stand(new Vector3(0,1000.03f,0));var combat=H.Arena.PlayerCombat;var samples=new List<string>();
                foreach(WeaponKind kind in Enum.GetValues(typeof(WeaponKind)))
                {
                    combat.UnlockForTraining(kind);H.Arena.PlayerVitals.RestoreAtRest();Assert.True(combat.TryEquip(kind));
                    for(int d=0;d<8;d++)
                    {
                        yield return Wait(()=>!H.Arena.Player.GetComponent<CharacterActions>().Busy,"Between fixture attacks");H.Arena.PlayerVitals.RestoreAtRest();
                        var direction=Quaternion.Euler(0,d*45,0)*Vector3.forward;float distance=kind==WeaponKind.Axe||kind==WeaponKind.Rapier?combat.Definition.Basic.Range*.72f:4;
                        yield return Stand(new Vector3(0,1000.03f,0));target=new GameObject("LowEnemyBodyFixture");target.transform.position=H.Actor.transform.position+direction*distance;
                        var body=target.AddComponent<CapsuleCollider>();body.height=.60f;body.radius=.25f;body.center=Vector3.up*.30f;var receiver=target.AddComponent<CharacterVitals>();receiver.Configure(H.Arena.PlayerVitals.Profile,2);Physics.SyncTransforms();
                        int accepted=combat.World.AcceptedHits;input.Aim=direction;input.Press=InputCommand.AttackBasic;yield return Wait(()=>receiver.DamageEvents>0,"Weapon contact "+kind+" direction "+d,6);input.Press=InputCommand.None;
                        yield return Wait(()=>!H.Arena.Player.GetComponent<CharacterActions>().Busy,"Swing closes");Assert.AreEqual(1,receiver.DamageEvents,"One attack, one receiver event");Assert.AreEqual(accepted+1,combat.World.AcceptedHits);
                        var hand=H.Actor.GetComponent<WeaponHandSockets>();samples.Add(kind+"\t"+d+"\t"+distance+"\t"+receiver.DamageEvents+"\t"+hand.Embedded+"\t"+(hand.WeaponRenderer!=null?hand.WeaponRenderer.transform.localScale.ToString():"none"));Object.Destroy(target);target=null;yield return null;
                    }
                }
                foreach(var kind in new[]{WeaponKind.Staff,WeaponKind.Axe})
                {
                    H.Arena.PlayerVitals.RestoreAtRest();Assert.True(combat.TryEquip(kind));yield return Stand(new Vector3(0,1000.03f,0));float range=kind==WeaponKind.Axe?combat.Definition.Basic.Range*.75f:4;
                    target=new GameObject("EnemyBehindWallFixture");target.transform.position=H.Actor.transform.position+Vector3.forward*range;var body=target.AddComponent<CapsuleCollider>();body.height=1.5f;body.radius=.25f;body.center=Vector3.up*.75f;var receiver=target.AddComponent<CharacterVitals>();receiver.Configure(H.Arena.PlayerVitals.Profile,2);
                    wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.transform.position=H.Actor.transform.position+Vector3.forward*range*.5f+Vector3.up;wall.transform.localScale=new Vector3(3,3,.15f);Physics.SyncTransforms();input.Aim=Vector3.forward;input.Press=InputCommand.AttackBasic;
                    yield return new WaitForSeconds(2);Assert.AreEqual(0,receiver.DamageEvents,"Solid blocks "+kind);Object.Destroy(target);Object.Destroy(wall);target=wall=null;yield return null;
                }
                File.WriteAllLines(folder+"/Combat32.tsv",new[]{"weapon\tdirection\tdistance\thits\tembedded\tcarriedScale"}.Concat(samples));Assert.AreEqual(32,samples.Count);Note("32 weapon/direction cases and 2 wall rejection cases passed");
            }
            finally{input.Press=InputCommand.None;if(target!=null)Object.Destroy(target);if(wall!=null)Object.Destroy(wall);if(floor!=null)Object.Destroy(floor);Bootstrap.TestPersistenceRoot=priorSave;AppearanceProfileStore.TestRoot=priorAppearance;Time.timeScale=1;}
        }
        IEnumerator CaptureAudio()
        {
            var config=AudioSettings.GetConfiguration();int channels=config.speakerMode==AudioSpeakerMode.Mono?1:2;float priorDelta=Time.captureDeltaTime;Time.captureDeltaTime=1/24f;
            bool recording=UnityEngine.AudioRenderer.Start();Assert.True(recording,"Native Unity audio capture available");var values=new List<float>();
            try
            {
                for(int frame=0;frame<144;frame++)
                {
                    yield return null;int count=UnityEngine.AudioRenderer.GetSampleCountForCaptureFrame();
                    using(var data=new Unity.Collections.NativeArray<float>(count*channels,Unity.Collections.Allocator.Temp))
                    {Assert.True(UnityEngine.AudioRenderer.Render(data));values.AddRange(data.ToArray());}
                }
            }
            finally{UnityEngine.AudioRenderer.Stop();Time.captureDeltaTime=priorDelta;}
            float peak=0;double sum=0;foreach(float v in values){peak=Mathf.Max(peak,Mathf.Abs(v));sum+=v*v;}
            float rms=(float)Math.Sqrt(sum/values.Count);Note("native mixed audio peak="+peak+" RMS="+rms+" samples="+values.Count);Assert.Greater(rms,.007f,"Audible soundscape, not source metadata alone");Assert.Less(peak,.98f,"No native audio clipping");
            using(var writer=new BinaryWriter(File.Create(folder+"/Ambiente-Nativo.wav")))
            {
                writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));writer.Write(36+values.Count*2);writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));writer.Write(16);writer.Write((short)1);writer.Write((short)channels);writer.Write(config.sampleRate);writer.Write(config.sampleRate*channels*2);writer.Write((short)(channels*2));writer.Write((short)16);writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));writer.Write(values.Count*2);foreach(float v in values)writer.Write((short)Mathf.RoundToInt(Mathf.Clamp(v,-1,1)*32767));
            }
        }
    }
}
#endif
