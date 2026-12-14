#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.Enemies;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Edrath.Veldrath.Tests
{
    public sealed partial class RepertoireCombatJourney
    {
        [Serializable] sealed class EncounterResult
        {
            public int peakVisible, peakCombinedVertices, executions, contactEvents;
            public double baselineMedianMs, baselineP95Ms, enabledMedianMs, enabledP95Ms;
            public int baselineFrames, enabledFrames;
        }

        [UnityTest,Timeout(300000)] public IEnumerator SimultaneousAndSequentialAttackReliefs()
        {
            string output=Path.Combine(ReviewOutput(),"Encuentro");
            Directory.CreateDirectory(output);
            arena.AutoStartAtDemoThreshold=false;
            foreach(var existing in arena.Actors.ToArray())
                if(existing!=null)existing.gameObject.SetActive(false);
            Vector3 center=new Vector3(-7,.05f,-5);
            camera.transform.position=center+new Vector3(4,6,-7);
            camera.transform.LookAt(center+Vector3.up*.7f);
            var result=new EncounterResult();
            var enabledTimes=new List<double>();
            var baselineTimes=new List<double>();
            // Counterbalanced repeats; individual wall intervals are Editor frame times, including rendering.
            foreach(int pass in new[]{0,1,2,3,4})
            {
                bool enabled=pass==0||pass==2||pass==3;
                var actors=new List<EnemyActor>();
                var art=new List<EnemyAttackArt3D>();
                arena.PlayerVitals.RestoreAtRest();
                arena.Player.Teleport(center,Quaternion.identity);
                for(int i=0;i<3;i++)
                {
                    var facing=Quaternion.Euler(0,i*120,0)*Vector3.forward;
                    var def=Profile(i==1?"veldrath:guardian-corteza":"veldrath:lobo-corrupto");
                    var actor=arena.Spawn(def,center-facing*1.25f,Quaternion.LookRotation(facing));
                    actor.Brain.enabled=false;
                    actor.Mover.Stop();
                    actors.Add(actor);
                    var visual=actor.GetComponent<EnemyAttackArt3D>();
                    visual.enabled=enabled;
                    art.Add(visual);
                }
                yield return null;
                Physics.SyncTransforms();
                for(int sequence=0;sequence<2;sequence++)
                {
                    arena.PlayerVitals.RestoreAtRest();
                    foreach(var actor in actors)
                    {
                        var attack=actor.Definition.Attacks[0];
                        Assert.True(actor.Attack.TryBegin(attack,center),actor.Definition.Id+" "+sequence);
                        if(enabled)result.executions++;
                    }
                    // Sample the complete attack and its own cooldown before reusing the same move.
                    float cycle=actors.Max(a=>{var def=a.Definition.Attacks[0];return def.Windup+def.ActiveSeconds+def.Recovery+Mathf.Max(.65f,def.Cooldown);});
                    int frames=Mathf.CeilToInt((cycle+.25f)/Time.captureDeltaTime);
                    for(int tick=0;tick<frames;tick++)
                    {
                        long start=System.Diagnostics.Stopwatch.GetTimestamp();
                        foreach(var actor in actors)actor.Attack.Tick();
                        yield return null;
                        double ms=(System.Diagnostics.Stopwatch.GetTimestamp()-start)*1000.0/System.Diagnostics.Stopwatch.Frequency;
                        if(pass>0)(enabled?enabledTimes:baselineTimes).Add(ms);
                        if(enabled)
                        {
                            int visible=art.Count(v=>v.Visible);
                            result.peakVisible=Math.Max(visible,result.peakVisible);
                            result.peakCombinedVertices=Math.Max(result.peakCombinedVertices,art.Sum(v=>v.Visible?v.VertexCount:0));
                            Assert.False(art.Any(v=>v.Overflowed));
                            if(pass==0&&sequence==0&&(tick==18||tick==33||tick==47))
                                VeldrathCapture.Render(camera,Path.Combine(output,"Grupo-"+tick+".png"),1280,720);
                        }
                    }
                    Assert.True(actors.All(a=>a.Attack.Stage==EnemyAttackStage.Idle));
                }
                foreach(var actor in actors)
                {
                    result.contactEvents+=actor.GetComponent<EnemyAttackArt3D>().AcceptedContacts;
                    actor.Attack.Cancel();
                    actor.gameObject.SetActive(false);
                    Assert.False(actor.GetComponent<EnemyAttackArt3D>().Visible);
                    UnityEngine.Object.Destroy(actor.gameObject);
                }
                yield return null;
            }
            enabledTimes.Sort();baselineTimes.Sort();
            double Percentile(List<double> times,double percentile)=>times[(int)Math.Ceiling(times.Count*percentile)-1];
            result.enabledFrames=enabledTimes.Count;result.baselineFrames=baselineTimes.Count;
            result.enabledMedianMs=Percentile(enabledTimes,.5);result.enabledP95Ms=Percentile(enabledTimes,.95);
            result.baselineMedianMs=Percentile(baselineTimes,.5);result.baselineP95Ms=Percentile(baselineTimes,.95);
            File.WriteAllText(Path.Combine(output,"Resultado.json"),JsonUtility.ToJson(result,true));
            Assert.AreEqual(3,result.peakVisible);
            Assert.Greater(result.contactEvents,0);
        }
    }
}
#endif
