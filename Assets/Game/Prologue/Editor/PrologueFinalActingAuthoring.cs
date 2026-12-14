using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Edrath.ArtTests;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using Unity.Cinemachine;
namespace Edrath.Prologue.Editor
{
    public static class PrologueFinalActingAuthoring
    {
        const string E=".phase-evidence/PrologueProduction_20261208/Completion";
        const string A="Assets/Game/Prologue/Completion";
        public static void Install()
        {
            try
            {
                if(File.Exists(".phase-evidence/PrologueProduction_20261208/CompletionActingFinal.json"))throw new Exception("Preserve final acting installation");
                File.Copy(A+"/PrologueContent.asset",E+"/Before/Content-before-standing.asset",false);File.Copy(A+"/PrologueActing.controller",E+"/Before/Controller-before-standing.controller",false);
                var content=AssetDatabase.LoadAssetAtPath<PrologueContent>(A+"/PrologueContent.asset");content.standingFrames=PrologueCompletionAuthoring.ImportActing("StandingInteraction_v001.png","Standing","Standing");
                var graph=AssetDatabase.LoadAssetAtPath<AnimatorController>(A+"/PrologueActing.controller");var mirrored=new Sprite[16];
                for(int n=0;n<16;n++)
                {
                    var texture=new Texture2D(2,2);texture.LoadImage(File.ReadAllBytes(A+"/Sprites/Standing_FrontLeft_"+n.ToString("D2")+".png"));var original=texture.GetPixels32();var pixels=new Color32[original.Length];for(int y=0;y<160;y++)for(int x=0;x<128;x++)pixels[y*128+x]=original[y*128+127-x];texture.SetPixels32(pixels);texture.Apply();string path=A+"/Sprites/Standing_FrontRight_"+n.ToString("D2")+".png";File.WriteAllBytes(path,texture.EncodeToPNG());UnityEngine.Object.DestroyImmediate(texture);AssetDatabase.ImportAsset(path);
                    var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.spritePixelsPerUnit=64;importer.filterMode=FilterMode.Point;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.alphaIsTransparency=true;importer.npotScale=TextureImporterNPOTScale.None;var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);settings.spriteAlignment=(int)SpriteAlignment.Custom;settings.spritePivot=new Vector2(.5f,.125f);settings.spriteMeshType=SpriteMeshType.FullRect;importer.SetTextureSettings(settings);importer.SaveAndReimport();mirrored[n]=AssetDatabase.LoadAssetAtPath<Sprite>(path);
                }
                for(int direction=0;direction<2;direction++)
                {
                    string name="PrologueStanding_"+(direction==0?"FrontLeft":"FrontRight");var clip=new AnimationClip{name=name,frameRate=10};var frames=direction==0?content.standingFrames:mirrored;var keys=new ObjectReferenceKeyframe[17];for(int i=0;i<17;i++)keys[i]=new ObjectReferenceKeyframe{time=i/10f,value=frames[Math.Min(15,i)]};AnimationUtility.SetObjectReferenceCurve(clip,new EditorCurveBinding{path="",type=typeof(SpriteRenderer),propertyName="m_Sprite"},keys);AssetDatabase.CreateAsset(clip,A+"/"+name+".anim");graph.layers[0].stateMachine.AddState(name).motion=clip;
                }
                content.markPoints=new Vector2[16];content.touchPoints=new Vector2[16];
                for(int n=0;n<16;n++)
                {
                    var texture=new Texture2D(2,2);texture.LoadImage(File.ReadAllBytes(A+"/Sprites/Contact_FrontLeft_"+n.ToString("D2")+".png"));var points=new List<Vector2>();int miny=160,maxy=0;for(int y=0;y<160;y++)for(int x=0;x<128;x++)if(texture.GetPixel(x,y).a>.5f){miny=Math.Min(y,miny);maxy=Math.Max(y,maxy);}
                    for(int y=Mathf.RoundToInt(miny+(maxy-miny)*.28f);y<=miny+(maxy-miny)*.72f;y++)for(int x=0;x<128;x++){Color32 c=texture.GetPixel(x,y);if(c.a>180&&c.r>130&&c.g>90&&c.b>60&&c.r>c.g*1.05f)points.Add(new Vector2(x,y));}
                    if(points.Count==0)throw new Exception("No visible arm skin for pose "+n);float left=points.Min(p=>p.x);var hand=points.Where(p=>p.x<=left+8).ToArray();content.markPoints[n]=hand.Aggregate(Vector2.zero,(a,p)=>a+p)/hand.Length;content.touchPoints[n]=new Vector2(left+1,hand.Average(p=>p.y));UnityEngine.Object.DestroyImmediate(texture);
                }
                EditorUtility.SetDirty(content);AssetDatabase.SaveAssets();
                foreach(var path in new[]{PrologueScenes.Village,PrologueScenes.Ruins})
                {
                    File.Copy(path,E+"/Before/"+(path==PrologueScenes.Village?"Village":"Ruins")+"-before-final-acting.unity",false);var scene=EditorSceneManager.OpenScene(path);content=AssetDatabase.LoadAssetAtPath<PrologueContent>(A+"/PrologueContent.asset");var actor=UnityEngine.Object.FindAnyObjectByType<Edrath.Player.ProtagonistController>();actor.gameObject.AddComponent<PrologueStandingActing>().Configure(content,UnityEngine.Object.FindAnyObjectByType<PrologueOpeningPerformance>());
                    if(path==PrologueScenes.Ruins)
                    {
                        var approach=UnityEngine.Object.FindObjectsByType<Transform>().Single(t=>t.name=="ApproachFragment");var fragment=UnityEngine.Object.FindAnyObjectByType<PrologueFragmentPresentation>();var rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(fragment.transform.position-approach.position,Vector3.up).normalized);
                        foreach(var root in UnityEngine.Object.FindObjectsByType<Transform>().Where(t=>t.name.StartsWith("Contacto · Plano")))
                        {
                            root.GetComponent<Animator>().applyRootMotion=false;int index=int.Parse(root.name.Substring(root.name.Length-1));var camera=root.Find("ShotCamera").GetComponent<CinemachineCamera>();var lens=camera.Lens;lens.FieldOfView=index<2?52:43;camera.Lens=lens;
                            if(index==1)
                            {
                                var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(A+"/FirstContactCamera1.anim");File.Copy(A+"/FirstContactCamera1.anim",E+"/Before/FirstContactCamera1-before-wide.anim",false);Vector3 from=approach.position+rotation*new Vector3(-4,2.3f,5.5f),to=from+rotation*new Vector3(.2f,0,-.25f);for(int axis=0;axis<3;axis++)clip.SetCurve("ShotCamera",typeof(Transform),"localPosition."+"xyz"[axis],AnimationCurve.EaseInOut(0,from[axis],4.8f,to[axis]));EditorUtility.SetDirty(clip);camera.transform.position=from;
                            }
                        }
                    }
                    EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
                }
                AssetDatabase.SaveAssets();File.WriteAllText(".phase-evidence/PrologueProduction_20261208/CompletionActingFinal.json","{\"contactFrames\":16,\"standingFrames\":16,\"mirroredStandingFrames\":16,\"skinAnchors\":16,\"contactReframed\":true,\"dormantCamerasPreserved\":true}");EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);File.WriteAllText(E+"/FinalActingFailure.txt",error.ToString());EditorApplication.Exit(1);}
        }
    }
}
