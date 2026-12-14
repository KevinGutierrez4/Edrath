using System;
using System.IO;
using System.Linq;
using Edrath.Core;
using Edrath.Exploration;
using Edrath.Persistence;
using NUnit.Framework;
using UnityEngine;
namespace Edrath.Atlas.Tests
{
    public sealed class AtlasDataTests
    {
        [Test]public void AtlasModuleBoundsKeepTheWholeConnectedSettlementBeyondTheNominalCell()
        {
            var texture=Resources.Load<Texture2D>("AtlasModulesG2");var bounds=Edrath.Atlas.AtlasModuleBatch.IllustrationBounds(texture);Assert.That(bounds.Length,Is.EqualTo(24));Assert.That(bounds[0].xMax,Is.GreaterThan(1f/6+.003f),"Positive control: tower crosses the nominal crop");Assert.That(bounds[0].xMax,Is.LessThan(.195f),"Do not merge the alpha-separated neighbouring village");foreach(var b in bounds){Assert.That(b.width*b.height,Is.GreaterThan(.001f));Assert.That(b.xMin>=0&&b.yMin>=0&&b.xMax<=1&&b.yMax<=1,Is.True);}
            var catalogue=AtlasCatalogue.Load();Assert.That(catalogue.Site("veldrath.proposal.settlement.1").name,Is.EqualTo("Asentamiento"));Assert.That(catalogue.Site("veldrath.proposal.settlement.2").name,Is.EqualTo("Ciudad"));
        }
        [Test]public void SiteAccessDistinguishesPrincipalPrerequisitesFromAnAvailableRegion()
        {var s=new ExplorationSession();Assert.That(s.SiteAvailable("veldrath.dungeon.1"),Is.True);Assert.That(s.SiteAvailable("veldrath.dungeon.4"),Is.False);Assert.That(s.SiteAvailable("nivoria.dungeon.1"),Is.False);for(int d=1;d<=3;d++)s.RecordDungeonCompletion("veldrath.dungeon."+d,false);Assert.That(s.SiteAvailable("veldrath.dungeon.4"),Is.True);}
        [Test]public void ApprovedCatalogueHasFourDistinctRegionsSixteenCanonicalDungeonsAndEightUnnamedSettlements()
        {
            var c=AtlasCatalogue.Load();c.Validate();Assert.That(c.regions.SelectMany(r=>r.sites).Count(s=>s.kind==AtlasSiteKind.Dungeon),Is.EqualTo(16));Assert.That(c.regions.SelectMany(r=>r.sites).Count(s=>s.kind==AtlasSiteKind.City),Is.EqualTo(8));
            Assert.That(c.regions[0].sites[0].name,Is.EqualTo("Raíces del Primer Lamento"));Assert.That(c.regions[3].sites[3].name,Is.EqualTo("Corazón de la Caldera"));Assert.That(c.regions.Select(r=>r.worldCentre).Distinct().Count(),Is.EqualTo(4));
        }
        [Test]public void ReadingCatalogueOrConsultingLockedRegionDoesNotDiscoverOrUnlockAnything()
        {var s=new ExplorationSession();var c=AtlasCatalogue.Load();foreach(var region in c.regions){Assert.That(s.Visited(region.id),Is.False);foreach(var site in region.sites)Assert.That(s.Discovered(site.id),Is.False);}Assert.That(s.Available("veldrath"),Is.True);Assert.That(s.Available("nivoria"),Is.False);Assert.That(s.Available("typo"),Is.False);}
        [Test]public void ReferenceDiscoveryRequiresActualSceneFinitePositionAndProximity()
        {
            var s=new ExplorationSession();Assert.That(s.Observe("phase6-inventory-demo",new Vector2(0,-4)),Is.False);Assert.That(s.Observe(PhaseSevenScenes.ReferenceId,new Vector2(float.NaN,1)),Is.False);Assert.That(s.Observe(PhaseSevenScenes.ReferenceId,new Vector2(700,0)),Is.False);
            Assert.That(s.Observe(PhaseSevenScenes.ReferenceId,new Vector2(0,-4)),Is.True);Assert.That(s.Discovered("veldrath.reference.rest.entry"),Is.True);Assert.That(s.Discovered("veldrath.dungeon.1"),Is.False);int count=s.DiscoveredCount;Assert.That(s.Observe(PhaseSevenScenes.ReferenceId,new Vector2(0,-4)),Is.False);Assert.That(s.DiscoveredCount,Is.EqualTo(count));
        }
        [Test]public void AllFourPrincipalDungeonsRequireThreePredecessorsAndCoreControlsNextRegion()
        {
            var s=new ExplorationSession();var c=AtlasCatalogue.Load();for(int i=0;i<4;i++){var r=c.regions[i];Assert.That(s.Available(r.id),Is.True);Assert.That(s.RecordDungeonCompletion(r.sites[3].id,true),Is.False);for(int d=0;d<3;d++){Assert.That(s.RecordDungeonCompletion(r.sites[d].id,true),Is.False);Assert.That(s.RecordDungeonCompletion(r.sites[d].id,false),Is.True);}Assert.That(s.RecordDungeonCompletion(r.sites[3].id,false),Is.True);if(i<3)Assert.That(s.Available(c.regions[i+1].id),Is.False);Assert.That(s.RecordDungeonCompletion(r.sites[3].id,true),Is.True);s.Capture().Validate();}Assert.That(s.Capture().completedDungeons.Length,Is.EqualTo(16));
        }
        [Test]public void LockedRegionsCannotReceiveDungeonCompletionsAndSnapshotsAreDetached()
        {var s=new ExplorationSession();Assert.That(s.RecordDungeonCompletion("nivoria.dungeon.1",false),Is.False);s.Observe(PhaseSevenScenes.ReferenceId,new Vector2(0,-4));var copy=s.Capture();copy.discoveredSites[0]="corrupted";Assert.That(s.Discovered("veldrath.reference.rest.entry"),Is.True);Assert.That(s.RecordDungeonCompletion("veldrath.proposal.settlement.1",false),Is.False);}
        [Test]public void InvalidDuplicateUnknownAndPrematureProgressFactsAreRejected()
        {
            Assert.Throws<ArgumentException>(()=>new ExplorationSaveState{discoveredSites=new[]{"invented"}}.Validate());Assert.Throws<ArgumentException>(()=>new ExplorationSaveState{visitedRegions=new[]{"veldrath","veldrath"}}.Validate());Assert.Throws<ArgumentException>(()=>new ExplorationSaveState{regionalCores=new[]{"veldrath.core"}}.Validate());Assert.Throws<ArgumentException>(()=>new ExplorationSaveState{completedDungeons=new[]{"veldrath.dungeon.4"}}.Validate());Assert.Throws<ArgumentException>(()=>new ExplorationSaveState{completedDungeons=new[]{"nivoria.dungeon.1"}}.Validate());
        }
        [Test]public void ExistingAtomicSaveRoundTripsOptionalExplorationAndLegacySaveRemainsReadable()
        {
            string folder=Path.GetFullPath("Temp/AtlasSaveTests/"+Guid.NewGuid().ToString("N"));var store=new SaveStore(Path.Combine(folder,"save.json"));var save=SaveData.AtRestPoint(PhaseSevenScenes.ReferenceId,"rest.entry");store.Save(save);Assert.That(store.Load().Success,Is.True);Assert.That(store.Load().Data.exploration,Is.Null);
            var session=new ExplorationSession();session.Observe(PhaseSevenScenes.ReferenceId,new Vector2(0,-4));save.exploration=session.Capture();store.Save(save);var loaded=store.Load();Assert.That(loaded.Success,Is.True);var resumed=new ExplorationSession();resumed.Restore(loaded.Data.exploration);Assert.That(resumed.Discovered("veldrath.reference.rest.entry"),Is.True);Assert.That(File.Exists(store.BackupPath),Is.True);
            save.exploration.version=99;Assert.Throws<ArgumentException>(()=>store.Save(save));Assert.That(store.Load().Success,Is.True);
        }
        [Test]public void ReferenceCalibrationKeepsF7AsSmallInsetWithoutInventingContinentalScale()
        {var a=AtlasCatalogue.ReferenceToUV(new Vector2(-48,-12));var b=AtlasCatalogue.ReferenceToUV(new Vector2(48,100));Assert.That(b.x-a.x,Is.EqualTo(.1f).Within(.0001f));Assert.That(b.y-a.y,Is.EqualTo(.1f).Within(.0001f));Assert.That(AtlasCatalogue.InReference(new Vector2(49,100)),Is.False);}
    }
}
