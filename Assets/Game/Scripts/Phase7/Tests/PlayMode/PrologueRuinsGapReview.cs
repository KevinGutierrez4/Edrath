#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.ArtTests;
using Edrath.Prologue;
using Edrath.SceneFlow;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace Edrath.Veldrath.Tests
{
    public sealed class PrologueRuinsGapReview
    {
        [Serializable] sealed class Probe{public string name,collider;public Vector3 foot,camera,look,hit,normal;public bool supported;public int triangle;}
        [Serializable] sealed class Data{public List<Probe> probes=new List<Probe>();public int unsupportedGallerySamples;}
        static void Shot(Camera camera,string path)
        {var overlays=UnityEngine.Object.FindObjectsByType<Canvas>().Where(c=>c.renderMode==RenderMode.ScreenSpaceOverlay).ToArray();foreach(var c in overlays){c.renderMode=RenderMode.ScreenSpaceCamera;c.worldCamera=camera;c.planeDistance=camera.nearClipPlane+.1f;}Canvas.ForceUpdateCanvases();try{VeldrathCapture.Render(camera,path,1280,720);}finally{foreach(var c in overlays)if(c!=null){c.renderMode=RenderMode.ScreenSpaceOverlay;c.worldCamera=null;}}}
        [UnityTest,Timeout(240000)] public IEnumerator InspectGalleryFloorAndShadows()
        {
            string root=(Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT")??".phase-evidence/PrologueProduction_20261208/RuinsGap/Review")+"/RuinsGap";Assert.False(Directory.Exists(root));Directory.CreateDirectory(root);string oldRoot=Bootstrap.TestPersistenceRoot;Bootstrap.TestPersistenceRoot=root+"/Saves";float dt=Time.captureDeltaTime;Time.captureDeltaTime=1f/30;
            try
            {
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode(PrologueScenes.Ruins,new LoadSceneParameters(LoadSceneMode.Single));var binding=UnityEngine.Object.FindAnyObjectByType<PrologueExplorationBinding>();float until=Time.realtimeSinceStartup+60;while(binding==null||!binding.Ready){yield return null;binding=UnityEngine.Object.FindAnyObjectByType<PrologueExplorationBinding>();Assert.Less(Time.realtimeSinceStartup,until);}
                var data=new Data();
                var points=UnityEngine.Object.FindObjectsByType<Transform>().Where(t=>t.name.StartsWith("WalkPoint_",StringComparison.Ordinal)).OrderBy(t=>t.name,StringComparer.Ordinal).ToArray();Assert.AreEqual(20,points.Length);
                foreach(int n in new[]{2,3,4,5})
                {
                    var point=points[n].position;Assert.True(Physics.Raycast(point+Vector3.up*3,Vector3.down,out var ground,8,binding.Player.Settings.GroundLayers,QueryTriggerInteraction.Ignore));var facing=Vector3.ProjectOnPlane(points[n+1].position-point,Vector3.up).normalized;binding.Player.Teleport(ground.point+Vector3.up*.045f,Quaternion.LookRotation(facing));binding.CameraRig.SnapToTarget();for(int i=0;i<4;i++)yield return null;
                    Shot(binding.View,root+"/Original-"+n+".png");
                    if(n==5){var features=Resources.FindObjectsOfTypeAll<ScriptableObject>().Where(o=>o.GetType().Name=="ScreenSpaceAmbientOcclusion").ToArray();File.WriteAllLines(root+"/AmbientOcclusionFeatures.txt",features.Select(f=>f.name+" "+f.GetType().FullName));var enabled=features.Select(f=>(bool)f.GetType().GetProperty("isActive").GetValue(f)).ToArray();for(int i=0;i<features.Length;i++)features[i].GetType().GetMethod("SetActive").Invoke(features[i],new object[]{false});for(int j=0;j<3;j++)yield return null;Shot(binding.View,root+"/AmbientOcclusionOff.png");for(int i=0;i<features.Length;i++)features[i].GetType().GetMethod("SetActive").Invoke(features[i],new object[]{enabled[i]});}
                    if(n==5){var ambient=RenderSettings.ambientProbe;var sh=new UnityEngine.Rendering.SphericalHarmonicsL2();sh.AddAmbientLight(new Color(.045f,.055f,.06f));RenderSettings.ambientProbe=sh;for(int z=0;z<3;z++)yield return null;Shot(binding.View,root+"/ExplicitAmbientProbe.png");RenderSettings.ambientProbe=ambient;var lights=UnityEngine.Object.FindObjectsByType<Light>().Select(l=>(l,l.shadows)).ToArray();foreach(var pair in lights)pair.l.shadows=LightShadows.None;for(int z=0;z<3;z++)yield return null;Shot(binding.View,root+"/AllLightShadowsOff.png");foreach(var pair in lights)pair.l.shadows=pair.shadows;
                        var lines=new List<string>();var target=RenderTexture.GetTemporary(1280,720,24);var prior=binding.View.targetTexture;binding.View.targetTexture=target;lines.Add("fov="+binding.View.fieldOfView+" aspect="+binding.View.aspect);foreach(var xy in new[]{new Vector2(1100,650),new Vector2(1000,630),new Vector2(900,640)}){var pixelRay=binding.View.ViewportPointToRay(new Vector3(xy.x/1280,1-xy.y/720));lines.Add("pixel="+xy+" origin="+pixelRay.origin+" direction="+pixelRay.direction);foreach(var pixelHit in Physics.RaycastAll(pixelRay,80,binding.Player.Settings.GroundLayers,QueryTriggerInteraction.Ignore).OrderBy(h=>h.distance).Take(3)){var renderer=pixelHit.collider.GetComponent<MeshRenderer>();lines.Add("hit="+pixelHit.point+" normal="+pixelHit.normal+" object="+pixelHit.collider.name+" triangle="+pixelHit.triangleIndex+" lm="+(renderer!=null?renderer.lightmapIndex:-1)+" layers="+(renderer!=null?renderer.renderingLayerMask:0));}}binding.View.targetTexture=prior;RenderTexture.ReleaseTemporary(target);File.WriteAllLines(root+"/PixelRays.txt",lines);}
                    if(n==5){var fill=new GameObject("Diagnostic local bounce").AddComponent<Light>();fill.type=LightType.Point;fill.transform.position=point+new Vector3(0,2,-2);fill.color=new Color(.6f,.7f,.75f);fill.intensity=5;fill.range=12;fill.shadows=LightShadows.None;yield return null;Shot(binding.View,root+"/LocalFill-"+n+".png");UnityEngine.Object.Destroy(fill.gameObject);yield return null;
                        var originals=UnityEngine.Object.FindObjectsByType<MeshRenderer>().Select(r=>(r,r.sharedMaterials)).ToArray();var copies=new List<Material>();foreach(var pair in originals){pair.r.sharedMaterials=pair.sharedMaterials.Select(m=>{var clone=new Material(m);if(clone.HasProperty("_BaseMap"))clone.SetTexture("_BaseMap",Texture2D.whiteTexture);copies.Add(clone);return clone;}).ToArray();}yield return null;Shot(binding.View,root+"/LitNoTexture-"+n+".png");foreach(var pair in originals)pair.r.sharedMaterials=pair.sharedMaterials;foreach(var copy in copies)UnityEngine.Object.Destroy(copy);}
                    var blobs=UnityEngine.Object.FindObjectsByType<PixelContactShadow>();foreach(var blob in blobs)if(blob.Surface!=null)blob.Surface.enabled=false;Shot(binding.View,root+"/NoContactShadow-"+n+".png");foreach(var blob in blobs)blob.Refresh();
                    var mode=UnityEngine.Object.FindObjectsByType<MeshRenderer>().Select(r=>(r,r.shadowCastingMode)).ToArray();foreach(var pair in mode)pair.r.shadowCastingMode=ShadowCastingMode.Off;yield return null;Shot(binding.View,root+"/NoShadows-"+n+".png");foreach(var pair in mode)if(pair.r!=null)pair.r.shadowCastingMode=pair.shadowCastingMode;
                    var materials=mode.Select(p=>(p.r,p.r.sharedMaterials)).ToArray();var flat=new Material(Shader.Find("Universal Render Pipeline/Unlit"));flat.SetColor("_BaseColor",new Color(.5f,.55f,.6f));flat.SetFloat("_Cull",2);
                    foreach(var pair in materials)pair.r.sharedMaterials=Enumerable.Repeat(flat,pair.sharedMaterials.Length).ToArray();yield return null;Shot(binding.View,root+"/UnlitBack-"+n+".png");flat.SetFloat("_Cull",0);yield return null;Shot(binding.View,root+"/UnlitDouble-"+n+".png");foreach(var pair in materials)pair.r.sharedMaterials=pair.sharedMaterials;UnityEngine.Object.Destroy(flat);
                    var p=new Probe{name=points[n].name,foot=binding.Player.transform.position,camera=binding.View.transform.position,look=binding.View.transform.forward,supported=true};var ray=binding.View.ViewportPointToRay(new Vector3(.67f,.44f));if(Physics.Raycast(ray,out var hit,60,binding.Player.Settings.GroundLayers,QueryTriggerInteraction.Ignore)){p.collider=hit.collider.name;p.hit=hit.point;p.normal=hit.normal;p.triangle=hit.triangleIndex;}data.probes.Add(p);
                }
                for(float x=-24.5f;x<=.5f;x+=.5f)for(float z=-54.5f;z<=-29.5f;z+=.5f)if(Vector2.Distance(new Vector2(x,z),new Vector2(-12,-42))<12.7f&&!Physics.Raycast(new Vector3(x,2,z),Vector3.down,4,binding.Player.Settings.GroundLayers,QueryTriggerInteraction.Ignore))data.unsupportedGallerySamples++;
                File.WriteAllText(root+"/Audit.json",JsonUtility.ToJson(data,true));
            }
            finally{Time.captureDeltaTime=dt;Time.timeScale=1;Bootstrap.TestPersistenceRoot=oldRoot;if(Bootstrap.Instance!=null)UnityEngine.Object.Destroy(Bootstrap.Instance.gameObject);}
        }
    }
}
#endif
