using System;using System.IO;using UnityEngine;using UnityEditor;using UnityEngine.Timeline;
namespace Edrath.Veldrath.Editor
{
 public static class CinemaAuthor
 {
  public static void Build(){try{
   const string folder="Assets/Game/Data/Phase9Veldrath/CityArrivalCinema_20261210";if(AssetDatabase.IsValidFolder(folder))throw new Exception("Preserve imported content");AssetDatabase.CreateFolder("Assets/Game/Data/Phase9Veldrath","CityArrivalCinema_20261210");
   var s=AssetDatabase.LoadAssetAtPath<VeldrathArrivalSequence>("Assets/Game/Data/Phase9Veldrath/CityArrival_20261209/CityArrivalSequence.asset");if(s==null)throw new Exception("Missing existing campaign sequence");
   string root=".phase-evidence/CityArrivalCinema_20261210";s.Narration=new AudioClip[5];s.Subtitles=new[]{"Más allá de los senderos conocidos, la niebla envuelve una tierra de raíces y ruinas.","Veldrath. El Bosque Marchito. Entre sus árboles, el pasado sigue dejando huellas.","Junto a los viejos caminos, sus habitantes mantienen abiertos los hogares. La vida continúa.","Para unos, este lugar es un hogar. Para quien llega, un comienzo.","El viaje continúa. Y aquí, incluso la voluntad tiene un precio."};s.VoiceTimes=new[]{.5f,8,16,25,34};
   for(int i=0;i<6;i++){string n=i<5?"Narrator"+i:"ArrivalScore";File.Copy(root+"/"+n+".wav",folder+"/"+n+".wav");AssetDatabase.ImportAsset(folder+"/"+n+".wav");var ai=(AudioImporter)AssetImporter.GetAtPath(folder+"/"+n+".wav");var cfg=ai.defaultSampleSettings;cfg.loadType=AudioClipLoadType.CompressedInMemory;cfg.compressionFormat=AudioCompressionFormat.Vorbis;cfg.quality=.8f;cfg.preloadAudioData=true;ai.defaultSampleSettings=cfg;ai.forceToMono=true;ai.SaveAndReimport();var clip=AssetDatabase.LoadAssetAtPath<AudioClip>(folder+"/"+n+".wav");if(i<5){s.Narration[i]=clip;float end=i<4?s.VoiceTimes[i+1]-.25f:41.5f;if(clip.length>end-s.VoiceTimes[i])throw new Exception("Narration exceeds slot "+i+" duration "+clip.length);}else s.Score=clip;}
   foreach(var id in AssetDatabase.FindAssets("t:PrologueContent")){var c=AssetDatabase.LoadAssetAtPath<Edrath.Prologue.PrologueContent>(AssetDatabase.GUIDToAssetPath(id));if(c!=null){s.Step=c.stoneStep;break;}}
   var timeline=ScriptableObject.CreateInstance<TimelineAsset>();timeline.name="Llegada a Veldrath · dirección";timeline.durationMode=TimelineAsset.DurationMode.FixedLength;timeline.fixedDuration=42;var track=timeline.CreateTrack<VeldrathArrivalTrack>(null,"Carreta · actuación · cámaras · narración");var timelineClip=track.CreateClip<VeldrathArrivalClip>();timelineClip.start=0;timelineClip.duration=42;timelineClip.displayName="Llegada completa · motor existente";AssetDatabase.CreateAsset(timeline,folder+"/VeldrathArrival.playable");s.AuthoredTimeline=timeline;EditorUtility.SetDirty(s);AssetDatabase.SaveAssets();
   string output=Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT");Directory.CreateDirectory(output);File.WriteAllText(output+"/Prepared.json","{\"success\":true,\"timeline\":true,\"voices\":5,\"originalMusic\":true,\"sceneUnmodified\":true}");EditorApplication.Exit(0);
  }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(2);}}
 }
}
