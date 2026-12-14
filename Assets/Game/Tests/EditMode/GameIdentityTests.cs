using System;
using System.IO;
using Edrath.Core;
using Edrath.Persistence;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Edrath.Tests
{
    public sealed class GameIdentityTests
    {
        [Test] public void WindowsProductUsesTheApprovedTitleRatherThanTheProjectFolder()
        {
            Assert.That(PlayerSettings.productName, Is.EqualTo("Edrath: El Último Mandato"));
            Assert.That(GameIdentity.Title, Is.EqualTo(PlayerSettings.productName));
        }

        [TestCase(RuntimePlatform.WindowsEditor)]
        [TestCase(RuntimePlatform.WindowsPlayer)]
        public void RenamingProductRetainsTheExactLegacyWindowsStorageDirectory(RuntimePlatform platform)
        {
            string company=Path.GetFullPath(Path.Combine("Temp","IdentityPaths","Company"));
            string legacy=Path.Combine(company,"EDRARH");
            Assert.That(GameIdentity.ResolvePersistentRoot(legacy,platform),Is.EqualTo(legacy));
            Assert.That(GameIdentity.ResolvePersistentRoot(Path.Combine(company,"Edrath El Último Mandato"),platform),Is.EqualTo(legacy));
            Assert.That(GameIdentity.ResolvePersistentRoot(legacy+Path.DirectorySeparatorChar,platform),Is.EqualTo(legacy));
        }

        [TestCase(RuntimePlatform.LinuxPlayer)]
        [TestCase(RuntimePlatform.OSXEditor)]
        public void NonWindowsStorageIsNotRewritten(RuntimePlatform platform)
        {
            const string path="unchanged-platform-path";
            Assert.That(GameIdentity.ResolvePersistentRoot(path,platform),Is.EqualTo(path));
        }

        [TestCase(RuntimePlatform.WindowsEditor)]
        [TestCase(RuntimePlatform.WindowsPlayer)]
        public void EmptyUnityPathUsesTheWindowsKnownFolderAndRetainsLegacyStorage(RuntimePlatform platform)
        {
            string localLow=Path.GetFullPath(Path.Combine("Temp","RedirectedProfile","LocalLow"));
            Assert.That(GameIdentity.ResolvePersistentRoot("",platform,localLow,"DefaultCompany"),Is.EqualTo(Path.Combine(localLow,"DefaultCompany","EDRARH")));
            Assert.That(Directory.Exists(localLow),Is.False,"Resolving paths never creates or migrates a save.");
        }

        [Test] public void MissingKnownFolderLookupUsesOnlyTheConventionalLocalAppDataSibling()
        {
            string parent=Path.GetFullPath(Path.Combine("Temp","IdentityKnownFolder","AppData"));
            Assert.That(GameIdentity.ResolveConventionalWindowsLocalLow(Path.Combine(parent,"Local")),Is.EqualTo(Path.Combine(parent,"LocalLow")));
            Assert.That(Directory.Exists(parent),Is.False,"The fallback only resolves a path.");
        }
        [Test] public void MissingKnownFolderLookupDoesNotGuessRelativeOrCustomRedirectedLocations()
        {
            Assert.Throws<ArgumentException>(()=>GameIdentity.ResolveConventionalWindowsLocalLow("relative/Local"));
            Assert.Throws<ArgumentException>(()=>GameIdentity.ResolveConventionalWindowsLocalLow(Path.GetFullPath("Temp/CustomData")));
        }

        [Test] public void ProductRenameReadsExistingProgressAndAppearanceWithoutRewritingTheirBytes()
        {
            string company=Path.GetFullPath(Path.Combine("Temp","IdentityCompatibility",Guid.NewGuid().ToString("N")));
            string oldRoot=Path.Combine(company,"EDRARH");
            var identity=new Edrath.Character.CharacterIdentity{Name="Anterior",HairStyle=4,Cape=1,Upper=2};
            var data=SaveData.AtRestPoint(PhaseOneScenes.PrototypeId,PhaseOneScenes.RestPointId);
            data.character=identity.Copy();data.weapons=Edrath.Weapons.WeaponSaveState.New(Edrath.Weapons.WeaponKind.Bow,23);
            string progress=Path.Combine(oldRoot,"Phase1","rest-point.json"),profile=Path.Combine(oldRoot,"Appearance","profile.json");
            new SaveStore(progress).Save(data);new SaveStore(profile).Save(data);
            var beforeProgress=File.ReadAllBytes(progress);var beforeProfile=File.ReadAllBytes(profile);
            string newRoot=GameIdentity.ResolvePersistentRoot(Path.Combine(company,"Edrath El Último Mandato"),RuntimePlatform.WindowsPlayer);
            var restoredProgress=new SaveStore(Path.Combine(newRoot,"Phase1","rest-point.json")).Load();
            var restoredProfile=new SaveStore(Path.Combine(newRoot,"Appearance","profile.json")).Load();
            Assert.That(restoredProgress.Success&&restoredProfile.Success,Is.True);
            Assert.That(JsonUtility.ToJson(restoredProgress.Data),Is.EqualTo(JsonUtility.ToJson(data)));
            Assert.That(JsonUtility.ToJson(restoredProfile.Data.character),Is.EqualTo(JsonUtility.ToJson(identity)));
            Assert.That(File.ReadAllBytes(progress),Is.EqualTo(beforeProgress));Assert.That(File.ReadAllBytes(profile),Is.EqualTo(beforeProfile));
            Assert.That(Directory.Exists(Path.Combine(company,"Edrath El Último Mandato")),Is.False,"No migration, copy or write into the renamed directory.");
        }
    }
}
