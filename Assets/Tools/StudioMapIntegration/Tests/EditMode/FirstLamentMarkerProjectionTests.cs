using System;
using System.IO;
using System.Linq;
using Edrath.Core;
using Edrath.Veldrath;
using Edrath.CameraSystem;
using Edrath.StudioMap.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;
namespace Edrath.StudioMap.Tests
{
    public sealed class FirstLamentMarkerProjectionTests
    {
        [Serializable]sealed class Evidence{public int width,height;public float aspect,fov,markHeight,markSize;public Vector3 camera,mark;public Bounds bounds;public Vector3[] viewportCorners;public bool fits;}
        [TestCase(1280,960)][TestCase(1920,1080)][TestCase(2560,1080)][TestCase(900,1600)]
        public void RomanMarkFitsTheActualFourAspectLensesAndRejectsTheNativeSixRegression(int width,int height)
        {
            EditorSceneManager.OpenScene(PhaseSevenScenes.FirstLament,OpenSceneMode.Single);
            var settings=AssetDatabase.LoadAssetAtPath<ThirdPersonCameraSettings>("Assets/Game/Data/Camera/ThirdPersonCameraSettings.asset");
            var orbit=AssetDatabase.LoadAssetAtPath<ThirdPersonOrbitSettings>("Assets/Game/Data/Camera/ThirdPersonOrbitSettings.asset");
            var cameraObject=new GameObject("Transient marker projection witness");var camera=cameraObject.AddComponent<Camera>();camera.enabled=false;
            var textObject=new GameObject("Transient Roman II");var text=textObject.AddComponent<TextMesh>();var renderer=text.GetComponent<Renderer>();var target=RenderTexture.GetTemporary(128,128,24);var active=RenderTexture.active;
            try
            {
                float aspect=width/(float)height;camera.aspect=aspect;camera.nearClipPlane=settings.NearClipPlane;camera.farClipPlane=1000;
                camera.fieldOfView=Mathf.Min(140,2*Mathf.Atan(Mathf.Tan(settings.VerticalFieldOfView*Mathf.Deg2Rad/2)*Mathf.Max(1,(16f/9f)/aspect))*Mathf.Rad2Deg);
                // Same resting pose observed in Windows06: (0.35,2.815,26.26217) at actor(0,.015,32),yaw0/pitch17.
                camera.transform.SetPositionAndRotation(new Vector3(settings.LateralOffset,orbit.Height+.015f,32-orbit.Distance*Mathf.Cos(orbit.InitialPitch*Mathf.Deg2Rad)),Quaternion.Euler(orbit.InitialPitch,0,0));
                camera.targetTexture=target;text.text="II";text.fontSize=40;text.anchor=TextAnchor.MiddleCenter;
                if(text.font==null){text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");renderer.sharedMaterial=text.font.material;}
                Evidence Sample(float y,float size)
                {
                    text.characterSize=size;text.transform.position=new Vector3(0,y,37);text.transform.rotation=Quaternion.LookRotation(text.transform.position-camera.transform.position);camera.Render();
                    var bounds=renderer.bounds;Assert.That(bounds.size.y,Is.GreaterThan(.001f),"Actual rendered glyph bounds required, not an empty proxy");
                    var corners=(from x in new[]{-1f,1f} from yy in new[]{-1f,1f} from z in new[]{-1f,1f} select camera.WorldToViewportPoint(bounds.center+Vector3.Scale(bounds.extents,new Vector3(x,yy,z)))).ToArray();
                    return new Evidence{width=width,height=height,aspect=aspect,fov=camera.fieldOfView,markHeight=y,markSize=size,camera=camera.transform.position,mark=text.transform.position,bounds=bounds,viewportCorners=corners,fits=CanonicalWorldLabel.FitsGameplayFrame(camera,bounds,18)};
                }
                var current=Sample(FirstLamentFinish.TotemMarkHeight,FirstLamentFinish.TotemMarkSize);
                var old=Sample(2.75f,.07f);Directory.CreateDirectory(FirstLamentArchitectureAuthor.FinishDoc+"/Projection");
                string tag=FirstLamentFinish.TotemMarkHeight.ToString("0.00",System.Globalization.CultureInfo.InvariantCulture);
                File.WriteAllText(FirstLamentArchitectureAuthor.FinishDoc+"/Projection/"+width+"x"+height+"-h"+tag+".json",JsonUtility.ToJson(current,true));
                File.WriteAllText(FirstLamentArchitectureAuthor.FinishDoc+"/Projection/"+width+"x"+height+"-old-control.json",JsonUtility.ToJson(old,true));
                if(width*9>=height*16)Assert.That(old.fits,Is.False,"Control retains the actual Windows06 height that crosses the upper safe boundary");
                Assert.That(current.fits,Is.True,"Current Roman mark must fit the gameplay viewport at "+width+"x"+height+"; observed y="+string.Join(",",current.viewportCorners.Select(p=>p.y.ToString("F4"))));
            }
            finally{camera.targetTexture=null;RenderTexture.active=active;RenderTexture.ReleaseTemporary(target);Object.DestroyImmediate(textObject);Object.DestroyImmediate(cameraObject);}
        }
    }
}
