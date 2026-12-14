#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using Edrath.InputSystem;
using Edrath.Prologue;
using Edrath.SceneFlow;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.AI;
namespace Edrath.Veldrath.Tests
{
    public sealed class PrologueFloorSafetyReview
    {
        [Serializable] sealed class Sample { public Vector3 point,direction; }
        [Serializable] sealed class Edges { public List<Sample> floor; }
        [Serializable] sealed class Walk { public Vector3 start,direction,end;public float lowest;public bool fell; }
        [Serializable] sealed class Result { public List<Walk> walks=new List<Walk>(); public int falls; }
        [Serializable] sealed class Query { public string assetPath; }
        static Edges HistoricalEdges()=>new Edges{floor=new List<Sample>{
            new Sample{point=new Vector3(6f,-0.925f,-85.5f),direction=new Vector3(0f,0f,1f)},
            new Sample{point=new Vector3(6f,-0.925f,-79.5f),direction=new Vector3(0f,0f,-1f)},
            new Sample{point=new Vector3(5f,-0.925f,-85.5f),direction=new Vector3(0f,0f,1f)},
            new Sample{point=new Vector3(7f,-0.925f,-85.5f),direction=new Vector3(0f,0f,1f)},
            new Sample{point=new Vector3(5f,-0.925f,-79.5f),direction=new Vector3(0f,0f,-1f)},
            new Sample{point=new Vector3(7f,-0.925f,-79.5f),direction=new Vector3(0f,0f,-1f)},
            new Sample{point=new Vector3(4f,-0.925f,-85.5f),direction=new Vector3(0f,0f,1f)},
            new Sample{point=new Vector3(8f,-0.925f,-85.5f),direction=new Vector3(0f,0f,1f)},
            new Sample{point=new Vector3(4f,-0.925f,-79.5f),direction=new Vector3(0f,0f,-1f)},
            new Sample{point=new Vector3(8f,-0.925f,-79.5f),direction=new Vector3(0f,0f,-1f)},
            new Sample{point=new Vector3(-9f,-0.02f,-56.5f),direction=new Vector3(0f,0f,-1f)},
            new Sample{point=new Vector3(-9.5f,-0.02f,-56f),direction=new Vector3(-1f,0f,0f)},
            new Sample{point=new Vector3(-10f,0f,-55.5f),direction=new Vector3(0f,0f,-1f)},
            new Sample{point=new Vector3(3f,-3f,-144.5f),direction=new Vector3(0f,0f,1f)},
            new Sample{point=new Vector3(3.5f,-1.5f,-85f),direction=new Vector3(1f,0f,0f)},
            new Sample{point=new Vector3(8.5f,-1.5f,-85f),direction=new Vector3(-1f,0f,0f)},
            new Sample{point=new Vector3(-16f,-1.5f,-123.5f),direction=new Vector3(0f,0f,-1f)},
            new Sample{point=new Vector3(-11f,0f,-55.5f),direction=new Vector3(0f,0f,-1f)},
            new Sample{point=new Vector3(-1f,0f,11.5f),direction=new Vector3(0f,0f,1f)},
            new Sample{point=new Vector3(1f,0f,11.5f),direction=new Vector3(0f,0f,1f)},
            new Sample{point=new Vector3(0f,0f,11.5f),direction=new Vector3(0f,0f,1f)},
            new Sample{point=new Vector3(-9.5f,-1.5f,-91f),direction=new Vector3(-1f,0f,0f)},
            new Sample{point=new Vector3(-10f,-1.5f,-90.5f),direction=new Vector3(0f,0f,-1f)},
            new Sample{point=new Vector3(-10.5f,-1.5f,-90f),direction=new Vector3(-1f,0f,0f)},
        }};
        sealed class Driver:IGameplayInputSource { public Vector2 Move;public GameplayInputFrame Frame=>new GameplayInputFrame(Move,Vector3.forward,InputCommand.None); public InputCommand ConsumePressed()=>InputCommand.None; }
        [UnityTest,Timeout(180000)]public IEnumerator ProbeReportedRuinsFloorEdgesWithOriginalMotor()
        {
            string root=Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT")+"/FloorMotor";Directory.CreateDirectory(root);
            string old=Bootstrap.TestPersistenceRoot;Bootstrap.TestPersistenceRoot=root+"/Saves";float dt=Time.captureDeltaTime;Time.captureDeltaTime=1f/30;
            var result=new Result();
            try
            {
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode(PrologueScenes.Ruins,new LoadSceneParameters(LoadSceneMode.Single));
                var binding=UnityEngine.Object.FindAnyObjectByType<PrologueExplorationBinding>();for(int i=0;i<8;i++)yield return null;Assert.True(binding.Ready);
                binding.OrbitControl.ApplyApplicationFocus(true);binding.OrbitControl.ResumeWorld();for(int i=0;i<8;i++)yield return null;
                binding.OrbitControl.enabled=false;binding.Player.InputSuspended=false;binding.Input.SetGameplayBlocked(false);
                var driver=new Driver();binding.Player.BindInput(driver,null);
                string overridePath=Environment.GetEnvironmentVariable("EDRATH_FLOOR_EDGES");var edges=string.IsNullOrEmpty(overridePath)?HistoricalEdges():JsonUtility.FromJson<Edges>(File.ReadAllText(overridePath));
                foreach(var edge in edges.floor)
                {
                    driver.Move=Vector2.zero;var p=edge.point-edge.direction*.5f+Vector3.up*.06f;binding.Player.Teleport(p,Quaternion.LookRotation(edge.direction));
                    for(int i=0;i<6;i++)yield return null;
                    var walk=new Walk{start=binding.Player.transform.position,direction=edge.direction,lowest=binding.Player.transform.position.y};
                    driver.Move=new Vector2(edge.direction.x,edge.direction.z)*.65f;
                    for(int i=0;i<45;i++){yield return null;walk.lowest=Mathf.Min(walk.lowest,binding.Player.transform.position.y);if(walk.lowest<walk.start.y-2){walk.fell=true;break;}}
                    driver.Move=Vector2.zero;walk.end=binding.Player.transform.position;if(walk.fell)result.falls++;result.walks.Add(walk);
                }
                File.WriteAllText(root+"/Result.json",JsonUtility.ToJson(result,true));Assert.Greater(result.walks.Count,0);
                if(Environment.GetEnvironmentVariable("EDRATH_FLOOR_DIAGNOSTIC")!="1")Assert.AreEqual(0,result.falls,"A reachable edge still allows falling");
            }
            finally{Time.captureDeltaTime=dt;Bootstrap.TestPersistenceRoot=old;if(Bootstrap.Instance!=null)UnityEngine.Object.Destroy(Bootstrap.Instance.gameObject);}
        }
        [UnityTest,Timeout(240000)]public IEnumerator OriginalTwentyWaypointsAndContactRemainReachable()
        {
            string root=Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT")+"/OriginalRoute";Directory.CreateDirectory(root);string old=Bootstrap.TestPersistenceRoot;Bootstrap.TestPersistenceRoot=root+"/Saves";float dt=Time.captureDeltaTime;Time.captureDeltaTime=1f/30;NavMeshDataInstance nav=default;
            try
            {
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode(PrologueScenes.Ruins,new LoadSceneParameters(LoadSceneMode.Single));for(int i=0;i<10;i++)yield return null;
                var binding=UnityEngine.Object.FindAnyObjectByType<PrologueExplorationBinding>();Assert.True(binding.Ready);binding.OrbitControl.ApplyApplicationFocus(true);binding.OrbitControl.ResumeWorld();for(int i=0;i<8;i++)yield return null;binding.OrbitControl.enabled=false;binding.Player.InputSuspended=false;binding.Input.SetGameplayBlocked(false);
                var contact=UnityEngine.Object.FindAnyObjectByType<PrologueContactDirector>();contact.enabled=false;
                var gate=UnityEngine.Object.FindAnyObjectByType<PrologueMechanicalGate>();Assert.True(gate.TryOpen());while(gate.Phase!=PrologueGatePhase.Open)yield return null;
                var actor=binding.Player;var driver=new Driver();actor.BindInput(driver,null);var points=UnityEngine.Object.FindObjectsByType<Transform>().Where(t=>t.name.StartsWith("WalkPoint_",StringComparison.Ordinal)).OrderBy(t=>t.name,StringComparer.Ordinal).Select(t=>t.position).ToArray();Assert.AreEqual(20,points.Length);
                if(SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null)
                {
                    var repair=GameObject.Find("Continuidad de suelo y remates · Ruinas");Assert.NotNull(repair);var camera=new GameObject("Temporary comparison camera").AddComponent<Camera>();camera.enabled=false;camera.nearClipPlane=.1f;camera.farClipPlane=85;camera.fieldOfView=68;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=RenderSettings.fogColor;
                    var eyes=new[]{new Vector3(-6,2,-52),new Vector3(-3,1.8f,-85),new Vector3(-10,1.8f,-118),new Vector3(-3,0,-149),new Vector3(0,3,5)};var looks=new[]{new Vector3(-10,-.3f,-56),new Vector3(-12,-1.5f,-92),new Vector3(-16,-1.5f,-124),new Vector3(3,-3,-144),new Vector3(0,0,14)};
                    try{for(int n=0;n<eyes.Length;n++){camera.transform.position=eyes[n];camera.transform.LookAt(looks[n]);repair.SetActive(false);VeldrathCapture.Render(camera,root+"/Sector-"+n+"-Before.png",1280,720);repair.SetActive(true);VeldrathCapture.Render(camera,root+"/Sector-"+n+"-After.png",1280,720);}}
                    finally{repair.SetActive(true);UnityEngine.Object.Destroy(camera.gameObject);}
                }
                var query=JsonUtility.FromJson<Query>(File.ReadAllText(".phase-evidence/PrologueProduction_20261208/RuinsNavigationQuery.json"));var data=UnityEditor.AssetDatabase.LoadAssetAtPath<NavMeshData>(query.assetPath);Assert.NotNull(data);nav=NavMesh.AddNavMeshData(data);Assert.True(nav.valid);
                using(var log=new StreamWriter(root+"/Route.csv"))
                {
                    log.WriteLine("waypoint,x,y,z");
                    for(int n=0;n<=points.Length;n++)
                    {
                        var goal=n<points.Length?points[n]:contact.Approach.position;
                        Assert.True(NavMesh.SamplePosition(actor.transform.position,out var from,2,NavMesh.AllAreas));Assert.True(NavMesh.SamplePosition(goal,out var target,2,NavMesh.AllAreas));var route=new NavMeshPath();Assert.True(NavMesh.CalculatePath(from.position,target.position,NavMesh.AllAreas,route));Assert.AreEqual(NavMeshPathStatus.PathComplete,route.status,"Route disconnected at "+n);float deadline=Time.realtimeSinceStartup+20;
                        for(int k=1;k<route.corners.Length;k++)while(Vector3.ProjectOnPlane(route.corners[k]-actor.transform.position,Vector3.up).magnitude>(k==route.corners.Length-1?.35f:.18f))
                        {var delta=Vector3.ProjectOnPlane(route.corners[k]-actor.transform.position,Vector3.up);var direction=delta.normalized;driver.Move=new Vector2(direction.x,direction.z)*Mathf.Clamp(delta.magnitude,.15f,.7f);yield return null;Assert.Less(Time.realtimeSinceStartup,deadline,"Blocked at "+n+": "+actor.transform.position);Assert.Greater(actor.transform.position.y,-4.2f);}
                        driver.Move=Vector2.zero;for(int j=0;j<4;j++)yield return null;var p=actor.transform.position;log.WriteLine(FormattableString.Invariant($"{n},{p.x},{p.y},{p.z}"));
                        if(SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null&&(n==5||n==12||n==15||n==18||n==20)){binding.CameraRig.SnapToTarget();yield return null;VeldrathCapture.Render(binding.View,root+"/Waypoint-"+n+".png",1280,720);}
                    }
                }
                File.WriteAllText(root+"/Result.json","{\"originalWaypoints\":20,\"contactApproach\":true,\"realMotor\":true,\"gateOpened\":true}");
            }
            finally{if(nav.valid)nav.Remove();Time.captureDeltaTime=dt;Bootstrap.TestPersistenceRoot=old;if(Bootstrap.Instance!=null)UnityEngine.Object.Destroy(Bootstrap.Instance.gameObject);}
        }
    }
}
#endif
