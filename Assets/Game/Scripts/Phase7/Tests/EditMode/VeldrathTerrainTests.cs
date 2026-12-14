using NUnit.Framework;
using UnityEditor;
using UnityEngine;
namespace Edrath.Veldrath.Tests
{
    public sealed class VeldrathTerrainTests
    {
        [Test]public void TerrainIsRealVariedAndUsesFourLayers()
        {
            var component=AssetDatabase.LoadAssetAtPath<MonoScript>("Assets/Game/Scripts/Phase7/Runtime/VeldrathGround.cs");Assert.That(component,Is.Not.Null);Assert.That(component.GetClass(),Is.EqualTo(typeof(VeldrathGround)),"Stable scene component script identity");
            var d=AssetDatabase.LoadAssetAtPath<TerrainData>("Assets/Game/Data/Phase7Veldrath/VeldrathTerrain.asset");Assert.That(d,Is.Not.Null);Assert.That(d.heightmapResolution,Is.EqualTo(257));Assert.That(d.size,Is.EqualTo(new Vector3(96,12,112)));Assert.That(d.terrainLayers.Length,Is.EqualTo(4));
            float min=99,max=-99;foreach(float h in d.GetHeights(0,0,257,257)){min=Mathf.Min(min,h);max=Mathf.Max(max,h);}Assert.That((max-min)*12,Is.GreaterThan(4),"A green plane is not terrain");
            foreach(var layer in d.terrainLayers){Assert.That(layer.diffuseTexture,Is.Not.Null);Assert.That(layer.diffuseTexture.filterMode,Is.EqualTo(FilterMode.Point));}
        }
        [Test]public void RoutesKeepTheirFullBodyWidthBelowTwentyFiveDegrees()
        {
            var d=AssetDatabase.LoadAssetAtPath<TerrainData>("Assets/Game/Data/Phase7Veldrath/VeldrathTerrain.asset");Assert.That(d,Is.Not.Null);
            foreach(var route in VeldrathLayout.Routes)for(int i=1;i<route.Length;i++)
            {var delta=route[i]-route[i-1];var normal=new Vector2(-delta.y,delta.x).normalized;int steps=Mathf.CeilToInt(delta.magnitude/.4f);for(int j=0;j<=steps;j++)for(int side=-1;side<=1;side++){var p=Vector2.Lerp(route[i-1],route[i],j/(float)steps)+normal*side*1.2f;Assert.That(d.GetSteepness((p.x+48)/96,(p.y+12)/112),Is.LessThanOrEqualTo(25),p.ToString());}}
        }
        [Test]public void PathsArePaintedAndGroundLayersHaveSpatialVariation()
        {
            var d=AssetDatabase.LoadAssetAtPath<TerrainData>("Assets/Game/Data/Phase7Veldrath/VeldrathTerrain.asset");Assert.That(d,Is.Not.Null);var alpha=d.GetAlphamaps(0,0,256,256);var totals=new float[4];
            for(int z=0;z<256;z++)for(int x=0;x<256;x++){float sum=0;for(int l=0;l<4;l++){sum+=alpha[z,x,l];totals[l]+=alpha[z,x,l];}Assert.That(sum,Is.EqualTo(1).Within(.005f));}
            for(int l=0;l<4;l++)Assert.That(totals[l],Is.GreaterThan(20),"Unused terrain layer "+l);
            foreach(var p in VeldrathLayout.Main){int x=Mathf.RoundToInt((p.x+48)/96*255),z=Mathf.RoundToInt((p.y+12)/112*255);Assert.That(alpha[z,x,1],Is.GreaterThan(.8f));}
        }
    }
}
