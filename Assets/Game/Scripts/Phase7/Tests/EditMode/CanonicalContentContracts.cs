using System;
using System.Linq;
using Edrath.Character;
using Edrath.Core;
using Edrath.Inventory;
using Edrath.Persistence;
using Edrath.SceneFlow;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Edrath.Veldrath.Tests
{
    public sealed class CanonicalContentContracts
    {
        [Test]public void CampaignEditorEntryUsesBootInsteadOfTheOpenHistoricalForest()
        {
            var previous=EditorSceneManager.playModeStartScene;
            try
            {
                EditorSceneManager.playModeStartScene=null;
                Edrath.Veldrath.Editor.CanonicalContentAuthor.ConfigureCampaignEntry();
                Assert.That(AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene),Is.EqualTo(PhaseOneScenes.Boot),"Direct forest Play must enter the campaign menu through Boot.");
                var boot=EditorSceneManager.OpenPreviewScene(PhaseOneScenes.Boot);
                try{Assert.That(boot.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Bootstrap>(true)).Count(),Is.EqualTo(1),"Existing campaign service owner, no duplicate startup.");}
                finally{EditorSceneManager.ClosePreviewScene(boot);}
            }
            finally{EditorSceneManager.playModeStartScene=previous;}
        }
        [Test]public void FourAuthoredBanksKeep64NamedSpritesPointFilteringAndIntegerPivots()
        {
            foreach(string name in new[]{"ciervo","explorador","lobo","corteza"})
            {
                var art=AssetDatabase.LoadAssetAtPath<ActorDirectionalArt>("Assets/Game/Art/Phase7Canonical_v001/"+name+".asset");Assert.That(art.Complete,Is.True);
                Assert.That(art.Frames.Distinct().Count(),Is.EqualTo(64));
                for(int row=0;row<8;row++)for(int dir=0;dir<8;dir++){var s=art.Frame(row,dir);Assert.That(s.name,Is.EqualTo(name+"_pose"+row+"_dir"+dir));Assert.That(s.pixelsPerUnit,Is.EqualTo(64));Assert.That(s.pivot.x,Is.EqualTo(Mathf.Round(s.pivot.x)).Within(.001));Assert.That(s.pivot.y,Is.EqualTo(Mathf.Round(s.pivot.y)).Within(.001));Assert.That(s.texture.filterMode,Is.EqualTo(FilterMode.Point));}
            }
        }
        [Test]public void SanctuaryIsRegisteredAndOwnsExactlyOneBindingHostAndWorld()
        {
            Assert.That(EditorBuildSettings.scenes.Any(s=>s.enabled&&s.path==PhaseSevenScenes.Sanctuary),Is.True);
            var scene=EditorSceneManager.OpenPreviewScene(PhaseSevenScenes.Sanctuary);
            try
            {
                var all=scene.GetRootGameObjects();Assert.That(all.SelectMany(r=>r.GetComponentsInChildren<Edrath.Player.ProtagonistSceneBinding>(true)).Count(),Is.EqualTo(1));
                foreach(var node in all.SelectMany(r=>r.GetComponentsInChildren<Transform>(true)))Assert.That(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(node.gameObject),Is.Zero,"Missing script "+node.name);
                Assert.That(all.SelectMany(r=>r.GetComponentsInChildren<VeldrathWorldDirector>(true)).Count(),Is.EqualTo(1));
                Assert.That(all.SelectMany(r=>r.GetComponentsInChildren<Edrath.Phase6.InventoryDemoHost>(true)).Count(),Is.EqualTo(1));
                Assert.That(all.SelectMany(r=>r.GetComponentsInChildren<Unity.AI.Navigation.NavMeshSurface>(true)).Single().navMeshData,Is.Not.Null);
            }
            finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
        [Test]public void DecorativePillarsDoNotCopyTheInteractiveSealSignal()
        {
            var scene=EditorSceneManager.OpenPreviewScene(PhaseSevenScenes.Sanctuary);
            try
            {
                var pillars=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).Where(t=>t.name=="AncientSapPillar").ToArray();Assert.That(pillars.Length,Is.EqualTo(6));
                var stone=Resources.Load<CanonicalVeldrathContent>("F7CanonicalContent").Stone;
                foreach(var pillar in pillars)foreach(var renderer in pillar.GetComponentsInChildren<MeshRenderer>(true))
                    if(renderer.name.StartsWith("SapSeal"))Assert.That(renderer.enabled,Is.False,"Decorative glyphs must not look like usable seals.");
                    else if(renderer.name=="CarvedRootPillar")Assert.That(renderer.sharedMaterial,Is.SameAs(stone));
            }
            finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
        [Test]public void CoreFlagCannotBeSavedWithoutItsInventoryTransaction()
        {
            string folder=System.IO.Path.GetFullPath(System.IO.Path.Combine(Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT")??".phase-evidence/PlayerMaster_20261212/IsolatedContracts","CanonicalContractSaves",Guid.NewGuid().ToString("N")));System.IO.Directory.CreateDirectory(folder);
            var state=SaveData.AtRestPoint(PhaseSevenScenes.SanctuaryId,"sanctuary-threshold");state.canonicalVeldrath=new CanonicalVeldrathState{sanctuaryCleared=3,totemMask=7,coreClaimed=true};
            Assert.Throws<System.IO.InvalidDataException>(()=>new SaveStore(folder+"/campaign.json").Save(state));
            state.inventory=new InventorySaveState{items=new[]{new ItemStack("quest.nucleus_sap",1)},claimedRewards=new[]{CanonicalVeldrathDirector.CoreReward}};
            Assert.DoesNotThrow(()=>new SaveStore(folder+"/campaign.json").Save(state));state.canonicalVeldrath.sanctuaryCleared=2;Assert.Throws<System.IO.InvalidDataException>(()=>new SaveStore(folder+"/bad.json").Save(state));
        }
        [Test]public void CanonicalContentHasProvenanceAndProtectedQuestReward()
        {
            var c=Resources.Load<CanonicalVeldrathContent>("F7CanonicalContent");Assert.DoesNotThrow(c.Validate);Assert.That(c.Deer.DisplayName,Is.EqualTo("Ciervo de las Mil Raíces"));Assert.That(c.Deer.Id,Is.Not.EqualTo("custodio"));
            Assert.That(ItemCatalogue.Get("quest.nucleus_sap").Protected,Is.True);Assert.That(ItemCatalogue.Get("quest.nucleus_sap").Stack,Is.EqualTo(1));
            Assert.That(Resources.Load<Sprite>("InventoryIconsR2/quest.nucleus_sap"),Is.Not.Null,"Real inventory icon");
            var state=new CanonicalVeldrathState();Assert.That(state.PreviousDungeonsCompleted,Is.Zero);Assert.That(state.NivoriaUnlocked,Is.False);
        }
        [Test]public void SanctuaryCheckpointNeedsItsOwnFactsAndKnownRestPoint()
        {
            var s=SaveData.AtRestPoint(PhaseSevenScenes.SanctuaryId,"sanctuary-entry");s.referenceWorld=new ReferenceWorldState{sceneId=s.sceneId};Assert.That(Bootstrap.IsWorldSnapshot(s),Is.False);s.canonicalVeldrath=new CanonicalVeldrathState();Assert.That(Bootstrap.IsWorldSnapshot(s),Is.True);s.restPointId="invented";Assert.That(Bootstrap.IsWorldSnapshot(s),Is.False);
        }
    }
}
