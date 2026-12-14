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
    public static class PrologueShotComposition
    {
        public static void FrameDoorAndDesk()
        {
            const string evidence=".phase-evidence/PrologueProduction_20261208";
            try
            {
                const string path="Assets/Scenes/Prologue_OriginVillage.unity";File.Copy(path,evidence+"/Before/Village-before-shot-composition.unity",false);
                var scene=EditorSceneManager.OpenScene(path);var home=GameObject.Find("Hogar del explorador · Interior y exterior");
                var renders=home.GetComponentsInChildren<Renderer>();
                var door=renders.First(r=>r.name.Replace(" ","").Replace("_","").ToLowerInvariant().StartsWith("dooroakplank"));
                var desk=renders.First(r=>r.name.Replace(" ","").Replace("_","").ToLowerInvariant().StartsWith("writingdesktop"));
                var director=UnityEngine.Object.FindAnyObjectByType<PlayableDirector>();
                var tracks=((TimelineAsset)director.playableAsset).GetOutputTracks().OfType<AnimationTrack>().ToArray();
                var entry=door.bounds.center;var outward=Vector3.ProjectOnPlane(entry-home.transform.position,Vector3.up).normalized;
                Tune(director,tracks[2],entry+outward*7+Vector3.up*1.1f,entry+outward*5.5f+Vector3.up*.8f,entry+Vector3.up*.1f,evidence);
                var focus=desk.bounds.center+Vector3.up*.12f;
                Tune(director,tracks[3],focus+new Vector3(1.7f,1.6f,1.7f),focus+new Vector3(1.3f,1.4f,1.3f),focus,evidence);
                EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllText(evidence+"/ShotComposition.json","{\"doorAndDeskReframed\":true}");EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);File.WriteAllText(evidence+"/CompositionFailure.txt",error.ToString());EditorApplication.Exit(1);}
        }
        static void Tune(PlayableDirector director,AnimationTrack track,Vector3 from,Vector3 to,Vector3 focus,string evidence)
        {
            var animator=(Animator)director.GetGenericBinding(track);var camera=animator.transform.Find("ShotCamera");var rotation=Quaternion.LookRotation(focus-from);
            camera.SetPositionAndRotation(from,rotation);var clip=((AnimationPlayableAsset)track.GetClips().First().asset).clip;
            string path=AssetDatabase.GetAssetPath(clip);File.Copy(path,evidence+"/Before/composition-"+Path.GetFileName(path),false);
            for(int axis=0;axis<3;axis++)clip.SetCurve("ShotCamera",typeof(Transform),"localPosition."+"xyz"[axis],AnimationCurve.EaseInOut(0,from[axis],10,to[axis]));
            for(int axis=0;axis<4;axis++)clip.SetCurve("ShotCamera",typeof(Transform),"localRotation."+"xyzw"[axis],AnimationCurve.Constant(0,10,rotation[axis]));
            clip.EnsureQuaternionContinuity();EditorUtility.SetDirty(clip);
        }
    }
}
