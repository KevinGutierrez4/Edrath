using System;
using System.IO;
using Edrath.Character;
using UnityEngine;
namespace Edrath.Enemies
{
    public static class AttackStatusNativeSelfcheck
    {
        [Serializable]sealed class Result{public bool success;public int passed;public string error;public bool quiet;}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Run()
        {
            var args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"-edrath-status-selfcheck");if(index<0||index+1>=args.Length)return;
            string path=args[index+1];if(File.Exists(path))throw new IOException("Fresh selfcheck result required");Directory.CreateDirectory(Path.GetDirectoryName(path));var result=new Result{quiet=Edrath.Core.QuietVerificationAudio.Requested};GameObject target=null,source=null;CharacterGameplayProfile profile=null;float scale=Time.timeScale;
            void Check(bool value,string label){if(!value)throw new InvalidOperationException(label);result.passed++;}
            try
            {
                Time.timeScale=1;source=new GameObject("Native status source");target=new GameObject("Native status target");profile=ScriptableObject.CreateInstance<CharacterGameplayProfile>();profile.DamageProtection=0;var health=target.AddComponent<CharacterVitals>();health.Configure(profile,1);var status=target.AddComponent<CombatStatusReceiver>();
                Check(status.ApplyDebuff(CombatDebuffKind.Exposed,6,.3f,source,2),"Exposure applied");Check(health.Health.Value==100,"Roar has no health cost");health.DamageFilter=(hit,t)=>hit.Amount*.25f;health.Receive(new DamageHit(80,source,2));Check(Mathf.Abs(health.Health.Value-62)<.01f,"Mitigation reduced correctly");health.DamageFilter=(hit,t)=>0;Check(!health.Receive(new DamageHit(80,source,2)),"Parry remains absolute");
                status.ApplyDebuff(CombatDebuffKind.Chill,5,1,source,2);Check(!status.Frozen,"One cold contact does not freeze");status.ApplyDebuff(CombatDebuffKind.Chill,5,1,source,2);status.ApplyDebuff(CombatDebuffKind.Chill,5,1,source,2);Check(status.Frozen&&status.MovementMultiplier==0,"Three stacks freeze");Check(!status.ApplyDebuff(CombatDebuffKind.Chill,5,1,source,2),"Freeze cannot chain lock");health.RestoreAtRest();Check(!status.Frozen&&status.MovementMultiplier==1,"Rest clears states");
                var library=Resources.Load<AttackIdentityLibrary>("AttackIdentity_v001/Library");Check(library!=null&&library.Models.Length==20,"Twenty model library included");foreach(var mesh in library.Models)Check(mesh!=null&&mesh.bounds.size.x>.05f&&mesh.bounds.size.y>.05f&&mesh.bounds.size.z>.05f,"Model has spatial extent");Check(Resources.Load<Shader>("AttackIdentity_v001/SpatialStatus").isSupported,"Native shader supported");Check(!result.quiet||AudioListener.volume==0,"Quiet mode output muted");result.success=true;
            }
            catch(Exception e){result.error=e.ToString();Debug.LogException(e);}
            finally{Time.timeScale=scale;if(target!=null)UnityEngine.Object.Destroy(target);if(source!=null)UnityEngine.Object.Destroy(source);if(profile!=null)UnityEngine.Object.Destroy(profile);File.WriteAllText(path,JsonUtility.ToJson(result,true));}
        }
    }
}
