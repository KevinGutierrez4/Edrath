using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace Edrath.Prologue.Editor
{
    public static class PrologueCameraBindings
    {
        public static void RepairCameraAnimationRoots()
        {
            const string evidence=".phase-evidence/PrologueProduction_20261208";
            try
            {
                string path="Assets/Scenes/Prologue_OriginVillage.unity";
                File.Copy(path,evidence+"/Before/Village-before-camera-binding.unity",false);
                var scene=EditorSceneManager.OpenScene(path);
                var director=UnityEngine.Object.FindAnyObjectByType<PlayableDirector>();
                var tracks=((TimelineAsset)director.playableAsset).GetOutputTracks().OfType<AnimationTrack>().ToArray();
                for(int index=0;index<tracks.Length;index++)
                {
                    var track=tracks[index];var original=(Animator)director.GetGenericBinding(track);var camera=original.transform;
                    var rotation=camera.localRotation;
                    var rig=new GameObject("Travelling_"+index);camera.SetParent(rig.transform,true);camera.name="ShotCamera";
                    UnityEngine.Object.DestroyImmediate(original);
                    var animator=rig.AddComponent<Animator>();animator.applyRootMotion=false;director.SetGenericBinding(track,animator);
                    var clip=((AnimationPlayableAsset)track.GetClips().First().asset).clip;
                    string clipPath=AssetDatabase.GetAssetPath(clip);File.Copy(clipPath,evidence+"/Before/"+Path.GetFileName(clipPath),false);
                    foreach(var binding in AnimationUtility.GetCurveBindings(clip))
                    {
                        var curve=AnimationUtility.GetEditorCurve(clip,binding);AnimationUtility.SetEditorCurve(clip,binding,null);
                        var fixedBinding=binding;fixedBinding.path="ShotCamera";AnimationUtility.SetEditorCurve(clip,fixedBinding,curve);
                    }
                    for(int axis=0;axis<4;axis++)clip.SetCurve("ShotCamera",typeof(Transform),"localRotation."+"xyzw"[axis],AnimationCurve.Constant(0,10,rotation[axis]));
                    clip.EnsureQuaternionContinuity();EditorUtility.SetDirty(clip);
                }
                EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllText(evidence+"/CameraBindingRepair.json","{\"reboundTracks\":"+tracks.Length+"}");EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);File.WriteAllText(evidence+"/CameraBindingFailure.txt",error.ToString());EditorApplication.Exit(1);}
        }
    }
}
