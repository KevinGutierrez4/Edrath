#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.Character;
using Edrath.Core;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace Edrath.Enemies.Tests
{
    public class EnemyVisualJourneyTests
    {
        ArenaDirector arena;
        const string Output="Docs/Phase4/Evidence/EnemyVisuals";
        string runFolder;
        [UnitySetUp] public IEnumerator Setup()
        {
            Time.timeScale=1;Application.runInBackground=true;
            EditorSceneManager.LoadSceneInPlayMode(PhaseFourScenes.CombatDemo,new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;yield return null;yield return null;
            arena=Object.FindAnyObjectByType<ArenaDirector>();arena.Player.BindInput(null,null);arena.Player.InputSuspended=false;
            if(arena.Binding.OrbitControl!=null){arena.Binding.OrbitControl.ApplyApplicationFocus(true);arena.Binding.OrbitControl.ResumeWorld();arena.Binding.OrbitControl.enabled=false;}Time.timeScale=1;
            arena.Player.Teleport(new Vector3(0,.05f,-6),Quaternion.identity);Physics.SyncTransforms();
            Assert.That(arena.StartNextWave(),Is.True);
            foreach(var actor in arena.Actors){actor.Brain.enabled=false;actor.gameObject.SetActive(false);}
            runFolder=Output+"/"+TestContext.CurrentContext.Test.Name+"-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff");Directory.CreateDirectory(runFolder);
        }
        [UnityTearDown]public IEnumerator Cleanup(){Time.timeScale=1;yield return null;}
        EnemyActor Spawn(EnemyRole role)
        {
            var actor=arena.Spawn(arena.Profiles.Single(p=>p.Role==role),new Vector3(0,0,-1),Quaternion.Euler(0,180,0));
            actor.Brain.enabled=false;actor.Mover.Stop();return actor;
        }
        EnemySpriteMotion Motion(EnemyActor actor)=>actor.GetComponent<EnemyPresentation>().Motion;
        void Seek(EnemyActor actor,float elapsed)=>typeof(EnemyAttackController).GetField("started",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(actor.Attack,Time.time-elapsed);
        static IEnumerator PresentationStep(){if(Application.isBatchMode)yield return null;else yield return new WaitForEndOfFrame();}
        void PhotoObserver(){arena.Player.Teleport(new Vector3(-2,.05f,-6),Quaternion.identity);Physics.SyncTransforms();}
        [UnityTest]public IEnumerator EveryProfileHasDistinctBoundedPresentationAndEightDirections()
        {
            PhotoObserver();yield return null;
            var library=Resources.Load<EnemyVisualLibrary>("EnemyVisualLibrary");Assert.That(library,Is.Not.Null);Assert.DoesNotThrow(library.Validate);
            Assert.That(library.Styles.Select(s=>s.Accent).Distinct().Count(),Is.EqualTo(8));
            foreach(EnemyRole role in Enum.GetValues(typeof(EnemyRole)))
            {
                var actor=Spawn(role);yield return null;
                var motion=Motion(actor);Assert.That(motion.Vertices,Is.LessThanOrEqualTo(1000));Assert.That(motion.SkinRenderer.enabled,Is.True);
                var directions=new Texture2D(1024,512,TextureFormat.RGB24,false);
                for(int i=0;i<8;i++)
                {
                    actor.transform.rotation=Quaternion.Euler(0,i*45,0);yield return null;
                    Assert.That(actor.GetComponent<EnemyPresentation>().BodyRenderer.sprite,Is.Not.Null);
                    yield return Tile(actor,directions,i/4,i%4);
                }
                directions.Apply();File.WriteAllBytes(runFolder+"/"+role+"-eight-directions.png",directions.EncodeToPNG());Object.Destroy(directions);
                Object.Destroy(actor.gameObject);yield return null;
            }
        }
        [UnityTest]public IEnumerator ActualNavigationPlantsFeetAndAnimationHasBoundedCost()
        {
            var actor=Spawn(EnemyRole.Normal);yield return null;var motion=Motion(actor);
            var probe=actor.gameObject.AddComponent<EnemyVisualFrameProbe>();probe.Motion=motion;
            actor.Mover.MoveTo(new Vector3(3,0,-1),actor.Definition.PatrolSpeed,.1f);
            var from=actor.transform.position;Vector3 priorLeft=motion.FootGeometryWorld(true),priorRight=motion.FootGeometryWorld(false);bool lp=false,rp=false;
            var slides=new List<float>();var costs=new List<float>();float until=Time.time+1.5f;
            while(Time.time<until)
            {
                yield return PresentationStep();
                if(probe.Frame<0)continue;
                if(lp&&probe.LeftPlanted)slides.Add(Vector3.Distance(priorLeft,probe.Left));
                if(rp&&probe.RightPlanted)slides.Add(Vector3.Distance(priorRight,probe.Right));
                priorLeft=probe.Left;priorRight=probe.Right;lp=probe.LeftPlanted;rp=probe.RightPlanted;costs.Add(probe.Cost);
            }
            Assert.That(Vector3.Distance(from,actor.transform.position),Is.GreaterThan(.5f));Assert.That(motion.Cycle,Is.GreaterThan(.5f));Assert.That(slides.Count,Is.GreaterThan(5));
            slides.Sort();costs.Sort();float p95=slides[Mathf.FloorToInt((slides.Count-1)*.95f)];
            File.WriteAllText(runFolder+"/metrics.json",JsonUtility.ToJson(new Metrics{samples=slides.Count,slideP95=p95,slideMax=slides.Last(),poseMicrosecondsP95=costs[Mathf.FloorToInt((costs.Count-1)*.95f)],vertices=motion.Vertices},true));
            Assert.That(p95,Is.LessThan(.015f));Assert.That(slides.Last(),Is.LessThan(.035f));
            Assert.That(costs[Mathf.FloorToInt((costs.Count-1)*.95f)],Is.LessThan(4000),"Pose evaluation budget per actor: 4ms p95 on this machine.");
            actor.Mover.Stop();float deadline=Time.realtimeSinceStartup+1;
            while(actor.Mover.Velocity.magnitude>.02f&&Time.realtimeSinceStartup<deadline)yield return PresentationStep();
            Assert.That(actor.Mover.Velocity.magnitude,Is.LessThan(.02f));yield return PresentationStep();
            float cycle=motion.Cycle;yield return new WaitForSeconds(.2f);Assert.That(motion.Cycle,Is.EqualTo(cycle).Within(.001f));
        }
        [Serializable]class Metrics{public int samples,vertices;public float slideP95,slideMax,poseMicrosecondsP95;}
        [UnityTest]public IEnumerator PauseFreezesPoseFeetFeedbackAndDeathSettlesWithoutLooping()
        {
            var actor=Spawn(EnemyRole.Flying);yield return null;var motion=Motion(actor);
            float clock=motion.AnimationClock;var before=motion.SkinRenderer.GetComponent<MeshFilter>().sharedMesh.vertices;
            Time.timeScale=0;int particles=motion.Effects.Live;yield return new WaitForSecondsRealtime(.15f);
            Assert.That(motion.AnimationClock,Is.EqualTo(clock));Assert.That(motion.Effects.Live,Is.EqualTo(particles));
            CollectionAssert.AreEqual(before,motion.SkinRenderer.GetComponent<MeshFilter>().sharedMesh.vertices);
            Time.timeScale=1;actor.Vitals.Receive(new DamageHit(9999,sourceTeam:1));yield return new WaitForSeconds(.85f);
            Assert.That(motion.Pose,Is.EqualTo("Dead"));before=motion.SkinRenderer.GetComponent<MeshFilter>().sharedMesh.vertices;int emitted=motion.Effects.Emitted;
            yield return new WaitForSeconds(.3f);CollectionAssert.AreEqual(before,motion.SkinRenderer.GetComponent<MeshFilter>().sharedMesh.vertices);Assert.That(motion.Effects.Emitted,Is.EqualTo(emitted));
            Assert.That(actor.Attack.Stage,Is.EqualTo(EnemyAttackStage.Idle));Assert.That(actor.Mover.Velocity.magnitude,Is.LessThan(.01f));
        }
        [UnityTest]public IEnumerator HurtStaggerAndAttackFollowGameplayClocksAndRestoreTint()
        {
            var actor=Spawn(EnemyRole.Normal);yield return null;var motion=Motion(actor);var attack=JsonUtility.FromJson<EnemyAttackDefinition>(JsonUtility.ToJson(actor.Definition.Attacks[0]));
            Assert.That(actor.Attack.TryBegin(attack,actor.transform.position+Vector3.back),Is.True);Seek(actor,attack.Windup*.5f);actor.Attack.Tick();yield return null;Assert.That(motion.Pose,Is.EqualTo("Windup"));
            Seek(actor,attack.Windup+attack.ActiveSeconds*.5f);actor.Attack.Tick();yield return null;Assert.That(motion.Pose,Is.EqualTo("Active"));
            actor.Vitals.Receive(new DamageHit(1,sourceTeam:1,staggerSeconds:.3f));actor.Attack.Tick();yield return null;
            Assert.That(motion.Pose,Is.EqualTo("Stagger"));Assert.That(actor.Attack.Stage,Is.EqualTo(EnemyAttackStage.Idle));
            yield return new WaitForSeconds(.4f);var block=new MaterialPropertyBlock();motion.SkinRenderer.GetPropertyBlock(block);
            Assert.That(block.GetColor("_BaseColor"),Is.EqualTo(motion.Style.Tint));
        }
        [UnityTest]public IEnumerator SharedParticlesRespectFrameLiveAndPauseBudgets()
        {
            var actor=Spawn(EnemyRole.Armored);yield return null;var fx=Motion(actor).Effects;int before=fx.Emitted;
            for(int i=0;i<100;i++)fx.Burst(actor.Muzzle,Color.gray,12);
            Assert.That(fx.Emitted-before,Is.LessThanOrEqualTo(16));Assert.That(fx.Live,Is.LessThanOrEqualTo(fx.Limit));Assert.That(fx.Dropped,Is.GreaterThan(0));
            Time.timeScale=0;before=fx.Emitted;fx.Burst(actor.Muzzle,Color.red,12);yield return new WaitForSecondsRealtime(.1f);Assert.That(fx.Emitted,Is.EqualTo(before));
            Time.timeScale=1;yield return new WaitForSeconds(.6f);Assert.That(fx.Live,Is.Zero);
            File.WriteAllText(runFolder+"/budget.json","{\"peak\":"+fx.Peak+",\"limit\":"+fx.Limit+",\"dropped\":"+fx.Dropped+"}");
        }
        [UnityTest]public IEnumerator SupportRitualAndPoisonStatusHaveReproducibleVisualFeedback()
        {
            PhotoObserver();yield return null;
            var support=Spawn(EnemyRole.Support);var ally=Spawn(EnemyRole.Normal);ally.Mover.Warp(new Vector3(1,0,-1));yield return null;
            ally.Vitals.Receive(new DamageHit(20,sourceTeam:1));float health=ally.Vitals.Health.Value;
            var heal=support.Definition.Attacks.Single(a=>a.Delivery==EnemyDelivery.HealAllies);
            Assert.That(support.Attack.TryBegin(heal,ally.transform.position),Is.True);var sheet=new Texture2D(1024,512,TextureFormat.RGB24,false);
            for(int col=0;col<4;col++)
            {
                yield return new WaitForSeconds(heal.Windup*.2f);support.Attack.Tick();yield return null;
                Assert.That(Motion(support).Pose,Is.EqualTo("Windup"));yield return Tile(support,sheet,0,col);
            }
            yield return new WaitForSeconds(Mathf.Max(0,heal.Windup+.02f-support.Attack.Elapsed));support.Attack.Tick();
            Assert.That(ally.Vitals.Health.Value,Is.GreaterThan(health));
            support.Status.ApplyPoison(arena.Player.gameObject,1,2,1);int emitted=Motion(support).Effects.Emitted;
            for(int col=0;col<4;col++){yield return new WaitForSeconds(.09f);support.Attack.Tick();yield return Tile(support,sheet,1,col);}
            Assert.That(support.Status.Poisoned,Is.True);Assert.That(Motion(support).Effects.Emitted,Is.GreaterThan(emitted));
            sheet.Apply();File.WriteAllBytes(runFolder+"/support-ritual-and-poison.png",sheet.EncodeToPNG());Object.Destroy(sheet);
        }

        // A fixed camera, real actor and actual renderer; the only composition is a diagnostic contact sheet.
        IEnumerator Tile(EnemyActor actor,Texture2D sheet,int row,int column,bool comparison=false)
        {
            Assert.That(Time.timeScale,Is.GreaterThan(0),"Visual capture interrupted by a paused game; do not certify a frozen pose as an animation.");
            yield return PresentationStep();
            var frame=Application.isBatchMode?RenderFrame():ScreenCapture.CaptureScreenshotAsTexture();var pixels=frame.GetPixels32();
            var camera=arena.Binding.CameraRig.Output;float height=actor.GetComponent<EnemyPresentation>().Motion.Style.Scale*1.8f;
            var bottom=camera.WorldToViewportPoint(actor.transform.position);var top=camera.WorldToViewportPoint(actor.transform.position+Vector3.up*height);
            bottom.x*=frame.width;bottom.y*=frame.height;top.x*=frame.width;top.y*=frame.height;
            int span=Mathf.RoundToInt(Mathf.Max(160,Mathf.Abs(top.y-bottom.y)*1.7f));int cx=Mathf.RoundToInt(bottom.x),cy=Mathf.RoundToInt((bottom.y+top.y)*.5f);
            var tile=new Color32[256*256];
            for(int y=0;y<256;y++)for(int x=0;x<256;x++)
            {int sx=Mathf.Clamp(cx-span/2+x*span/256,0,frame.width-1),sy=Mathf.Clamp(cy-span/2+y*span/256,0,frame.height-1);tile[y*256+x]=pixels[sy*frame.width+sx];}
            var unique=new HashSet<Color32>();for(int i=0;i<tile.Length;i+=8)unique.Add(tile[i]);
            Assert.That(unique.Count,Is.GreaterThan(25),"The visual probe must capture the actor, not an empty patch of floor.");
            if(comparison&&row==0&&column<=1)File.WriteAllBytes(runFolder+"/"+actor.Definition.Role+(column==0?"-before-full.png":"-after-full.png"),frame.EncodeToPNG());
            sheet.SetPixels32(column*256,(sheet.height/256-1-row)*256,256,256,tile);Object.Destroy(frame);
        }
        [UnityTest]public IEnumerator VisualContactSheetsShowAllRolesStatesDirectionsAndBossPhases()
        {
            PhotoObserver();yield return null;
            Assert.That(SystemInfo.graphicsDeviceType,Is.Not.EqualTo(UnityEngine.Rendering.GraphicsDeviceType.Null),"A real graphics device is required; nographics is not a visual audit.");
            File.WriteAllText(runFolder+"/rows.txt","Rows top to bottom: legacy/static reference + new idle; walk; run; windup; active; recovery; hurt; stagger; directions; role special/boss transition; boss phase-two or idle; death; settled corpse. Four samples each. Camera unchanged.");
            foreach(EnemyRole role in Enum.GetValues(typeof(EnemyRole)))
            {
                var actor=Spawn(role);yield return null;var motion=Motion(actor);var sheet=new Texture2D(1024,3328,TextureFormat.RGB24,false);
                motion.LegacyView=true;yield return null;yield return Tile(actor,sheet,0,0,true);motion.LegacyView=false;
                for(int col=1;col<4;col++){yield return new WaitForSecondsRealtime(.08f);yield return Tile(actor,sheet,0,col,true);}
                for(int row=1;row<=2;row++)
                {
                    actor.Mover.MoveTo(actor.transform.position+Vector3.right*3,row==1?actor.Definition.PatrolSpeed:actor.Definition.ChaseSpeed,.1f);
                    for(int col=0;col<4;col++){yield return new WaitForSecondsRealtime(.13f);yield return Tile(actor,sheet,row,col);}
                }
                actor.Mover.Stop();actor.Mover.Warp(new Vector3(0,0,-1));actor.transform.rotation=Quaternion.Euler(0,180,0);yield return null;
                var attack=JsonUtility.FromJson<EnemyAttackDefinition>(JsonUtility.ToJson(actor.Definition.Attacks.First(a=>a.MinimumPhase==1&&a.Delivery!=EnemyDelivery.HealAllies)));attack.Cooldown=0;
                var target=attack.Delivery==EnemyDelivery.Melee?actor.transform.position+Vector3.back:arena.Player.transform.position;
                Assert.That(actor.Attack.TryBegin(attack,target),Is.True,role.ToString());
                for(int row=3;row<=5;row++)for(int col=0;col<4;col++)
                {
                    float t=.05f+col*.27f;float elapsed=row==3?attack.Windup*t:row==4?attack.Windup+attack.ActiveSeconds*t:attack.Windup+attack.ActiveSeconds+attack.Recovery*t;
                    Seek(actor,elapsed);actor.Attack.Tick();yield return null;yield return Tile(actor,sheet,row,col);
                }
                actor.Attack.Cancel();actor.Vitals.Receive(new DamageHit(1,sourceTeam:1));
                for(int col=0;col<4;col++){yield return new WaitForSecondsRealtime(.045f);yield return Tile(actor,sheet,6,col);}
                actor.Vitals.Receive(new DamageHit(1,sourceTeam:1,staggerSeconds:2));
                for(int col=0;col<4;col++){yield return new WaitForSecondsRealtime(.08f);yield return Tile(actor,sheet,7,col);}actor.Status.Clear();
                for(int col=0;col<4;col++){actor.transform.rotation=Quaternion.Euler(0,col*90,0);yield return null;yield return Tile(actor,sheet,8,col);}
                actor.transform.rotation=Quaternion.Euler(0,180,0);
                if(role==EnemyRole.Boss){actor.Vitals.Receive(new DamageHit(300,sourceTeam:1,defenseDamage:999,kind:DamageKind.Magic));actor.Brain.Tick();}
                for(int col=0;col<4;col++){yield return new WaitForSecondsRealtime(.18f);yield return Tile(actor,sheet,9,col);}
                if(role==EnemyRole.Boss)
                {
                    float deadline=Time.realtimeSinceStartup+5;
                    while(actor.Brain.State==EnemyState.PhaseTransition)
                    {actor.Brain.Tick();Assert.That(Time.realtimeSinceStartup,Is.LessThan(deadline),"Actual configured boss transition must finish");yield return null;}
                    actor.Attack.Cancel();while(!actor.Attack.Ready){Assert.That(Time.realtimeSinceStartup,Is.LessThan(deadline));yield return null;}
                    Assert.That(actor.Brain.Phase,Is.EqualTo(2));var radial=actor.Definition.Attacks.Single(a=>a.MinimumPhase==2);
                    Assert.That(actor.Attack.TryBegin(radial,arena.Player.transform.position),Is.True);actor.Brain.Tick();
                }
                for(int col=0;col<4;col++){yield return new WaitForSecondsRealtime(.14f);yield return Tile(actor,sheet,10,col);}
                actor.Vitals.Receive(new DamageHit(99999,sourceTeam:1,defenseDamage:999));
                for(int col=0;col<4;col++){if(col>0)yield return new WaitForSecondsRealtime(.22f);yield return Tile(actor,sheet,11,col);}
                yield return new WaitForSecondsRealtime(.15f);
                for(int col=0;col<4;col++){yield return new WaitForSecondsRealtime(.12f);yield return Tile(actor,sheet,12,col);}
                sheet.Apply();File.WriteAllBytes(runFolder+"/"+role+".png",sheet.EncodeToPNG());Object.Destroy(sheet);Object.Destroy(actor.gameObject);yield return null;
            }
        }
        Texture2D RenderFrame()
        {
            // Explicit rendering works in a background batch Editor. The production camera
            // and URP settings are restored even if readback fails; overlay UI is not captured.
            var camera=arena.Binding.CameraRig.Output;var previous=camera.targetTexture;var active=RenderTexture.active;
            var target=RenderTexture.GetTemporary(1280,720,24,RenderTextureFormat.ARGB32);
            try
            {
                camera.targetTexture=target;camera.Render();RenderTexture.active=target;
                var frame=new Texture2D(1280,720,TextureFormat.RGB24,false);frame.ReadPixels(new Rect(0,0,1280,720),0,0);frame.Apply();return frame;
            }
            finally{camera.targetTexture=previous;RenderTexture.active=active;RenderTexture.ReleaseTemporary(target);}
        }
    }
    [DefaultExecutionOrder(10000)]sealed class EnemyVisualFrameProbe:MonoBehaviour
    {
        public EnemySpriteMotion Motion;public Vector3 Left,Right;public bool LeftPlanted,RightPlanted;public float Cost;public int Frame=-1;
        void LateUpdate(){if(Motion==null)return;Left=Motion.FootGeometryWorld(true);Right=Motion.FootGeometryWorld(false);LeftPlanted=Motion.LeftPlanted;RightPlanted=Motion.RightPlanted;Cost=Motion.LastEvaluationMicroseconds;Frame=Time.frameCount;}
    }
}
#endif
