using System;
using System.IO;
using UnityEngine;
namespace Edrath.Enemies
{
    public static class RepertoireNativeSelfcheck
    {
        [Serializable]sealed class Result{public bool success,quiet;public int enemies,patterns,samples,maxVertices;public string error;}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Run()
        {
            var args=Environment.GetCommandLineArgs();int at=Array.IndexOf(args,"-edrath-repertoire-selfcheck");if(at<0||at+1>=args.Length)return;
            string file=args[at+1];if(File.Exists(file))throw new IOException("Fresh native repertoire evidence required");Directory.CreateDirectory(Path.GetDirectoryName(file));var result=new Result{quiet=Edrath.Core.QuietVerificationAudio.Requested&&AudioListener.volume==0};
            try
            {
                var shape=new EnemyRepertoireChoreography();var builder=new RepertoireMeshBuilder();
                foreach(var subject in EnemyRepertoireCatalogue.Board.items)
                {
                    result.enemies++;var profile=ScriptableObject.CreateInstance<EnemyDefinition>();profile.Id=subject.id;profile.Role=subject.boss?EnemyRole.Boss:EnemyRole.Normal;
                    var attacks=EnemyRepertoireCatalogue.Create(profile);if(attacks.Length!=subject.actions.Length)throw new InvalidOperationException("Missing native repertoire");UnityEngine.Object.Destroy(profile);
                    foreach(var move in subject.actions)
                    {
                        bool contact=false;result.patterns++;
                        for(int stage=0;stage<3;stage++)for(int frame=0;frame<=12;frame++)
                        {
                            shape.Evaluate(subject,move,stage,frame/12f);builder.Clear();for(int i=0;i<shape.ShapeCount;i++)builder.Add(shape.Shape(i),Matrix4x4.identity);
                            if(shape.Overflowed||builder.Overflowed)throw new InvalidOperationException("Native geometry overflow: "+move.pattern);result.maxVertices=Mathf.Max(result.maxVertices,builder.Count);result.samples++;if(stage==1&&shape.Contacts.Count>0)contact=true;
                        }
                        if(!contact)throw new InvalidOperationException("Missing native impacts: "+move.pattern);
                    }
                }
                if(result.enemies!=20||result.patterns!=85||!result.quiet)throw new InvalidOperationException("Wrong native repertoire count or audible verification");result.success=true;
            }
            catch(Exception e){result.error=e.ToString();Debug.LogException(e);}
            finally{File.WriteAllText(file,JsonUtility.ToJson(result,true));}
        }
    }
}
