using System.Collections;
using System;
using System.IO;
using System.Collections.Generic;
using Edrath.Player;
using Edrath.Character;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif
namespace Edrath.Veldrath.Tests
{
    public sealed class VeldrathTerrainJourneys
    {
        [UnityTest]public IEnumerator ExistingMotorWalksMainAndBothBranchesInBothDirections()
        {
            VeldrathTestWorld.IsolateSave();
#if UNITY_EDITOR
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(VeldrathLayout.ScenePath,new LoadSceneParameters(LoadSceneMode.Single));
#else
            yield return SceneManager.LoadSceneAsync(VeldrathLayout.ScenePath);
#endif
            yield return VeldrathTestWorld.Ready();yield return null;
            var actor=UnityEngine.Object.FindAnyObjectByType<ProtagonistController>();var terrain=UnityEngine.Object.FindAnyObjectByType<VeldrathGround>();Assert.That(actor,Is.Not.Null);Assert.That(terrain,Is.Not.Null);
            actor.enabled=false;actor.BindInput(null,null);var actions=actor.GetComponent<CharacterActions>();if(actions!=null)actions.enabled=false;
            var binding=UnityEngine.Object.FindAnyObjectByType<ProtagonistSceneBinding>();Assert.That(binding.CameraRig.Output.enabled,Is.True);if(binding.OrbitControl!=null)binding.OrbitControl.enabled=false;
            var trace=new List<Sample>();int routeId=0;
            foreach(var route in VeldrathLayout.Routes)for(int reverse=0;reverse<2;reverse++)
            {
                int first=reverse==0?0:route.Length-1;actor.Teleport(terrain.At(route[first])+Vector3.up*.035f,Quaternion.identity);Physics.SyncTransforms();
                int airborne=0;
                for(int k=1;k<route.Length;k++)
                {
                    int index=reverse==0?k:route.Length-1-k;var target=terrain.At(route[index]);var nav=new NavMeshPath();Assert.That(NavMesh.CalculatePath(actor.transform.position,target,NavMesh.AllAreas,nav),Is.True);Assert.That(nav.status,Is.EqualTo(NavMeshPathStatus.PathComplete));
                    int budget=Mathf.CeilToInt(Vector3.Distance(actor.transform.position,target)/actor.Settings.MoveSpeed*90)+180;
                    while(Vector2.Distance(new Vector2(actor.transform.position.x,actor.transform.position.z),route[index])>.18f&&budget-->0)
                    {
                        var delta=target-actor.transform.position;actor.Step(new Vector2(delta.x,delta.z).normalized,1/60f);
                        float ground=terrain.At(new Vector2(actor.transform.position.x,actor.transform.position.z)).y;
                        Assert.That(actor.transform.position.y,Is.GreaterThan(ground-.09f),"Feet below terrain");
                        Assert.That(actor.transform.position.y-ground,Is.LessThan(.3f),"Floating above terrain");
                        airborne=actor.Motor.Grounded?0:airborne+1;Assert.That(airborne,Is.LessThan(8),"Lost grounding on intended path");
                        if(budget%90==0)yield return null;
                    }
                    Assert.That(budget,Is.GreaterThan(0),"Did not arrive "+route[index]);
                    trace.Add(new Sample{route=routeId,reverse=reverse,waypoint=index,position=actor.transform.position,grounded=actor.Motor.Grounded});
                }
                routeId++;
            }
            var before=actor.transform.position;for(int i=0;i<90;i++)actor.Step(Vector2.zero,1/60f);Assert.That(Vector3.Distance(before,actor.transform.position),Is.LessThan(.7f),"Unexpected drift at rest");
            var args=Environment.GetCommandLineArgs();int evidence=Array.IndexOf(args,"-edrath-f7-evidence");
            if(evidence>=0&&evidence+1<args.Length)
            {
                string folder=args[evidence+1];Directory.CreateDirectory(folder);File.WriteAllText(Path.Combine(folder,"terrain-journey.json"),JsonUtility.ToJson(new Journey{samples=trace.ToArray()},true));
                actor.Teleport(terrain.At(new Vector2(-3,8))+Vector3.up*.035f,Quaternion.identity);binding.CameraRig.SnapToTarget();yield return null;
                var camera=binding.CameraRig.Output;var previous=camera.targetTexture;var active=RenderTexture.active;var target=RenderTexture.GetTemporary(1280,720,24,RenderTextureFormat.ARGB32);Texture2D image=null;
                try{camera.targetTexture=target;camera.Render();RenderTexture.active=target;image=new Texture2D(1280,720,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();File.WriteAllBytes(Path.Combine(folder,"terrain-game-camera-offscreen.png"),image.EncodeToPNG());}
                finally{camera.targetTexture=previous;RenderTexture.active=active;RenderTexture.ReleaseTemporary(target);if(image!=null)UnityEngine.Object.Destroy(image);}
            }
            Debug.Log("[PHASE7] Existing motor completed all three routes in both directions; "+trace.Count+" waypoint arrivals.");
            yield return null;
        }
        [Serializable]sealed class Sample{public int route,reverse,waypoint;public Vector3 position;public bool grounded;}
        [Serializable]sealed class Journey{public Sample[] samples;}
    }
}
