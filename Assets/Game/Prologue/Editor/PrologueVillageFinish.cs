using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Edrath.Prologue.Editor
{
    public static class PrologueVillageFinish
    {
        const string Evidence=".phase-evidence/PrologueProduction_20261208";
        public static void FinishGroundAndScales()
        {
            try
            {
                string path="Assets/Scenes/Prologue_OriginVillage.unity";
                File.Copy(path,Evidence+"/Before/Village-refined.unity",false);
                var scene=EditorSceneManager.OpenScene(path);
                foreach(Transform prop in GameObject.Find("Paisaje y vegetación").transform)
                {
                    if(prop.name.Contains("Tree")||prop.name.Contains("Grass"))continue;
                    var renderers=prop.GetComponentsInChildren<Renderer>();if(renderers.Length==0)continue;
                    var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
                    float factor=2.2f/Mathf.Max(.01f,Mathf.Max(bounds.size.x,bounds.size.z));
                    float bottom=bounds.min.y;prop.localScale*=factor;
                    bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
                    prop.position+=Vector3.up*(bottom-bounds.min.y);PrefabUtility.RecordPrefabInstancePropertyModifications(prop);
                }
                var shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/Game/Prologue/Environment/OriginGround.shader");
                foreach(var message in ShaderUtil.GetShaderMessages(shader))if(message.severity==UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error)throw new Exception(message.message);
                var ground=AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Prologue/Environment/Materials/Ground.mat");ground.shader=shader;ground.SetTexture("_DirtTex",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/EmaceArt/Slavic World Free/Texture/Pobbles_Sand_Dirt.png"));EditorUtility.SetDirty(ground);
                // Keep the sky within the photographed landscape rather than revealing the void beyond its edge.
                var camera=UnityEngine.Object.FindAnyObjectByType<Camera>();
                Capture(camera,new Vector3(20,12,-29),new Vector3(0,1.5f,1),"Village-composition-03");
                Capture(camera,new Vector3(-22,4,-23),new Vector3(-15,2,-12),"Home-composition-03");
                EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllText(Evidence+"/GroundPass.json","{\"executed\":true,\"artReviewPending\":true}");EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);File.WriteAllText(Evidence+"/GroundFailure.txt",error.ToString());EditorApplication.Exit(1);}
        }
        static void Capture(Camera camera,Vector3 position,Vector3 focus,string name)
        {
            camera.transform.position=position;camera.transform.LookAt(focus);var rt=new RenderTexture(1280,720,24);camera.targetTexture=rt;camera.Render();var before=RenderTexture.active;RenderTexture.active=rt;
            var image=new Texture2D(1280,720,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();File.WriteAllBytes(Evidence+"/Captures/"+name+".png",image.EncodeToPNG());RenderTexture.active=before;camera.targetTexture=null;UnityEngine.Object.DestroyImmediate(image);rt.Release();UnityEngine.Object.DestroyImmediate(rt);
        }
    }
}
