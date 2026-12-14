using Edrath.Core;
using Edrath.Exploration;
using NUnit.Framework;
using UnityEngine;

namespace Edrath.Veldrath.Tests
{
    public sealed class RegionalAtlasExteriorContracts
    {
        [Test]public void ExpandedObservationRequiresExplicitPhysicalAdapterAndNeverInventsPlacesOrVictories()
        {
            var session=new ExplorationSession();var position=new Vector2(165.5f,-8.7f);
            Assert.That(session.Observe(PhaseSevenScenes.ReferenceId,position),Is.False,"Legacy observer stays bounded");
            Assert.That(session.ObserveRegionalExterior(new Vector2(-230,-350)),Is.False,"No ocean cell");
            Assert.That(session.ObserveRegionalExterior(position),Is.True);Assert.That(session.Explored("veldrath",3,2),Is.True);
            Assert.That(session.Capture().completedDungeons.Length,Is.Zero);Assert.That(session.DiscoveredCount,Is.Zero);
            Assert.That(session.ObserveRegionalExterior(position),Is.False,"Repeat observation adds no facts");
            foreach(var site in AtlasCatalogue.Load().Region("veldrath").sites)if(site.kind==AtlasSiteKind.Dungeon||site.kind==AtlasSiteKind.City)Assert.That(session.Discovered(site.id),Is.False);
        }
    }
}
