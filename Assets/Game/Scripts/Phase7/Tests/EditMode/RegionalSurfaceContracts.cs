using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Edrath.Exploration;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Edrath.Veldrath.Tests
{
    public sealed class RegionalSurfaceContracts
    {
        const string Folder="Assets/Game/Data/Phase9Veldrath/ExteriorSurface_v002";
        [Test]public void ExtendedGridPreservesApprovedSitesAndRejectsWaterAndInvalidSamples()
        {
            var grid=AssetDatabase.LoadAssetAtPath<VeldrathRegionalTerrainGrid>(Folder+"/RegionalTerrainGrid.asset");Assert.That(grid,Is.Not.Null);grid.Validate();
            foreach(var site in AtlasCatalogue.Load().Region("veldrath").sites.Where(s=>s.kind==AtlasSiteKind.Dungeon||s.kind==AtlasSiteKind.City))
            {
                var p=new Vector2((site.uv.x-.24f)*960,44+(site.uv.y-.36f)*1120);
                Assert.That(grid.TrySample(p,out float y),Is.True,site.id);Assert.That(float.IsFinite(y),Is.True);
                Assert.That(Vector2.Distance(AtlasCatalogue.ReferenceToUV(p),site.uv),Is.LessThan(.00001f));
            }
            Assert.That(grid.TrySample(new Vector2(float.NaN,0),out _),Is.False);Assert.That(grid.TrySample(new Vector2(-230,-350),out _),Is.False);Assert.That(grid.TrySample(Vector2.one*9000,out _),Is.False);
        }
        [Test]public void NewFloorGeometryHasTrueCentralHoleAndOriginalTerrainAndNavigationBytesStayIntact()
        {
            foreach(string file in new[]{"VeldrathTerrain.asset","VeldrathNavigation.asset"})
            {
                var path="Assets/Game/Data/Phase7Veldrath/"+file;var backup=".phase-backups/Phase9RegionalSurface_20261120_01/"+path;
                Assert.That(File.Exists(backup),Is.True);using(var hash=SHA256.Create())Assert.That(hash.ComputeHash(File.ReadAllBytes(path)),Is.EqualTo(hash.ComputeHash(File.ReadAllBytes(backup))),file);
            }
            int triangles=0;
            foreach(var guid in AssetDatabase.FindAssets("t:Mesh",new[]{Folder+"/Chunks"}))
            {
                var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(AssetDatabase.GUIDToAssetPath(guid));var vertices=mesh.vertices;var indices=mesh.GetTriangles(0);
                Assert.That(vertices.Length,Is.LessThan(65535));
                for(int i=0;i<indices.Length;i+=3)
                {
                    var p=(vertices[indices[i]]+vertices[indices[i+1]]+vertices[indices[i+2]])/3;
                    Assert.That(p.x>-48&&p.x<48&&p.z>-12&&p.z<100,Is.False,"No duplicate floor inside original terrain");triangles++;
                }
            }
            Assert.That(triangles,Is.GreaterThan(10000));
        }
    }
}
