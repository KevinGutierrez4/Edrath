#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using Edrath.Enemies;
using Edrath.Player;
using Object=UnityEngine.Object;
using Edrath.Core;
using Edrath.Character;
using Edrath.InputSystem;
using Edrath.Inventory;
using Edrath.SceneFlow;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace Edrath.Veldrath.Tests
{
    public sealed class FirstVeldrathMissionMovie
    {
        VeldrathWorldDirector world;VeldrathQuestWorld quests;string root;readonly Driver input=new Driver(); MissionMovieCapture movie;float walked,nextSample;Vector3 previous;int fights;bool diagnostic;
        Edrath.Phase6.InventoryDemoHost H=>world.Host; CanonicalVeldrathDirector C=>world.Canonical;
        void Log(string action){if(movie!=null)Assert.IsNull(movie.Failure);File.AppendAllText(root+"/Journey.tsv",(movie!=null?movie.Frames/24f:0).ToString("F2")+"\t"+action+"\t"+(world!=null?H.Actor.transform.position.ToString():"")+"\n");}
        IEnumerator Hold(float seconds){for(int i=0;i<Mathf.CeilToInt(seconds*24);i++){if(movie!=null)Assert.IsNull(movie.Failure);yield return null;}}
        sealed class Driver:IGameplayInputSource{public Vector2 Move;public Vector3 Aim=Vector3.forward;public InputCommand Press;public GameplayInputFrame Frame=>new GameplayInputFrame(Move,Aim,Press);public InputCommand ConsumePressed(){var p=Press;Press=InputCommand.None;return p;}}
        [Serializable]sealed class MovieResult{public bool success,completed;public string quest,questId;public int experience,coins,fights,frames,fps;public float walked;}
        [Serializable]sealed class Plan{public string quest;public Vector3 spawn,alda,trail;public Vector3[] toAlda,toTrail,triggers;public bool automaticEncounters;}
        IEnumerator Wait(Func<bool> condition,string label,float seconds=180){float end=Time.realtimeSinceStartup+seconds;while(!condition()){Assert.Less(Time.realtimeSinceStartup,end,label);yield return null;}}
        Vector3[] Route(Vector3 from,Vector3 target)
        {
            float best=float.PositiveInfinity;Vector3[] result=null;Assert.True(NavMesh.SamplePosition(from,out var start,2,NavMesh.AllAreas));
            for(int i=0;i<16;i++){var desired=target+Quaternion.Euler(0,i*22.5f,0)*Vector3.back*1.4f;if(!NavMesh.SamplePosition(desired,out var hit,1,NavMesh.AllAreas))continue;if(Physics.Linecast(hit.position+Vector3.up,target+Vector3.up+(hit.position-target).normalized*.65f,world.Host.Arena.Player.Settings.GroundLayers,QueryTriggerInteraction.Ignore))continue;var p=new NavMeshPath();if(!NavMesh.CalculatePath(start.position,hit.position,NavMesh.AllAreas,p)||p.status!=NavMeshPathStatus.PathComplete)continue;float length=0;for(int k=1;k<p.corners.Length;k++)length+=Vector3.Distance(p.corners[k-1],p.corners[k]);if(length<best){best=length;result=p.corners;}}
            Assert.NotNull(result,"Physical route to "+target);return result;
        }
        Vector2 AvoidWall(Vector3 goal,Vector3 finalGoal)
        {
            var actor=H.Arena.Player;var s=actor.Settings;var start=actor.transform.position;
            var desired=Vector3.ProjectOnPlane(goal-start,Vector3.up).normalized;var toward=Vector3.ProjectOnPlane(finalGoal-start,Vector3.up).normalized;
            bool Clear(Vector3 direction)
            {
                var bottom=start+Vector3.up*(s.Radius+s.StepHeight+s.SkinWidth);var top=start+Vector3.up*(s.Height-s.Radius+s.StepHeight);
                foreach(var hit in Physics.CapsuleCastAll(bottom,top,s.Radius-.02f,direction,.85f,s.GroundLayers,QueryTriggerInteraction.Ignore))
                    if(!hit.collider.transform.IsChildOf(actor.transform)&&hit.normal.y<Mathf.Cos(s.SlopeLimit*Mathf.Deg2Rad))return false;
                return true;
            }
            if(desired.sqrMagnitude<.01f)return Vector2.zero;if(Clear(desired))return new Vector2(desired.x,desired.z);
            Vector3 best=Vector3.zero;float score=float.NegativeInfinity;
            foreach(float angle in new[]{35f,-35f,70f,-70f,105f,-105f,140f,-140f})
            {var direction=Quaternion.Euler(0,angle,0)*desired;if(!Clear(direction))continue;float value=Vector3.Dot(direction,toward)+.2f*Vector3.Dot(direction,desired);if(value>score){score=value;best=direction;}}
            return new Vector2(best.x,best.z);
        }
        void DumpGeometry(Vector3 goal,EnemyActor enemy)
        {
            var rows=new List<string>();var actor=H.Arena.Player;rows.Add("actor="+actor.transform.position+" goal="+goal+" enemy="+enemy.transform.position+" radius="+actor.Settings.Radius+" step="+actor.Settings.StepHeight+" slope="+actor.Settings.SlopeLimit+" timeScale="+Time.timeScale);
            foreach(var p in new[]{actor.transform.position,goal,enemy.transform.position})foreach(var hit in Physics.RaycastAll(p+Vector3.up*12,Vector3.down,30,actor.Settings.GroundLayers,QueryTriggerInteraction.Ignore).OrderBy(h=>h.distance))
            {string hierarchy=hit.collider.name;for(var t=hit.collider.transform.parent;t!=null;t=t.parent)hierarchy=t.name+"/"+hierarchy;rows.Add("ground query="+p+" hit="+hit.point+" collider="+hierarchy+" type="+hit.collider.GetType().Name+" bounds="+hit.collider.bounds);}
            foreach(var sprite in actor.GetComponentsInChildren<SpriteRenderer>(true))rows.Add("sprite "+sprite.name+" enabled="+sprite.enabled+" active="+sprite.gameObject.activeInHierarchy+" layer="+sprite.gameObject.layer+" alpha="+sprite.color.a+" asset="+(sprite.sprite!=null?sprite.sprite.name:"null")+" bounds="+sprite.bounds);
            File.WriteAllLines(root+"/GeometryStall-"+fights+".txt",rows);
        }
        VeldrathRiverNetwork.Bridge PhysicalBridge(Vector3 p)
        {
            var net=Object.FindAnyObjectByType<VeldrathGround>()?.RegionalSurface?.RiverTerrain;
            if(net!=null)foreach(var b in net.Bridges)if(b.TryHeight(new Vector2(p.x,p.z),out _))return b;return null;
        }
        bool OnBridge()
        {var p=H.Actor.transform.position;var b=PhysicalBridge(p);return b!=null&&b.TryHeight(new Vector2(p.x,p.z),out float y)&&Mathf.Abs(p.y-y)<.3f;}
        Queue<Vector3> BridgeAccess(Vector3 target)
        {
            var b=PhysicalBridge(target);if(b==null||OnBridge())return null;
            var points=new Vector3[b.Left.Length];for(int i=0;i<points.Length;i++)points[i]=(b.Left[i]+b.Right[i])*.5f;
            int start=(Vector3.ProjectOnPlane(points[0]-H.Actor.transform.position,Vector3.up).sqrMagnitude<Vector3.ProjectOnPlane(points[points.Length-1]-H.Actor.transform.position,Vector3.up).sqrMagnitude)?0:points.Length-1;
            int goal=0;float distance=float.MaxValue;for(int i=0;i<points.Length;i++){float d=Vector3.ProjectOnPlane(points[i]-target,Vector3.up).sqrMagnitude;if(d<distance){distance=d;goal=i;}}
            int step=start==0?1:-1;var outward=Vector3.ProjectOnPlane(points[start]-points[start+step],Vector3.up).normalized;
            var entry=points[start]+outward*2.5f;entry=Object.FindAnyObjectByType<VeldrathGround>().At(new Vector2(entry.x,entry.z));
            var queue=new Queue<Vector3>();queue.Enqueue(entry);for(int i=start;;i+=step){queue.Enqueue(points[i]);if(i==goal)break;}
            Log("physical-bridge-entry "+b.Id+" start="+start+" target-section="+goal+" staging="+entry);return queue;
        }
        bool FollowBridge(Queue<Vector3> queue)
        {
            while(queue!=null&&queue.Count>0&&Vector3.ProjectOnPlane(queue.Peek()-H.Actor.transform.position,Vector3.up).magnitude<.35f&&Mathf.Abs(queue.Peek().y-H.Actor.transform.position.y)<.35f)queue.Dequeue();
            if(queue==null||queue.Count==0)return false;input.Move=AvoidWall(queue.Peek(),queue.Peek());return true;
        }

        bool Route(Vector3 point,float radius,out Vector3 goal,out NavMeshPath route)
        {
            route=null;goal=point;if(!NavMesh.SamplePosition(H.Actor.transform.position,out var from,2,NavMesh.AllAreas))return false;
            float best=float.MaxValue;
            for(int i=0;i<8;i++)
            {
                var desired=point+Quaternion.Euler(0,i*45,0)*Vector3.back*radius;if(!NavMesh.SamplePosition(desired,out var hit,1.1f,NavMesh.AllAreas))continue;
                if(Vector3.ProjectOnPlane(hit.position-point,Vector3.up).magnitude>radius+1.1f)continue;
                if(Physics.Linecast(hit.position+Vector3.up,point+Vector3.up+(hit.position-point).normalized*.65f,H.Arena.Player.Settings.GroundLayers,QueryTriggerInteraction.Ignore))continue;
                var p=new NavMeshPath();if(!NavMesh.CalculatePath(from.position,hit.position,NavMesh.AllAreas,p)||p.status!=NavMeshPathStatus.PathComplete)continue;
                float length=0;for(int c=1;c<p.corners.Length;c++)length+=Vector3.Distance(p.corners[c-1],p.corners[c]);if(length>=best)continue;best=length;route=p;goal=hit.position;
            }
            return route!=null;
        }
        IEnumerator Walk(Vector3 target,float radius=1.25f)
        {
            Assert.That(Route(target,radius,out var goal,out var route),Is.True,"Connected physical route to "+target+" from "+H.Actor.transform.position);Log("walk-start "+target);
            float deadline=Time.realtimeSinceStartup+400;int corner=1;float progressAt=Time.time;var progress=H.Actor.transform.position;Queue<Vector3> bridgeWalk=null;
            while(Vector3.ProjectOnPlane(goal-H.Actor.transform.position,Vector3.up).magnitude>.3f||Mathf.Abs(goal.y-H.Actor.transform.position.y)>.4f)
            {
                Assert.That(H.Arena.PlayerVitals.Alive,Is.True,"Player died while walking");Assert.That(Time.realtimeSinceStartup,Is.LessThan(deadline),"Walk deadline "+target);
                if(H.Arena.State==ArenaState.Fighting){input.Move=Vector2.zero;yield return Fight();Assert.That(Route(target,radius,out goal,out route),Is.True,"Route after genuine encounter");corner=1;bridgeWalk=null;progressAt=Time.time;progress=H.Actor.transform.position;}
                var points=route.corners;while(corner<points.Length-1&&Vector3.ProjectOnPlane(points[corner]-H.Actor.transform.position,Vector3.up).magnitude<.32f)corner++;
                var toward=corner<points.Length?points[corner]:goal;
                if(bridgeWalk==null||bridgeWalk.Count==0)bridgeWalk=BridgeAccess(toward);
                if(!FollowBridge(bridgeWalk))input.Move=AvoidWall(toward,goal);
                walked+=Vector3.ProjectOnPlane(H.Actor.transform.position-previous,Vector3.up).magnitude;previous=H.Actor.transform.position;
                if((H.Actor.transform.position-progress).sqrMagnitude>1){progress=H.Actor.transform.position;progressAt=Time.time;}
                Assert.That(Time.time-progressAt,Is.LessThan(9),"Actual motor blocked at "+H.Actor.transform.position+" goal "+goal+" corner "+corner);
                yield return null;
            }
            input.Move=Vector2.zero;yield return null;if(H.Arena.State==ArenaState.Fighting)yield return Fight();yield return Wait(()=>!H.Arena.Player.GetComponent<CharacterActions>().Busy,"Interaction recovery",15);
        }
        IEnumerator Fight()
        {
            Log("encounter-start "+H.Arena.WaveIndex);float end=Time.realtimeSinceStartup+(diagnostic?180:300),nextAttack=0,stuckAt=Time.time;var progressed=H.Actor.transform.position;bool captured=false;float orbitSign=1;Queue<Vector3> bridgeWalk=null;
            while(H.Arena.State==ArenaState.Fighting)
            {
                Assert.That(H.Arena.PlayerVitals.Alive,Is.True,"Real combat defeated player; no artificial heal/kill fixture");Assert.That(Time.realtimeSinceStartup,Is.LessThan(end),"Real encounter deadline");
                var enemy=H.Arena.Actors.Where(a=>a!=null&&a.Vitals.Alive).OrderBy(a=>(a.transform.position-H.Actor.transform.position).sqrMagnitude).FirstOrDefault();if(enemy==null){yield return null;continue;}
                Assert.That(ReferenceEquals(H.Arena.Player.InputSource,input),Is.True,"Driver input remains bound");Assert.That(H.Arena.Player.InputSuspended,Is.False,"Unexpected gameplay modal during ordinary combat");
                var aim=Vector3.ProjectOnPlane(enemy.transform.position-H.Actor.transform.position,Vector3.up);input.Aim=aim.normalized;
                float height=enemy.transform.position.y-H.Actor.transform.position.y;
                bool clear=!Physics.Linecast(H.Arena.PlayerCombat.Muzzle,enemy.Muzzle,out var cover,H.Arena.Player.Settings.GroundLayers,QueryTriggerInteraction.Ignore)||cover.collider.transform.IsChildOf(enemy.transform);
                var hurt=enemy.GetComponent<CapsuleCollider>().bounds;float muzzleY=H.Arena.PlayerCombat.Muzzle.y;bool verticalShot=muzzleY>=hurt.min.y&&muzzleY<=hurt.max.y+.1f;
                bool approach=!clear||!verticalShot||aim.magnitude>7.5f||Mathf.Abs(height)>.65f||Time.time-stuckAt>1.5f;
                var side=Vector3.Cross(Vector3.up,aim.normalized)*orbitSign;
                var goal=approach?enemy.transform.position-aim.normalized*(!verticalShot||Mathf.Abs(height)>.65f?1.1f:4.2f):H.Actor.transform.position+side*1.5f+(aim.magnitude<4.5f?-aim.normalized*1.8f:Vector3.zero);
                string pathState="NoSample";
                if(NavMesh.SamplePosition(H.Actor.transform.position,out var origin,1.5f,NavMesh.AllAreas)&&NavMesh.SamplePosition(goal,out var hit,1.5f,NavMesh.AllAreas))
                {var p=new NavMeshPath();NavMesh.CalculatePath(origin.position,hit.position,NavMesh.AllAreas,p);pathState=p.status.ToString();if(p.status==NavMeshPathStatus.PathComplete&&p.corners.Length>0){int corner=0;while(corner<p.corners.Length-1&&Vector3.ProjectOnPlane(p.corners[corner]-H.Actor.transform.position,Vector3.up).magnitude<.55f)corner++;goal=p.corners[corner];}else goal=H.Actor.transform.position;}
                if(bridgeWalk==null||bridgeWalk.Count==0)bridgeWalk=BridgeAccess(enemy.transform.position);
                if(!FollowBridge(bridgeWalk))input.Move=OnBridge()&&!approach?Vector2.zero:AvoidWall(goal,enemy.transform.position);
                if((H.Actor.transform.position-progressed).sqrMagnitude>.16f){progressed=H.Actor.transform.position;stuckAt=Time.time;}
                if(Time.time-stuckAt>2&&!captured){captured=true;orbitSign=-orbitSign;DumpGeometry(goal,enemy);H.Arena.Binding.CameraRig.SnapToTarget();VeldrathCapture.Render(H.Arena.Binding.CameraRig.Output,root+"/EncounterStall-"+fights+".png",1440,900);}
                bool usingItem=H.Actor.Use.Phase!=InventoryUsePhase.Idle;
                if(!usingItem&&H.Arena.PlayerVitals.Health.Fraction<.45f&&H.Actor.Session.Count("potion.health")>0)usingItem=H.Actor.Use.TryUse("potion.health");
                if(!usingItem&&H.Arena.PlayerVitals.Mana.Fraction<.2f&&H.Actor.Session.Count("potion.mana")>0)usingItem=H.Actor.Use.TryUse("potion.mana");
                if(!usingItem&&clear&&verticalShot&&Mathf.Abs(height)<.8f&&Time.time>=nextAttack&&aim.magnitude<12){input.Press|=InputCommand.AttackBasic;nextAttack=Time.time+.19f;}
                if(Time.realtimeSinceStartup>=nextSample){nextSample=Time.realtimeSinceStartup+2;Log("combat hp="+H.Arena.PlayerVitals.Health.Value+" enemy="+enemy.Definition.Id+" hp="+enemy.Vitals.Health.Value+" enemyPos="+enemy.transform.position+" range="+aim.magnitude+" height="+height+" clear="+clear+" goal="+goal+" path="+pathState+" action="+H.Arena.Player.GetComponent<CharacterActions>().Action+" casts="+H.Arena.PlayerCombat.Activations+" weapon="+H.Arena.PlayerCombat.Equipped+" message="+H.Arena.PlayerCombat.LastMessage+" mana="+H.Arena.PlayerVitals.Mana.Value+" collision="+H.Arena.Player.Motor.Collisions);}
                yield return null;
            }
            input.Move=Vector2.zero;input.Press=InputCommand.None;fights++;yield return Wait(()=>!H.Arena.Player.GetComponent<CharacterActions>().Busy,"Fight recovery",15);quests.SyncExistingCampaign();Log("encounter-complete "+H.Arena.WaveIndex);
        }

        [UnityTest,Timeout(2400000)]public IEnumerator FirstMissionFromStartToReward()
        {
            if(Environment.GetEnvironmentVariable("EDRATH_FIRST_MISSION_VIDEO")!="1")Assert.Ignore("Optional recording on user request only");root=Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT");Directory.CreateDirectory(root);string prior=Bootstrap.TestPersistenceRoot,appearance=AppearanceProfileStore.TestRoot;Bootstrap.TestPersistenceRoot=root+"/IsolatedSave";AppearanceProfileStore.TestRoot=root+"/IsolatedAppearance";
            try
            {
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&UnityEngine.Object.FindAnyObjectByType<Edrath.UI.MainMenuView>()!=null,"Boot/menu");
                Bootstrap.Instance.SetStartingWeapon(Edrath.Weapons.WeaponKind.Staff);Assert.True(Bootstrap.Instance.BeginCampaign());yield return Wait(()=>{world=UnityEngine.Object.FindAnyObjectByType<VeldrathWorldDirector>();quests=UnityEngine.Object.FindAnyObjectByType<VeldrathQuestWorld>();return world!=null&&world.Ready&&quests!=null&&quests.Ready&&!Bootstrap.Instance.Scenes.IsLoading;},"Cumulative Veldrath world");
                var orbit=world.Host.Arena.Binding.OrbitControl;orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();yield return Wait(()=>orbit.WorldControlReady,"World controls");orbit.enabled=false;world.Host.Arena.Player.BindInput(input,null);
                var q=quests.Catalogue.quests.First(x=>x.type=="Principal");Assert.AreEqual("veldrath:q:1:main:1",q.id);Assert.False(quests.Session.QuestComplete(q.id));
                var a=quests.NodePositions["r.alda"];var t=quests.NodePositions["r.trail"];var plan=new Plan{quest=q.name,spawn=world.Host.Actor.transform.position,alda=a,trail=t,automaticEncounters=world.Canonical.AutomaticEncounters,triggers=world.EncounterTriggers.ToArray()};plan.toAlda=Route(plan.spawn,a);plan.toTrail=Route(plan.toAlda.Last(),t);File.WriteAllText(root+"/Plan.json",JsonUtility.ToJson(plan,true));
                if(Environment.GetEnvironmentVariable("EDRATH_FIRST_MISSION_PREFLIGHT")=="1")yield break;
                Assert.True(C.AutomaticEncounters,"Normal encounters remain enabled");int xp=quests.Session.Experience,coins=quests.Session.Count("material.coins");quests.Session.TrackVeldrathQuest(q);previous=H.Actor.transform.position;
                movie=new GameObject("First mission recording · test only").AddComponent<MissionMovieCapture>();movie.Begin(H.Arena.Binding.CameraRig.Output,root);yield return Hold(3);Log("mission-start "+q.name);
                yield return Walk(a);Log("Alda reached on foot");Assert.True(quests.OpenNode("r.alda"),"Real Alda interaction");yield return Hold(10);movie.Snapshot("01-Alda");H.Panel.Close();yield return Wait(()=>!H.Arena.Player.InputSuspended,"Resume after Alda");
                yield return Walk(t);Log("Mojon reached on foot");Assert.True(quests.OpenNode("r.trail"),"Real trail marker interaction");yield return Hold(10);movie.Snapshot("02-Mojon");H.Panel.Close();yield return Wait(()=>!H.Arena.Player.InputSuspended,"Resume after trail marker");
                yield return Walk(quests.NodePositions["r.iria"]);Assert.True(quests.OpenNode("r.iria"));yield return Hold(6);H.Panel.Close();yield return Wait(()=>!H.Arena.Player.InputSuspended,"Resume after Iria");
                Assert.True(quests.Session.QuestComplete(q.id));Assert.AreEqual(CampaignQuestStatus.Completed,quests.Session.VeldrathQuestStatus(q));Assert.GreaterOrEqual(quests.Session.Experience-xp,q.experience);Assert.GreaterOrEqual(quests.Session.Count("material.coins")-coins,8);Log("mission-completed-and-rewarded");
                Assert.True(quests.OpenJournal());yield return Hold(2);movie.Snapshot("03-Mision-completada");yield return Hold(8);movie.Finish();
                File.WriteAllText(root+"/MissionResult.json",JsonUtility.ToJson(new MovieResult{success=true,quest=q.name,questId=q.id,completed=true,experience=quests.Session.Experience-xp,coins=quests.Session.Count("material.coins")-coins,walked=walked,fights=fights,frames=movie.Frames,fps=24},true));
            }
            finally{if(movie!=null)Object.Destroy(movie.gameObject);Bootstrap.TestPersistenceRoot=prior;AppearanceProfileStore.TestRoot=appearance;if(Bootstrap.Instance!=null)UnityEngine.Object.Destroy(Bootstrap.Instance.gameObject);}
        }
    }
}
#endif
