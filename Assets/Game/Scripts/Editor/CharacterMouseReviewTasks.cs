using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Edrath.Character;
using UnityEditor;
using UnityEngine;
namespace Edrath.Editor
{
    public static class CharacterMouseReviewTasks
    {
        const string Root="ArtDirection/candidates/CharacterLocomotion_v004_MouseReview",Backup=".phase-backups/CharacterMouseReviewAssetsBefore_20261203_01/";
        [Serializable]sealed class Receipt{public bool success;public string utc,error;public int changedTextures,registeredWaists;}
        static string Hash(string p){using var s=SHA256.Create();return BitConverter.ToString(s.ComputeHash(File.ReadAllBytes(p))).Replace("-","").ToLowerInvariant();}
        public static void Import()
        {
            var result=new Receipt{utc=DateTime.UtcNow.ToString("O")};
            try{
                if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stopped Editor required.");
                var data=JsonUtility.FromJson<CharacterLocomotionV3Tasks.Registration>(File.ReadAllText(Root+"/Registration.json"));if(data.entries.Length!=128)throw new InvalidDataException("128 poses required.");
                var library=AssetDatabase.LoadAssetAtPath<ModularAppearanceLibrary>("Assets/Game/Resources/ModularAppearanceLibrary.asset");
                foreach(var r in data.entries){if(!r.target.StartsWith("Assets/Game/Art/Phase2PixelMotion/MotionFrames/")||Hash(r.target)!=Hash(Backup+r.target)||Hash(r.path)!=r.sha256)throw new InvalidDataException("Source changed after backup: "+r.name);}
                var changed=data.entries.Where(r=>Hash(r.target)!=r.sha256).ToArray();
                if(changed.Length!=2||!changed.Any(r=>r.name=="Walk_FrontRight_5")||!changed.Any(r=>r.name=="Walk_BackRight_2"))throw new InvalidDataException("Only the two diagnosed head textures may change.");
                foreach(var r in changed){File.Copy(r.path,r.target,true);AssetDatabase.ImportAsset(r.target,ImportAssetOptions.ForceUpdate|ImportAssetOptions.ForceSynchronousImport);}
                foreach(var r in data.entries){
                    var a=library.Sources.Single(s=>s.Sprite.name==r.name);
                    var expected=HeadPoseAuthoring.Build(JsonUtility.FromJson<HeadPoseMetadata>(JsonUtility.ToJson(r.headPose)),a.Sprite);
                    a.HeadPose=expected;a.Waist=new Vector2(r.waist[0],r.waist[1]);a.Torso=new Rect(r.torso[0],r.torso[1],r.torso[2],r.torso[3]);
                    if(a.Waist.y>=a.Neck.y-7||a.Waist.y<60)throw new InvalidDataException("Invalid measured waist: "+r.name);
                }
                library.InvalidateLookup();EditorUtility.SetDirty(library);AssetDatabase.SaveAssetIfDirty(library);
                result.success=true;result.changedTextures=2;result.registeredWaists=128;
            }catch(Exception e){result.error=e.ToString();Debug.LogException(e);}
            File.WriteAllText(Root+"/ImportResult.json",JsonUtility.ToJson(result,true));if(Application.isBatchMode)EditorApplication.Exit(result.success?0:2);
        }
    }
}
