using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Edrath.Prologue.Editor
{
    public static class PrologueContactPolish
    {
        public static void Apply()
        {
            const string A="Assets/Game/Prologue/Completion",E=".phase-evidence/PrologueProduction_20261208/Completion";
            try
            {
                File.Copy(A+"/PrologueContent.asset",E+"/Before/Content-before-arm-refinement.asset",false);var content=AssetDatabase.LoadAssetAtPath<PrologueContent>(A+"/PrologueContent.asset");
                for(int n=0;n<16;n++)
                {
                    var texture=new Texture2D(2,2);texture.LoadImage(File.ReadAllBytes(A+"/Sprites/Contact_FrontLeft_"+n.ToString("D2")+".png"));var points=new List<Vector2>();int miny=160,maxy=0;for(int y=0;y<160;y++)for(int x=0;x<128;x++)if(texture.GetPixel(x,y).a>.5f){miny=Math.Min(y,miny);maxy=Math.Max(y,maxy);}
                    for(int y=Mathf.RoundToInt(miny+(maxy-miny)*.28f);y<=miny+(maxy-miny)*.62f;y++)for(int x=0;x<128;x++){Color32 c=texture.GetPixel(x,y);if(c.a>180&&c.r>130&&c.g>90&&c.b>60&&c.r>c.g*1.05f)points.Add(new Vector2(x,y));}
                    if(points.Count==0)throw new Exception("No arm pixels for "+n);float left=points.Min(p=>p.x);var hand=points.Where(p=>p.x<=left+8).ToArray();var center=hand.Aggregate(Vector2.zero,(a,p)=>a+p)/hand.Length;content.markPoints[n]=hand.OrderBy(p=>(p-center).sqrMagnitude).First();UnityEngine.Object.DestroyImmediate(texture);
                }
                EditorUtility.SetDirty(content);AssetDatabase.SaveAssets();File.Copy(PrologueScenes.Ruins,E+"/Before/Ruins-before-final-contact-layout.unity",false);var scene=EditorSceneManager.OpenScene(PrologueScenes.Ruins);var contact=UnityEngine.Object.FindAnyObjectByType<PrologueContactDirector>();var fragment=UnityEngine.Object.FindAnyObjectByType<PrologueFragmentPresentation>();var q=Quaternion.LookRotation(Vector3.ProjectOnPlane(fragment.transform.position-contact.Approach.position,Vector3.up).normalized);
                for(int n=1;n<=2;n++)
                {
                    string path=A+"/FirstContactCamera"+n+".anim";File.Copy(path,E+"/Before/FirstContactCamera"+n+"-before-side-layout.anim",false);var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);Vector3 offset=n==1?new Vector3(-6,2.3f,3):new Vector3(-4,1.8f,2.5f);var from=contact.Approach.position+q*offset;var to=from+q*new Vector3(.2f,0,-.25f);float duration=n==1?4.8f:3.2f;for(int axis=0;axis<3;axis++)clip.SetCurve("ShotCamera",typeof(Transform),"localPosition."+"xyz"[axis],AnimationCurve.EaseInOut(0,from[axis],duration,to[axis]));EditorUtility.SetDirty(clip);
                }
                EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllText(".phase-evidence/PrologueProduction_20261208/CompletionContactPolished.json","{\"armAnchorsOnSkinPixels\":16,\"sideContactComposition\":true}");EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);File.WriteAllText(E+"/ContactPolishFailure.txt",error.ToString());EditorApplication.Exit(1);}
        }
    }
}
