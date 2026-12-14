using System;using System.IO;using System.Linq;using UnityEngine;using UnityEditor;using UnityEngine.Timeline;
namespace Edrath.Veldrath.Editor
{
 public static class CinemaTimelineRepair
 {
  public static void Build(){try{
   const string file="Assets/Game/Data/Phase9Veldrath/CityArrivalCinema_20261210/VeldrathArrival_v002.playable";if(AssetDatabase.LoadMainAssetAtPath(file)!=null)throw new Exception("Preserve repaired Timeline");
   var timeline=ScriptableObject.CreateInstance<TimelineAsset>();timeline.name="Llegada a Veldrath · producción";timeline.durationMode=TimelineAsset.DurationMode.FixedLength;timeline.fixedDuration=42;
   AssetDatabase.CreateAsset(timeline,file); // Persist the parent before Timeline creates its subassets.
   var track=timeline.CreateTrack<VeldrathArrivalTrack>(null,"Llegada · actuación · cámaras · audio");var clip=track.CreateClip<VeldrathArrivalClip>();clip.start=0;clip.duration=42;clip.displayName="Llegada completa";
   var s=AssetDatabase.LoadAssetAtPath<VeldrathArrivalSequence>("Assets/Game/Data/Phase9Veldrath/CityArrival_20261209/CityArrivalSequence.asset");s.AuthoredTimeline=timeline;EditorUtility.SetDirty(s);EditorUtility.SetDirty(track);EditorUtility.SetDirty(timeline);AssetDatabase.SaveAssets();
   var assets=AssetDatabase.LoadAllAssetsAtPath(file);if(assets.Length<3||track.GetClips().Count()!=1)throw new Exception("Missing serialized track/clip");
   var output=Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT");Directory.CreateDirectory(output);File.WriteAllText(output+"/Prepared.json","{\"success\":true,\"persistentTrackAndClip\":true,\"subassets\":"+assets.Length+"}");EditorApplication.Exit(0);
  }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(2);}}
 }
}
