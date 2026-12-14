#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using Edrath.Core;
using Edrath.Enemies;
using Edrath.Character;
using Edrath.Nivoria;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEditor;
using NUnit.Framework;
using Object=UnityEngine.Object;
namespace Edrath.Veldrath.Tests
{
    public sealed partial class RepertoireCombatJourney
    {
        ArenaDirector arena;float priorCapture;string folder;Camera camera;
        [Serializable]sealed class Case{public string enemy,pattern,error;public int phase,offers,maxVertices;public float healthLost;public bool windup,active,recovery,passed;}
        [Serializable]sealed class Receipt{public bool success;public List<Case> cases=new List<Case>();}
        [UnitySetUp]public IEnumerator Setup()
        {
            folder=(Environment.GetEnvironmentVariable("EDRATH_ABILITY_REVIEW_ROOT")??"Docs/CombatRepertoire_20261207")+"/Combat/"+Guid.NewGuid().ToString("N");Directory.CreateDirectory(folder);
            priorCapture=Time.captureDeltaTime;Time.captureDeltaTime=Environment.GetEnvironmentVariable("EDRATH_REPERTOIRE_HZ")=="30"?1f/30:1f/60;Time.timeScale=1;Application.runInBackground=true;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseFourScenes.CombatDemo,new LoadSceneParameters(LoadSceneMode.Single));yield return null;yield return null;
            arena=Object.FindAnyObjectByType<ArenaDirector>();var orbit=arena.Binding.OrbitControl;orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;Time.timeScale=1;arena.Player.BindInput(null,null);arena.Player.InputSuspended=false;
            var go=new GameObject("RepertoireCamera_TEST_ONLY");camera=go.AddComponent<Camera>();camera.CopyFrom(arena.Binding.CameraRig.Output);camera.enabled=false;camera.fieldOfView=50;
        }
        EnemyDefinition Profile(string id)
        {
            if(id.StartsWith("veldrath:"))foreach(var guid in AssetDatabase.FindAssets("t:EnemyDefinition",new[]{"Assets/Game/Data/Phase9Veldrath","Assets/Game/Data/Phase7Canonical"}))
            {var p=AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(guid));if(p.Id==id&&!p.PrototypeOnly)return p;}
            int family=Array.IndexOf(new[]{"nivoria:caballero-sepultado","nivoria:espectro-glacial","nivoria:gusano-hielo","nivoria:coloso-permafrost","nivoria:sacerdote-nieve","nivoria:lobo-escarcha"},id);
            return family>=0?NivoriaFamilies.Profile(family):id=="nivoria:capitan-escarchado"?NivoriaRegionalActors.Profile(true):NivoriaCast.Boss(id.Contains("astronoma")?1:id.Contains("abismo")?2:3);
        }
        [UnityTest,Timeout(1200000)]public IEnumerator EveryReviewedPatternExecutesWithRealNavigationHurtboxesAndDamage()
        {
            var receipt=new Receipt();string only=Environment.GetEnvironmentVariable("EDRATH_REPERTOIRE_FILTER");
            foreach(var s in EnemyRepertoireCatalogue.Board.items)foreach(var move in s.actions)
            {
                if(!string.IsNullOrEmpty(only)&&!only.Split(';').Contains(move.pattern))continue;
                var row=new Case{enemy=s.id,pattern=move.pattern,phase=move.phase};receipt.cases.Add(row);
                var target=new Vector3(-7,.05f,-5);arena.Player.Teleport(target,Quaternion.identity);arena.PlayerVitals.RestoreAtRest();
                var profile=Profile(s.id);var spawn=target+Vector3.forward*(move.pattern=="new_auto_wolf_roar"?3:5);var enemy=arena.Spawn(profile,spawn,Quaternion.Euler(0,180,0));enemy.Brain.enabled=false;enemy.Mover.Stop();typeof(EnemyBrain).GetProperty("Phase").SetValue(enemy.Brain,move.phase);
                if(s.id.StartsWith("veldrath:"))enemy.GetComponent<EnemyPresentation>().BodyRenderer.sharedMaterial=arena.SpriteMaterial;
                yield return null;Physics.SyncTransforms();
                var attack=enemy.Definition.Attacks.Single(a=>a.RepertoireId==move.pattern);float health=arena.PlayerVitals.Health.Value;bool began=enemy.Attack.TryBegin(attack,target);
                camera.transform.position=target+new Vector3(8,9,-9);camera.transform.LookAt(target+Vector3.up);
                bool prepSaved=false,hitSaved=false;float until=Time.realtimeSinceStartup+30;
                while(began&&enemy.Attack.Stage!=EnemyAttackStage.Idle&&Time.realtimeSinceStartup<until)
                {
                    enemy.Attack.Tick();row.windup|=enemy.Attack.Stage==EnemyAttackStage.Windup;row.active|=enemy.Attack.Stage==EnemyAttackStage.Active;row.recovery|=enemy.Attack.Stage==EnemyAttackStage.Recovery;
                    row.maxVertices=Mathf.Max(row.maxVertices,enemy.Attack.Repertoire.VertexCount);
                    if(!prepSaved&&enemy.Attack.Stage==EnemyAttackStage.Windup&&enemy.Attack.Elapsed>attack.Windup*.5f){prepSaved=true;VeldrathCapture.Render(camera,folder+"/"+move.pattern+"-Windup.png",960,540);}
                    if(!hitSaved&&enemy.Attack.Repertoire.Offers>0){hitSaved=true;VeldrathCapture.Render(camera,folder+"/"+move.pattern+"-Contact.png",960,540);}
                    yield return null;
                }
                row.offers=enemy.Attack.Repertoire.Offers;row.healthLost=health-arena.PlayerVitals.Health.Value;
                bool statusOnly=move.pattern=="new_auto_wolf_roar";bool state=arena.Player.GetComponent<CombatStatusReceiver>().HasDebuff(CombatDebuffKind.Exposed);
                row.passed=began&&row.windup&&row.active&&row.recovery&&row.offers>0&&!enemy.Attack.Repertoire.GeometryOverflowed&&(statusOnly?Mathf.Abs(row.healthLost)<.01f&&state:row.healthLost>0);
                if(!row.passed)row.error="begin="+began+" stages="+row.windup+"/"+row.active+"/"+row.recovery+" offers="+row.offers+" lost="+row.healthLost+" blocked="+enemy.Attack.Repertoire.BlockedMoves+" overflow="+enemy.Attack.Repertoire.GeometryOverflowed;
                enemy.Attack.Cancel();enemy.gameObject.SetActive(false);Object.Destroy(enemy.gameObject);yield return null;
                File.WriteAllText(folder+"/Progress.json",JsonUtility.ToJson(receipt,true));
            }
            receipt.success=receipt.cases.Count>0&&receipt.cases.All(c=>c.passed);File.WriteAllText(folder+"/Result.json",JsonUtility.ToJson(receipt,true));Assert.IsTrue(receipt.success,string.Join("\n",receipt.cases.Where(c=>!c.passed).Select(c=>c.pattern+": "+c.error)));
        }
        [UnityTearDown]public IEnumerator Cleanup(){Time.timeScale=1;Time.captureDeltaTime=priorCapture;if(camera!=null)Object.Destroy(camera.gameObject);yield return null;}
    }
}
#endif
