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
using UnityEditor;

namespace Edrath.Veldrath.Tests
{
    public sealed partial class RepertoireCombatJourney
    {
        [UnityTest,Timeout(180000)]
        public IEnumerator OriginalTrainingProfilesStillPresentTheirAttacks()
        {
            var dir=Path.Combine(ReviewOutput(),"Ensayo");
            Directory.CreateDirectory(dir);
            arena.AutoStartAtDemoThreshold=false;
            foreach(var initial in arena.Actors.ToArray()) if(initial!=null)initial.gameObject.SetActive(false);
            int count=0;
            foreach(var guid in AssetDatabase.FindAssets("t:EnemyDefinition",new[]{"Assets/Game/Data/Phase4Demo"}))
            {
                var def=AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if(!def.PrototypeOnly)continue;
                for(int i=0;i<def.Attacks.Length;i++)
                {
                    var home=new Vector3(-7,.05f,-5);
                    var actor=arena.Spawn(def,home,Quaternion.identity);
                    actor.Brain.enabled=false;actor.Mover.Stop();
                    var a=actor.Definition.Attacks[i];
                    var point=home+Vector3.forward*Mathf.Clamp(a.Range*.62f,a.MinimumRange+.1f,a.Range-.1f);
                    typeof(EnemyBrain).GetProperty("Phase").SetValue(actor.Brain,a.MinimumPhase);
                    arena.PlayerVitals.RestoreAtRest();arena.Player.Teleport(point,Quaternion.identity);
                    yield return null;Physics.SyncTransforms();
                    Assert.IsNull(actor.GetComponent<EnemyAttackArt3D>());
                    Assert.True(actor.Attack.TryBegin(a,point),def.Id+" / "+a.Label);
                    var center=(home+point)*.5f+Vector3.up;camera.transform.position=center+new Vector3(4,5,-5);camera.transform.LookAt(center);
                    bool captured=false;
                    for(int n=0;n<600 && actor.Attack.Stage!=EnemyAttackStage.Idle;n++)
                    {
                        actor.Attack.Tick();yield return null;
                        if(!captured && actor.Attack.Stage==EnemyAttackStage.Active)
                        {
                            VeldrathCapture.Render(camera,Path.Combine(dir,def.Id+"-"+i+".png"),768,432);
                            captured=true;
                        }
                    }
                    Assert.True(captured,def.Id);Assert.AreEqual(EnemyAttackStage.Idle,actor.Attack.Stage);
                    actor.Attack.Cancel();actor.gameObject.SetActive(false);UnityEngine.Object.Destroy(actor.gameObject);
                    count++;yield return null;
                }
            }
            Assert.AreEqual(16,count);
        }

        [UnityTest,Timeout(90000)]
        public IEnumerator RootStapleContactsAlongTheSide()
        {
            arena.AutoStartAtDemoThreshold=false;
            foreach(var initial in arena.Actors.ToArray())if(initial!=null)initial.gameObject.SetActive(false);
            var home=new Vector3(-7,.05f,-5);var center=home+Vector3.forward*3;
            var actor=XalkoraCast.Spawn(ArtProfile("xalkora:mimico-vegetal"),arena.transform,home,arena,79233,camera);
            actor.Brain.enabled=false;actor.Mover.Stop();actor.GetComponent<XalkoraEnemyLife>().enabled=false;
            var attack=actor.Definition.Attacks.Single(a=>a.RepertoireId=="new_auto_xk_root_staple");
            arena.PlayerVitals.RestoreAtRest();arena.Player.Teleport(center,Quaternion.identity);yield return null;
            Physics.SyncTransforms();Assert.True(actor.Attack.TryBegin(attack,center));
            // Step into the lateral root after the center has been committed.
            arena.Player.Teleport(center+Vector3.Cross(Vector3.up,actor.Attack.LockedDirection).normalized*1.15f,Quaternion.identity);Physics.SyncTransforms();
            camera.transform.position=center+new Vector3(5,5,-6);camera.transform.LookAt(center+Vector3.up*.55f);
            string dir=Path.Combine(ReviewOutput(),"Rizomas");Directory.CreateDirectory(dir);
            var art=actor.GetComponent<EnemyAttackArt3D>();bool saved=false;
            for(int tick=0;tick<600 && actor.Attack.Stage!=EnemyAttackStage.Idle;tick++)
            {
                actor.Attack.Tick();yield return null;
                if(art.AcceptedContacts>0&&!saved)
                {
                    VeldrathCapture.Render(camera,dir+"/ContactoLateral.png",1280,720);saved=true;
                }
            }
            Assert.True(saved);Assert.False(art.Overflowed);
            actor.Attack.Cancel();actor.gameObject.SetActive(false);UnityEngine.Object.Destroy(actor.gameObject);
        }
    }
}
#endif
