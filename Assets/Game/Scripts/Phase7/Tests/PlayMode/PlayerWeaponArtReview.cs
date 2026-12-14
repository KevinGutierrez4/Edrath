#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using Edrath.Character;
using Edrath.Enemies;
using Edrath.InputSystem;
using Edrath.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Edrath.Veldrath.Tests
{
    public sealed partial class RepertoireCombatJourney
    {
        sealed class GuardInput : IGameplayInputSource
        {
            public InputCommand pressed;
            public GameplayInputFrame Frame => new GameplayInputFrame(Vector2.zero, Vector3.forward, pressed, InputCommand.Block);
            public InputCommand ConsumePressed() { var value=pressed; pressed=InputCommand.None; return value; }
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator PlayerArtForEveryCommittedWeaponMove()
        {
            string output = ReviewOutput();
            Assert.IsNotEmpty(output);
            output = Path.Combine(output, "Player");
            Directory.CreateDirectory(output);
            arena.AutoStartAtDemoThreshold = false;
            foreach (var existing in arena.Actors.ToArray()) if (existing != null) existing.gameObject.SetActive(false);
            Time.captureDeltaTime = 1f/60;
            var combat = arena.PlayerCombat;
            var actions = arena.Player.GetComponent<CharacterActions>();
            var art = combat.GetComponent<PlayerWeaponArt3D>();
            Assert.NotNull(art, "Normal combat FX binding");
            var home = new Vector3(-7,.05f,-5);
            int tested=0;
            foreach (WeaponKind kind in Enum.GetValues(typeof(WeaponKind)))
            {
                combat.UnlockForTraining(kind);
                Assert.True(combat.TryEquip(kind));
                var moves = kind == WeaponKind.Axe ? new[]{WeaponMove.Basic,WeaponMove.Basic,WeaponMove.Basic,WeaponMove.Strong,WeaponMove.Special} :
                    kind == WeaponKind.Bow ? new[]{WeaponMove.Basic,WeaponMove.Strong,WeaponMove.Special,WeaponMove.Trap} :
                    new[]{WeaponMove.Basic,WeaponMove.Strong,WeaponMove.Special};
                int expectedCombo=0;
                foreach (var move in moves)
                {
                    arena.PlayerVitals.RestoreAtRest();
                    arena.Player.Teleport(home,Quaternion.identity);
                    float distance = kind==WeaponKind.Bow&&move==WeaponMove.Special ? combat.Catalogue.RainDistance :
                        move==WeaponMove.Trap?combat.Definition.Trap.Range:
                        kind==WeaponKind.Bow||kind==WeaponKind.Staff?3.5f:1.35f;
                    var enemy=arena.Spawn(Profile("veldrath:guardian-corteza"),home+Vector3.forward*distance,Quaternion.Euler(0,180,0));
                    enemy.Brain.enabled=false; enemy.Mover.Stop(); yield return null;
                    Physics.SyncTransforms();
                    if(kind==WeaponKind.Rapier && move==WeaponMove.Special)
                    {
                        var guard=new GuardInput{pressed=InputCommand.Block};arena.Player.BindInput(guard,null);yield return null;
                        arena.PlayerVitals.Receive(new DamageHit(16,enemy.gameObject,2,direction:Vector3.back));
                        arena.Player.BindInput(null,null); yield return null;
                        Assert.True(combat.CounterAvailable,"Parry opens counter");
                    }
                    var focus=home+Vector3.forward*distance*.5f+Vector3.up*1.05f;
                    camera.transform.position=focus+new Vector3(4,2.7f,-3)*Mathf.Max(.82f,distance*.17f);
                    if (kind==WeaponKind.Bow && move==WeaponMove.Special)
                    {
                        focus=home+Vector3.forward*distance*.56f+Vector3.up*2.2f;
                        camera.transform.position=focus+new Vector3(1.05f,.70f,-.53f)*distance;
                    }
                    camera.transform.LookAt(focus);
                    foreach (var plane in enemy.GetComponentsInChildren<Edrath.ArtTests.SpriteYBillboard>()) plane.Bind(camera);
                    foreach (var plane in arena.Player.GetComponentsInChildren<Edrath.ArtTests.SpriteYBillboard>()) plane.Bind(camera);
                    string name=kind+"-"+move+"-"+tested.ToString("D2");
                    bool released=false;
                    void TrackRelease(WeaponCombat _) { released=true; }
                    combat.AttackReleased+=TrackRelease;
                    if(move==WeaponMove.Strong && combat.Definition.ChargesStrong)
                    {
                        Assert.True(combat.BeginCharge(Vector3.forward,Time.time));
                        yield return new WaitForSeconds(.5f);
                        Assert.Greater(art.VertexCount,0,"Charge visible");
                        VeldrathCapture.Render(camera,output+"/"+name+"-Charge.png");
                        Assert.True(combat.ReleaseCharge(Time.time));
                    }
                    else Assert.True(combat.TryUse(move,Vector3.forward,Time.time),combat.LastMessage);
                    if (kind==WeaponKind.Axe && move==WeaponMove.Basic)
                        Assert.AreEqual(++expectedCombo,combat.ComboStep,"Actual combo position");
                    int originalHits=combat.World.AcceptedHits;
                    float until=Time.time+3;
                    bool stroke=false,contact=false;
                    int visibleFrames=0, tick=0;
                    bool record=(kind==WeaponKind.Rapier && move==WeaponMove.Special)||(kind==WeaponKind.Axe&&move==WeaponMove.Strong)||
                        (kind==WeaponKind.Bow&&move==WeaponMove.Special)||(kind==WeaponKind.Staff&&move==WeaponMove.Special);
                    do
                    {
                        yield return null;
                        Assert.False(art.Overflowed,name);
                        if(record && tick++%2==0) VeldrathCapture.Render(camera,output+"/Film/"+name+"/"+((tick-1)/2).ToString("D4")+".png",768,432);
                        if(released && art.VertexCount>0 && combat.ActiveAttack && ++visibleFrames==3)
                        { VeldrathCapture.Render(camera,output+"/"+name+"-Action.png"); stroke=true; }
                        if(!contact && combat.World.AcceptedHits>originalHits && art.VertexCount>0)
                        { VeldrathCapture.Render(camera,output+"/"+name+"-Contact.png"); contact=true; }
                    }
                    while(Time.time<until&&(actions.Busy||!contact));
                    combat.AttackReleased-=TrackRelease;
                    Assert.True(stroke,name+" release missing");
                    Assert.True(contact,name+" target contact missing");
                    enemy.gameObject.SetActive(false);UnityEngine.Object.Destroy(enemy.gameObject);
                    // Allow an impact to dissipate before sampling another independent release.
                    if (kind==WeaponKind.Axe && move==WeaponMove.Basic && expectedCombo<3)
                    {
                        tested++;
                        continue;
                    }
                    yield return new WaitForSeconds(.52f);
                    Assert.AreEqual(0,art.VertexCount,name+" lingering mesh");
                    tested++;
                }
            }
            Assert.AreEqual(15,tested);
        }
    }
}
#endif
