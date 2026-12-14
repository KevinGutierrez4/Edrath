using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Edrath.Prologue.Editor
{
    public static class PrologueSpriteImport
    {
        public static void ImportReachCandidate()
        {
            const string directory="Assets/Game/Prologue/Art/Candidates";
            const string evidence=".phase-evidence/PrologueProduction_20261208";
            try
            {
                var sheet=new Texture2D(2,2,TextureFormat.RGBA32,false);
                if(!sheet.LoadImage(File.ReadAllBytes(directory+"/ReachFrontLeft_v001.png")))throw new InvalidDataException("Unable to decode candidate sheet");
                if(sheet.width<64||sheet.height<64)throw new InvalidDataException("Source too small for the authored grid");
                string frames=directory+"/ReachFrontLeft_v001";Directory.CreateDirectory(frames);
                int width=Mathf.CeilToInt(sheet.width/4f),height=Mathf.CeilToInt(sheet.height/4f);float ppu=height/2.5f;
                var keys=new ObjectReferenceKeyframe[17];
                for(int i=0;i<16;i++)
                {
                    var frame=new Texture2D(width,height,TextureFormat.RGBA32,false);
                    int x0=Mathf.RoundToInt((i%4)*sheet.width/4f),x1=Mathf.RoundToInt((i%4+1)*sheet.width/4f);
                    int y0=Mathf.RoundToInt((3-i/4)*sheet.height/4f),y1=Mathf.RoundToInt((4-i/4)*sheet.height/4f);
                    frame.SetPixels(new Color[width*height]);frame.SetPixels(0,0,x1-x0,y1-y0,sheet.GetPixels(x0,y0,x1-x0,y1-y0));frame.Apply();
                    string path=frames+"/Reach_"+i.ToString("D2")+".png";
                    File.WriteAllBytes(path,frame.EncodeToPNG());UnityEngine.Object.DestroyImmediate(frame);
                    AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
                    var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
                    importer.spritePixelsPerUnit=ppu;var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);settings.spriteAlignment=(int)SpriteAlignment.Custom;settings.spritePivot=new Vector2(.5f,.08f);importer.SetTextureSettings(settings);importer.filterMode=FilterMode.Point;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.SaveAndReimport();
                    var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);if(sprite==null)throw new InvalidDataException("Frame failed to import "+path);
                    keys[i]=new ObjectReferenceKeyframe{time=i/10f,value=sprite};
                }
                keys[16]=new ObjectReferenceKeyframe{time=1.6f,value=keys[15].value};
                var clip=new AnimationClip{name="Prologue_ReachFrontLeft_candidate",frameRate=10};
                AnimationUtility.SetObjectReferenceCurve(clip,new EditorCurveBinding{path="",type=typeof(SpriteRenderer),propertyName="m_Sprite"},keys);
                AssetDatabase.CreateAsset(clip,directory+"/ReachFrontLeft_v001.anim");
                var controller=AnimatorController.CreateAnimatorControllerAtPath(directory+"/PrologueExpressions_v001.controller");
                var reach=controller.layers[0].stateMachine.AddState("ObserveAndReach");reach.motion=clip;controller.layers[0].stateMachine.defaultState=reach;
                AssetDatabase.SaveAssets();UnityEngine.Object.DestroyImmediate(sheet);
                File.WriteAllText(evidence+"/SpriteImport.json",JsonUtility.ToJson(new Receipt{frames=16,width=width,height=height,distinctSprites=keys.Take(16).Select(k=>k.value).Distinct().Count(),clipSeconds=clip.length,artApproved=false},true));
                EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);File.WriteAllText(evidence+"/SpriteImportFailure.txt",error.ToString());EditorApplication.Exit(1);}
        }
        [Serializable]sealed class Receipt{public int frames,width,height,distinctSprites;public float clipSeconds;public bool artApproved;}
    }
}
