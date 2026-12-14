using System;
using System.IO;
using Edrath.Veldrath;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Edrath.Xalkora.Editor
{
    public static class XalkoraExteriorReview
    {
        public static void Run()
        {
            const string folder="Docs/Phase11/IslandExpansion/EditorExteriorReview";
            if(Directory.Exists(folder))throw new IOException("Keep previous visual evidence");Directory.CreateDirectory(folder);
            Environment.SetEnvironmentVariable("EDRATH_F11_ARCHIPELAGO","1");EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var root=new GameObject("XalkoraOwnedEnvironmentReview");root.transform.position=XalkoraRoutes.Origin;root.AddComponent<XalkoraRoutes>().Build(null,true);
            var view=new GameObject("EditorialFrontCamera");var camera=view.AddComponent<Camera>();camera.enabled=false;camera.fieldOfView=60;camera.aspect=16f/9;camera.farClipPlane=2400;camera.clearFlags=CameraClearFlags.Skybox;
            for(int dungeon=0;dungeon<4;dungeon++){
                var p=XalkoraArchipelagoLayout.Mouth(dungeon);float ahead=dungeon==3?62:42;var foot=p+Vector3.back*ahead;foot.y=XalkoraArchipelagoLayout.Height(dungeon+1,foot);
                camera.transform.position=XalkoraRoutes.Origin+foot+Vector3.up*4;camera.transform.LookAt(XalkoraRoutes.Origin+p+Vector3.up*(dungeon==3?8:5));Shader.SetGlobalVector("_XalkoraPlayer",XalkoraRoutes.Origin+foot);VeldrathCapture.Render(camera,folder+"/Front"+dungeon+".png",1600,900);
                camera.transform.position=XalkoraRoutes.Origin+p+new Vector3(0,40,-100);camera.transform.LookAt(XalkoraRoutes.Origin+p+Vector3.up*7);VeldrathCapture.Render(camera,folder+"/Approach"+dungeon+".png",1600,900);
            }
            File.WriteAllText(folder+"/Result.json","{\"success\":true,\"images\":8,\"scope\":\"Fresh Editor render of the same Phase11 environment sources; editorial cameras, no gameplay acceptance\"}");EditorApplication.Exit(0);
        }
    }
}
