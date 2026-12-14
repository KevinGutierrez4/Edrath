using System;
using System.Collections;
using System.IO;
using Edrath.Character;
using Edrath.Core;
using Edrath.SceneFlow;
using Edrath.Xalkora;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
namespace Edrath.Veldrath.Tests
{
    public sealed class XalkoraVisualJourney
    {
        string oldSave,oldAppearance,folder;VeldrathWorldDirector world;GameObject map,reference,view;
        IEnumerator Wait(Func<bool> ready,string label){float until=Time.realtimeSinceStartup+120;while(!ready()){Assert.Less(Time.realtimeSinceStartup,until,label);yield return null;}}
        [UnityTest,Timeout(480000)]public IEnumerator AuthoredJungleRendersInsideCumulativeSceneWithoutChangingProgress()
        {
            folder=(Environment.GetEnvironmentVariable("EDRATH_F11_CAPTURE_ROOT")??"Docs/Phase11/Visuals/Captures")+"/Visual/"+Guid.NewGuid().ToString("N");Directory.CreateDirectory(folder);oldSave=Bootstrap.TestPersistenceRoot;oldAppearance=AppearanceProfileStore.TestRoot;Bootstrap.TestPersistenceRoot=Path.GetFullPath(folder+"/IsolatedSave");AppearanceProfileStore.TestRoot=Bootstrap.TestPersistenceRoot;CanonicalVeldrathContent.UseHistoricalReferenceHarness=false;Time.timeScale=1;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Menu");Assert.IsTrue(Bootstrap.Instance.BeginCampaign());yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();return world!=null&&world.Ready&&!Bootstrap.Instance.Scenes.IsLoading;},"Actual cumulative campaign");
            world.Canonical.AutomaticEncounters=false;world.AutomaticEncounters=false;Time.timeScale=0;var actor=world.Host.Arena.Player;var inventoryBefore=JsonUtility.ToJson(world.Host.Actor.Session.Capture());var factsBefore=JsonUtility.ToJson(world.Canonical.Facts);
            // This reference has only copied renderers. No duplicate player/controller, no earned-core fixture.
            reference=new GameObject("ApprovedCharacterScaleReference_TEST_ONLY");reference.transform.position=XalkoraRoutes.ExteriorEntry;
            foreach(var source in actor.GetComponentsInChildren<SpriteRenderer>())
            {
                if(source.sprite==null||!source.enabled)continue;var go=new GameObject("Reference_"+source.name);go.transform.SetParent(reference.transform,false);go.transform.localPosition=actor.transform.InverseTransformPoint(source.transform.position);go.transform.localRotation=Quaternion.Inverse(actor.transform.rotation)*source.transform.rotation;go.transform.localScale=source.transform.lossyScale;
                var renderer=go.AddComponent<SpriteRenderer>();renderer.sprite=source.sprite;renderer.sharedMaterial=source.sharedMaterial;renderer.color=source.color;renderer.flipX=source.flipX;renderer.flipY=source.flipY;renderer.sortingLayerID=source.sortingLayerID;renderer.sortingOrder=source.sortingOrder;var properties=new MaterialPropertyBlock();source.GetPropertyBlock(properties);renderer.SetPropertyBlock(properties);
            }
            reference.AddComponent<SortingGroup>();map=new GameObject("F11_CandidatePresentation_TEST_ONLY");map.transform.position=XalkoraRoutes.Origin;map.AddComponent<XalkoraRoutes>().Build(reference.transform,true);var art=map.GetComponent<XalkoraMapArt>();Assert.Greater(art.Models,100);Assert.Greater(art.LeafBlades,1000);Shader.SetGlobalVector("_XalkoraPlayer",reference.transform.position);
            foreach(var particles in map.GetComponentsInChildren<ParticleSystem>())particles.Simulate(3,true,true);
            view=new GameObject("F11_EditorialCamera_TEST_ONLY");var camera=view.AddComponent<Camera>();camera.CopyFrom(world.Host.Arena.Binding.CameraRig.Output);camera.enabled=false;camera.aspect=16f/9;camera.rect=new Rect(0,0,1,1);camera.fieldOfView=55;camera.farClipPlane=350;camera.clearFlags=CameraClearFlags.Skybox;
            Shot(camera,"exterior-character-scale",XalkoraRoutes.ExteriorEntry+new Vector3(7,4,-9),XalkoraRoutes.ExteriorEntry+Vector3.up*1.3f);
            Shot(camera,"exterior-overview",XalkoraRoutes.Origin+new Vector3(30,34,-24),XalkoraRoutes.Origin+new Vector3(-4,2,65));
            Shot(camera,"jade-river",XalkoraRoutes.Origin+new Vector3(-41,5,75),XalkoraRoutes.Origin+new Vector3(-52,0,105));
            Shot(camera,"waterfall",XalkoraRoutes.Origin+new Vector3(-43,5,190),XalkoraRoutes.Origin+new Vector3(-43,6,211));
            Shot(camera,"refuge",XalkoraRoutes.Refuge+new Vector3(9,7,-10),XalkoraRoutes.Refuge+new Vector3(-3,1,3));
            for(int id=0;id<4;id++){Shot(camera,"entrance-"+id,XalkoraRoutes.Entrance(id)+new Vector3(9,7,-11),XalkoraRoutes.Entrance(id)+new Vector3(0,2,3));Shot(camera,"interior-"+id+"-editorial",XalkoraRoutes.RoomOrigin(id)+new Vector3(23,22,-10),XalkoraRoutes.RoomOrigin(id)+new Vector3(0,1,35));}
            Assert.AreEqual(inventoryBefore,JsonUtility.ToJson(world.Host.Actor.Session.Capture()),"Editorial camera cannot grant inventory or XP");Assert.AreEqual(factsBefore,JsonUtility.ToJson(world.Canonical.Facts),"No canonical access or boss flags changed");
            File.WriteAllText(folder+"/Result.json","{\"success\":true,\"models\":"+art.Models+",\"leafBlades\":"+art.LeafBlades+",\"captures\":13,\"scope\":\"Editorial views inside cumulative scene; copied character renderers for scale, not a playable region acceptance or core unlock\",\"humanArtApproved\":false}");yield return null;
        }
        void Shot(Camera camera,string name,Vector3 at,Vector3 target){camera.transform.position=at;camera.transform.LookAt(target);VeldrathCapture.Render(camera,folder+"/"+name+".png",1600,900);}
        [UnityTearDown]public IEnumerator Cleanup(){if(map!=null)Object.Destroy(map);if(reference!=null)Object.Destroy(reference);if(view!=null)Object.Destroy(view);Time.timeScale=1;yield return null;if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Cleanup");}Bootstrap.TestPersistenceRoot=oldSave;AppearanceProfileStore.TestRoot=oldAppearance;}
    }
}

