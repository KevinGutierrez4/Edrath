#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using Edrath.Enemies;
using Edrath.Xalkora;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Edrath.Veldrath.Tests
{
    public sealed partial class RepertoireCombatJourney
    {
        [UnityTest,Timeout(180000)]
        public IEnumerator CombatFeedbackPolishTracksRealWindupsAndHits()
        {
            string dir=Path.Combine(ReviewOutput(),"Feedback");
            Directory.CreateDirectory(dir);
            arena.AutoStartAtDemoThreshold=false;
            foreach(var initial in arena.Actors.ToArray())if(initial!=null)initial.gameObject.SetActive(false);
            Time.captureDeltaTime=1f/30;
            foreach(string id in new[]{"veldrath:lobo-corrupto","veldrath:guardian-corteza","xalkora:devorarramas"})
            {
                var home=new Vector3(-7,.05f,-5);
                var def=ArtProfile(id);
                var actor=id.StartsWith("xalkora:")?XalkoraCast.Spawn(def,arena.transform,home,arena,99734,camera):arena.Spawn(def,home,Quaternion.identity);
                actor.Brain.enabled=false;actor.Mover.Stop();
                var life=actor.GetComponent<XalkoraEnemyLife>();if(life!=null)life.enabled=false;
                var attack=actor.Definition.Attacks[0];
                typeof(EnemyBrain).GetProperty("Phase").SetValue(actor.Brain,attack.MinimumPhase);
                var target=home+Vector3.forward*(id.StartsWith("xalkora:")?2.4f:1.45f);
                arena.PlayerVitals.RestoreAtRest();arena.Player.Teleport(target,Quaternion.identity);
                var midpoint=(home+target)*.5f+Vector3.up*1.1f;
                camera.transform.position=midpoint+new Vector3(4,3,-4);
                camera.transform.LookAt(midpoint);
                foreach(var plane in actor.GetComponentsInChildren<Edrath.ArtTests.SpriteYBillboard>())plane.Bind(camera);
                foreach(var plane in arena.Player.GetComponentsInChildren<Edrath.ArtTests.SpriteYBillboard>())plane.Bind(camera);
                yield return null;Physics.SyncTransforms();
                var audio=actor.GetComponent<EnemySoundFeedback>();
                var art=actor.GetComponent<EnemyAttackArt3D>();
                string contract=JsonUtility.ToJson(attack);
                Assert.True(actor.Attack.TryBegin(attack,target));
                string name=id.Replace(':','-');bool captured=false;int tick=0;
                while(actor.Attack.Stage!=EnemyAttackStage.Idle&&tick<600)
                {
                    actor.Attack.Tick();yield return null;
                    VeldrathCapture.Render(camera,dir+"/Film/"+name+"/"+(tick++).ToString("D4")+".png",768,432);
                    if(!captured && art.AcceptedContacts>0)
                    {
                        // Render the identical live frame with and without the clarity attenuation.
                        var renderer=art.transform.Find("Attack material response 3D").GetComponent<MeshRenderer>();
                        var block=new MaterialPropertyBlock();renderer.GetPropertyBlock(block);
                        var focus=block.GetVector("_ClarityFocus");
                        VeldrathCapture.Render(camera,dir+"/"+name+"-Clarity.png",1280,720);
                        block.SetVector("_ClarityFocus",new Vector4(focus.x,focus.y,focus.z,0));renderer.SetPropertyBlock(block);
                        var body=actor.GetComponent<EnemyPresentation>().BodyRenderer.sharedMaterial;
                        bool bodyClarity=body.HasProperty("_ClarityFocus");
                        if(bodyClarity)body.SetVector("_ClarityFocus",Vector4.zero);
                        VeldrathCapture.Render(camera,dir+"/"+name+"-Opaque.png",1280,720);
                        block.SetVector("_ClarityFocus",focus);renderer.SetPropertyBlock(block);if(bodyClarity)body.SetVector("_ClarityFocus",focus);
                        captured=true;
                    }
                }
                Assert.Less(tick,600);
                Assert.AreEqual(1,audio.PreparationSounds);
                var profile=EnemyAttackVfxProfile.For(actor.Definition.Id,attack);
                Assert.AreEqual(EnemySoundFeedback.GestureClip(profile.gesture),audio.LastAttackClip);
                Assert.NotNull(audio.ContactClip());Assert.True(captured,id+" contact capture");
                Assert.AreEqual(contract,JsonUtility.ToJson(attack));Assert.False(art.Overflowed);
                File.WriteAllText(dir+"/"+name+".json",JsonUtility.ToJson(new FeedbackReceipt{
                    enemy=id,release=audio.LastAttackClip,contact=audio.ContactClip().name,
                    preparation=audio.PreparationSounds,accepted=art.AcceptedContacts},true));
                actor.Attack.Cancel();actor.gameObject.SetActive(false);UnityEngine.Object.Destroy(actor.gameObject);yield return null;
            }
        }
        [Serializable] sealed class FeedbackReceipt
        {
            public string enemy,release,contact;
            public int preparation,accepted;
        }
    }
}
#endif
