using System;
using System.Collections;
using System.IO;
using Edrath.Phase6;
using NUnit.Framework;
using UnityEngine;
namespace Edrath.Veldrath.Tests
{
    static class VeldrathTestWorld
    {
        public static void IsolateSave(){InventoryDemoHost.PersistenceRootOverride=Path.GetFullPath("Docs/Phase7/TestSaves/"+Guid.NewGuid().ToString("N"));}
        public static IEnumerator Ready()
        {
            float until=Time.realtimeSinceStartup+20;
            VeldrathWorldDirector world;
            while((world=UnityEngine.Object.FindAnyObjectByType<VeldrathWorldDirector>())==null||!world.Ready){Assert.That(Time.realtimeSinceStartup,Is.LessThan(until),"World readiness");yield return null;}
            world.AutomaticEncounters=false;
        }
    }
}
