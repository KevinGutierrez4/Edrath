using System;
using System.IO;
using Edrath.Persistence;
using NUnit.Framework;
using UnityEngine;
namespace Edrath.Veldrath.Tests
{
    public sealed class VeldrathPersistenceTests
    {
        string Fresh()=>Path.GetFullPath((Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT")??Path.GetTempPath())+"/Phase7/TestSaves/"+Guid.NewGuid().ToString("N")+"/save.json");
        [Test]public void LegacySaveRemainsValidWithoutWorldEnvelope()
        {
            string file=Fresh();Directory.CreateDirectory(Path.GetDirectoryName(file));File.WriteAllText(file,"{\"schemaVersion\":1,\"sceneId\":\"PrototypeRoom\",\"restPointId\":\"room\"}");var result=new SaveStore(file).Load();Assert.That(result.Success,Is.True,result.Detail);Assert.That(result.Data.referenceWorld,Is.Null);
        }
        [Test]public void WorldEnvelopeRoundTripsAndRejectsWrongSceneAndInvalidCounts()
        {
            var store=new SaveStore(Fresh());var data=SaveData.AtRestPoint("reference","entry");data.referenceWorld=new ReferenceWorldState{sceneId="reference",completedEncounters=2};store.Save(data);Assert.That(store.Load().Data.referenceWorld.completedEncounters,Is.EqualTo(2));
            data.referenceWorld.sceneId="other";Assert.Throws<InvalidDataException>(()=>store.Save(data));data.referenceWorld.sceneId="reference";data.referenceWorld.completedEncounters=-1;Assert.Throws<ArgumentException>(()=>store.Save(data));Assert.That(store.Load().Data.referenceWorld.completedEncounters,Is.EqualTo(2));
        }
        [Test]public void FutureWorldVersionIsPreservedAsUnsupportedAndRefusesOverwrite()
        {
            string file=Fresh();Directory.CreateDirectory(Path.GetDirectoryName(file));string bytes="{\"schemaVersion\":1,\"sceneId\":\"reference\",\"restPointId\":\"entry\",\"referenceWorldStates\":[{\"version\":999,\"sceneId\":\"reference\",\"completedEncounters\":1}]}";File.WriteAllText(file,bytes);var store=new SaveStore(file);Assert.That(store.Load().Status,Is.EqualTo(SaveLoadStatus.UnsupportedVersion));Assert.Throws<InvalidDataException>(()=>store.Save(SaveData.AtRestPoint("reference","entry")));Assert.That(File.ReadAllText(file),Is.EqualTo(bytes));
        }
        [Test]public void MalformedWorldEnvelopeReturnsInvalidInsteadOfEscapingLoad()
        {
            string file=Fresh();Directory.CreateDirectory(Path.GetDirectoryName(file));File.WriteAllText(file,"{\"schemaVersion\":1,\"sceneId\":\"reference\",\"restPointId\":\"entry\",\"referenceWorldStates\":[{\"version\":1,\"sceneId\":\"other\",\"completedEncounters\":1}]}");var result=new SaveStore(file).Load();Assert.That(result.Status,Is.EqualTo(SaveLoadStatus.Invalid));Assert.That(result.Detail,Does.Contain("another scene"));
        }
    }
}
