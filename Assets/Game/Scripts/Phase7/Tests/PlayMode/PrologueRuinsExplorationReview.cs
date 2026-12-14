#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Edrath.Prologue;
using Edrath.InputSystem;
using Edrath.ArtTests;
using Edrath.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Edrath.Veldrath.Tests
{
    public sealed class PrologueRuinsExplorationReview
    {
        sealed class Driver:IGameplayInputSource
        {
            public Vector2 Move;public InputCommand Commands;
            public GameplayInputFrame Frame=>new GameplayInputFrame(Move,Vector3.forward,Commands,Commands,InputCommand.None);
            public InputCommand ConsumePressed()=>Commands;
        }
        [Serializable]sealed class QueryReference{public string assetPath;}
        [UnityTest,Timeout(240000)]
        public IEnumerator OriginalExplorerTraversesTheSevenZonesWithoutCombat()
        {
            string root=Path.Combine(Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT")??".phase-evidence/PrologueProduction_20261208/WalkReview","Ruins");
            Assert.False(Directory.Exists(root));Directory.CreateDirectory(root);float prior=Time.captureDeltaTime;Time.captureDeltaTime=1f/30;NavMeshDataInstance navigation=default;
            try
            {
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Prologue_ForbiddenRuins.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;yield return null;
                var binding=UnityEngine.Object.FindAnyObjectByType<PrologueExplorationBinding>();Assert.True(binding.Ready);
                var actor=binding.Player;var avatar=actor.GetComponent<PixelMotionAvatar>();var director=binding.GetComponent<PrologueInteractionDirector>();Assert.NotNull(director);Assert.NotNull(avatar.Portrait.sprite);
                Assert.IsFalse(actor.GetComponents<MonoBehaviour>().Any(c=>c.GetType().Namespace=="Edrath.Weapons"));Assert.IsNull(actor.GetComponent<Edrath.Character.CharacterActions>());
                var input=new Driver();actor.BindInput(input,null);
                var targets=UnityEngine.Object.FindObjectsByType<Transform>().Where(t=>t.name.StartsWith("WalkPoint_",StringComparison.Ordinal)).OrderBy(t=>t.name,StringComparer.Ordinal).Select(t=>t.position).ToArray();Assert.AreEqual(20,targets.Length);
                string json=File.ReadAllText(".phase-evidence/PrologueProduction_20261208/RuinsNavigationQuery.json"),hash;
                using(var sha=SHA256.Create())hash=BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes("Assets/Game/Prologue/Models/ForbiddenRuins/ForbiddenRuins.fbx"))).Replace("-","").ToLowerInvariant();Assert.That(json,Does.Contain(hash));
                navigation=NavMesh.AddNavMeshData(AssetDatabase.LoadAssetAtPath<NavMeshData>(JsonUtility.FromJson<QueryReference>(json).assetPath));Assert.True(navigation.valid);
                using(var trace=new StreamWriter(root+"/Journey.csv"))
                {
                    trace.WriteLine("waypoint,x,y,z,grounded,gait");
                    for(int n=0;n<targets.Length;n++)
                    {
                        yield return Walk(actor,input,targets[n],trace,n);
                        if(n==14)
                        {
                            var lever=director.Targets.Single(t=>t.Kind==PrologueInteractionKind.Mechanism);yield return Walk(actor,input,lever.Approach.position,trace,140);
                            float until=Time.time+3;
                            while(Vector3.Dot(actor.transform.forward,Vector3.ProjectOnPlane(lever.Anchor.position-actor.transform.position,Vector3.up).normalized)<.97f)
                            {var d=Vector3.ProjectOnPlane(lever.Anchor.position-actor.transform.position,Vector3.up).normalized;input.Move=new Vector2(d.x,d.z)*.1f;yield return null;Assert.Less(Time.time,until);}
                            input.Move=Vector2.zero;for(int i=0;i<8;i++)yield return null;director.Rescan();Assert.AreEqual(lever,director.Selected);director.QueueInteraction();
                            until=Time.time+5;while(director.Gate.Phase!=PrologueGatePhase.Open){yield return null;Assert.Less(Time.time,until);}
                            Assert.AreEqual(1,director.Gate.OpenCount);Assert.True(director.MechanismActivated);
                        }
                        PrologueInteractionReview.Capture(binding,root+"/Zone-"+n.ToString("D2")+".png");
                    }
                    var altar=UnityEngine.Object.FindObjectsByType<Transform>().Single(t=>t.name=="ApproachFragment");yield return Walk(actor,input,altar.position,trace,20);Assert.Greater(actor.transform.position.y,-2.22f,"The explorer must climb the real dais steps");PrologueInteractionReview.Capture(binding,root+"/AltarApproach.png");
                }
                var settled=actor.transform.position;input.Commands=InputCommand.AttackBasic|InputCommand.AttackStrong|InputCommand.Special|InputCommand.Dodge|InputCommand.Block;
                for(int i=0;i<30;i++)yield return null;Assert.Less(Vector3.ProjectOnPlane(actor.transform.position-settled,Vector3.up).magnitude,.05f);Assert.NotNull(avatar.Portrait.sprite);
                File.WriteAllText(root+"/Result.json","{\"executed\":true,\"waypointsReached\":20,\"altarApproachReached\":true,\"mechanismUsed\":true,\"gateOpenCount\":1,\"weaponSystemsAbsent\":true,\"originalMotorUsed\":true,\"fullPrologueComplete\":false}");
            }
            finally{if(navigation.valid)navigation.Remove();Time.captureDeltaTime=prior;Time.timeScale=1;}
        }
        static IEnumerator Walk(ProtagonistController actor,Driver input,Vector3 target,StreamWriter trace,int n)
        {
            Assert.True(NavMesh.SamplePosition(actor.transform.position,out var from,1.5f,NavMesh.AllAreas));Assert.True(NavMesh.SamplePosition(target,out var goal,2,NavMesh.AllAreas),"Unmapped waypoint "+n);
            var route=new NavMeshPath();NavMesh.CalculatePath(from.position,goal.position,NavMesh.AllAreas,route);Assert.AreEqual(NavMeshPathStatus.PathComplete,route.status,"Disconnected waypoint "+n);float deadline=Time.realtimeSinceStartup+25;int frames=0;
            for(int corner=1;corner<route.corners.Length;corner++)
                while(Vector3.ProjectOnPlane(route.corners[corner]-actor.transform.position,Vector3.up).magnitude>(corner==route.corners.Length-1?.4f:.16f))
                {
                    var delta=Vector3.ProjectOnPlane(route.corners[corner]-actor.transform.position,Vector3.up);float speed=Mathf.Clamp01(delta.magnitude/.8f);delta.Normalize();input.Move=new Vector2(delta.x,delta.z)*speed;
                    yield return null;Assert.Less(Time.realtimeSinceStartup,deadline,"Blocked waypoint "+n+" at "+actor.transform.position);Assert.Greater(actor.transform.position.y,-7);
                    if(frames++%12==0)trace.WriteLine(FormattableString.Invariant($"{n},{actor.transform.position.x},{actor.transform.position.y},{actor.transform.position.z},{actor.Motor.Grounded},{actor.GetComponent<PixelMotionAvatar>().Gait}"));
                }
            input.Move=Vector2.zero;for(int i=0;i<8;i++)yield return null;
        }
    }
}
#endif
