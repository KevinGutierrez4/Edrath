using System;
using System.IO;
using Edrath.Character;
using Edrath.Core;
using Edrath.Persistence;
using Edrath.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Edrath.Tests
{
    public sealed class MenuDepthEditTests
    {
        static SaveData Snapshot(string name="Álvaro")
        {
            var data=SaveData.AtRestPoint(PhaseSevenScenes.ReferenceId,"reference-entry");data.character=new CharacterIdentity{Name=name};
            data.referenceWorld=new ReferenceWorldState{sceneId=data.sceneId,completedEncounters=0};return data;
        }
        [Test]public void MissingOrUnsupportedSaveDoesNotInventAContinueCard()
        {
            Assert.That(CampaignResumeSummary.Read(new SaveLoadResult(SaveLoadStatus.NotFound),null).Available,Is.False);
            Assert.That(CampaignResumeSummary.Read(new SaveLoadResult(SaveLoadStatus.UnsupportedVersion,Snapshot()),null).Available,Is.False);
        }
        [Test]public void SummaryReadsActualNameWithoutChangingTheFileOrTimestamp()
        {
            string dir="Docs/UI/MenuDepth_20261202_01/EditFixtures/"+Guid.NewGuid().ToString("N");var store=new SaveStore(dir+"/campaign.json");store.Save(Snapshot("<b>Álvaro</b>"));
            byte[] before=File.ReadAllBytes(store.FilePath);var date=File.GetLastWriteTimeUtc(store.FilePath);
            var summary=CampaignResumeSummary.Read(store.Load(),store);
            Assert.That(summary.Available,Is.True);Assert.That(summary.Name,Is.EqualTo("<b>Álvaro</b>"));Assert.That(summary.Location,Is.EqualTo("Veldrath · Bosque Marchito"));
            Assert.That(summary.FileDate,Does.StartWith("Archivo · "));Assert.That(File.ReadAllBytes(store.FilePath),Is.EqualTo(before));Assert.That(File.GetLastWriteTimeUtc(store.FilePath),Is.EqualTo(date));
        }
        [Test]public void RecoveredCardUsesTheBackupIdentityAndItsOwnFileDate()
        {
            string dir="Docs/UI/MenuDepth_20261202_01/EditFixtures/"+Guid.NewGuid().ToString("N");var store=new SaveStore(dir+"/campaign.json");store.Save(Snapshot("Guardado anterior"));store.Save(Snapshot("Guardado reciente"));
            File.SetLastWriteTimeUtc(store.BackupPath,new DateTime(2025,3,4,12,30,0,DateTimeKind.Utc));File.WriteAllText(store.FilePath,"broken");
            byte[] main=File.ReadAllBytes(store.FilePath),backup=File.ReadAllBytes(store.BackupPath);
            var result=store.Load();Assert.That(result.Status,Is.EqualTo(SaveLoadStatus.BackupRecovered));var summary=CampaignResumeSummary.Read(result,store);
            Assert.That(summary.Name,Is.EqualTo("Guardado anterior"));Assert.That(summary.Recovered,Is.True);Assert.That(summary.FileDate,Does.Contain("2025"));
            Assert.That(File.ReadAllBytes(store.FilePath),Is.EqualTo(main));Assert.That(File.ReadAllBytes(store.BackupPath),Is.EqualTo(backup));
        }
        [TestCase(0)][TestCase(1)][TestCase(2)][TestCase(3)]
        public void CardNamesTheExistingDungeonInsteadOfExposingAnInternalSceneId(int index)
        {
            var data=Snapshot();data.canonicalVeldrath=new CanonicalVeldrathState();data.canonicalVeldrath.EnableRegionalCampaign();
            data.sceneId=index==3?PhaseSevenScenes.SanctuaryId:PhaseSevenScenes.LocalDungeonId(index);
            data.restPointId=index==3?"sanctuary-entry":PhaseSevenScenes.LocalRestId(index);data.referenceWorld.sceneId=data.sceneId;
            var summary=CampaignResumeSummary.Read(new SaveLoadResult(SaveLoadStatus.Loaded,data),null);
            Assert.That(summary.Available,Is.True);Assert.That(summary.Location,Does.Contain(VeldrathRegionalLocations.DungeonName(index)));Assert.That(summary.FileDate,Does.Contain("no disponible"));
        }
        [Test]public void DepthIsBoundedDistinctAndStopsImmediatelyForReducedMotion()
        {
            var root=new GameObject("Depth",typeof(RectTransform));
            try
            {
                var far=EdrathUiTheme.Fill(root.transform,"Painting");var depth=root.AddComponent<EdrathMenuDepth>();depth.Initialize(far);depth.Resize(new Vector2(1920,1080));
                var canopyBase=depth.CanopyRect.anchoredPosition;var groundBase=depth.GroundRect.anchoredPosition;
                depth.Step(new Vector2(900,-900),2,false);
                Assert.That(Mathf.Abs(far.anchoredPosition.x),Is.InRange(5f,6.01f));Assert.That(Mathf.Abs(depth.CanopyRect.anchoredPosition.x),Is.InRange(17f,18.01f));Assert.That(Mathf.Abs(depth.GroundRect.anchoredPosition.x),Is.InRange(27f,28.01f));
                depth.Step(Vector2.one,0,true);Assert.That(far.anchoredPosition,Is.EqualTo(Vector2.zero));Assert.That(depth.CanopyRect.anchoredPosition,Is.EqualTo(canopyBase));Assert.That(depth.GroundRect.anchoredPosition,Is.EqualTo(groundBase));
                foreach(var image in root.GetComponentsInChildren<UnityEngine.UI.RawImage>()){Assert.That(image.texture,Is.Not.Null);Assert.That(image.raycastTarget,Is.False);}
            }
            finally{Object.DestroyImmediate(root);}
        }
        [Test]public void ForegroundFilesContainAlphaAndHaveNoMipmapsOrReadableCpuCopy()
        {
            foreach(string name in new[]{"VeldrathCanopy_v001","VeldrathFerns_v001"})
            {
                var importer=(TextureImporter)AssetImporter.GetAtPath("Assets/Game/Resources/UIIdentity/"+name+".png");Assert.That(importer.DoesSourceTextureHaveAlpha(),Is.True);Assert.That(importer.mipmapEnabled,Is.False);Assert.That(importer.isReadable,Is.False);
                Assert.That(Resources.Load<Texture2D>("UIIdentity/"+name).width,Is.GreaterThan(1000));
            }
        }
        [Test]public void ArrivalIsStaggeredAndAnySkipFinishesWithoutMovingTheFinalLayout()
        {
            var root=new GameObject("Entrance",typeof(RectTransform));
            try
            {
                var title=EdrathUiTheme.Fill(root.transform,"Title");var menu=EdrathUiTheme.Fill(root.transform,"Menu");title.anchoredPosition=new Vector2(10,20);menu.anchoredPosition=new Vector2(30,40);
                var arrival=root.AddComponent<EdrathMenuArrival>();arrival.Add(title,0);arrival.Add(menu,.2f);arrival.Step(.15f,false,false);
                Assert.That(title.GetComponent<CanvasGroup>().alpha,Is.GreaterThan(menu.GetComponent<CanvasGroup>().alpha));Assert.That(arrival.Complete,Is.False);
                arrival.Step(0,false,true);Assert.That(arrival.Complete,Is.True);Assert.That(title.anchoredPosition,Is.EqualTo(new Vector2(10,20)));Assert.That(menu.anchoredPosition,Is.EqualTo(new Vector2(30,40)));
            }
            finally{Object.DestroyImmediate(root);}
        }
    }
}
