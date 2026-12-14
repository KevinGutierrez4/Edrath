using System;
using System.Linq;
using System.Collections.Generic;
using Edrath.Core;
using Edrath.Veldrath;
using Edrath.StudioMap.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;
namespace Edrath.StudioMap.Tests
{
    public sealed class FirstLamentFinishTests
    {
        [SetUp] public void Load()=>EditorSceneManager.OpenScene(PhaseSevenScenes.FirstLament,OpenSceneMode.Single);
        [Test] public void FineFinishPreservesOnePhysicsOwnerAndBoundsItsCost()
        {
            var finish=Object.FindAnyObjectByType<FirstLamentFinish>();Assert.That(finish,Is.Not.Null);Assert.That(finish.GetComponentsInChildren<Collider>(true).Length,Is.Zero);
            Assert.That(finish.FineBranches,Is.EqualTo(216));Assert.That(finish.Ferns,Is.EqualTo(16));Assert.That(finish.RubblePieces,Is.GreaterThan(30));
            int triangles=finish.GetComponentsInChildren<MeshFilter>().Sum(f=>(int)f.sharedMesh.GetIndexCount(0)/3);Assert.That(triangles,Is.EqualTo(finish.AddedTriangles));Assert.That(triangles,Is.InRange(50000,100000));
            foreach(string zone in new[]{"Entry","Mural","Sap","Guardian"})Assert.That(finish.transform.Find(zone+"Finish"),Is.Not.Null);
        }
        [Test] public void FineRootsHaveSharedClosedRingEdgesAndFiniteBounds()
        {
            var roots=Object.FindAnyObjectByType<FirstLamentFinish>().GetComponentsInChildren<MeshFilter>().Where(f=>f.name.EndsWith("RootFiligree")).ToArray();Assert.That(roots.Length,Is.EqualTo(4));
            foreach(var f in roots)
            {
                var mesh=f.sharedMesh;var vertices=mesh.vertices;var ids=new Dictionary<Vector3,int>();foreach(var v in vertices){Assert.That(float.IsNaN(v.x)||float.IsNaN(v.y)||float.IsNaN(v.z),Is.False);if(!ids.ContainsKey(v))ids[v]=ids.Count;}
                var edges=new Dictionary<(int,int),int>();var triangles=mesh.triangles;
                for(int i=0;i<triangles.Length;i+=3)for(int e=0;e<3;e++){int a=ids[vertices[triangles[i+e]]],b=ids[vertices[triangles[i+(e+1)%3]]];Assert.That(a,Is.Not.EqualTo(b));var key=(Math.Min(a,b),Math.Max(a,b));if(!edges.ContainsKey(key))edges[key]=0;edges[key]++;}
                Assert.That(edges.Count(p=>p.Value!=2),Is.Zero,"Closed rings/caps without cracks: "+f.name);Assert.That(mesh.bounds.size.z,Is.LessThan(38));
            }
        }
        [Test] public void AmbienceHasOneSharedMonoLoopPerRoleAndSafeSceneLocalVolumes()
        {
            var finish=Object.FindAnyObjectByType<FirstLamentFinish>();Assert.That(finish.Ambience.Length,Is.EqualTo(6));Assert.That(finish.BaseVolumes.Length,Is.EqualTo(6));
            var clips=finish.Ambience.Select(a=>a.clip).Distinct().ToArray();Assert.That(clips.Length,Is.EqualTo(4));
            foreach(var clip in clips){Assert.That(clip.channels,Is.EqualTo(1));Assert.That(clip.frequency,Is.EqualTo(22050));Assert.That(clip.length,Is.InRange(11.9f,12.1f));var importer=(AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(clip));Assert.That(importer.defaultSampleSettings.loadType,Is.EqualTo(AudioClipLoadType.CompressedInMemory));Assert.That(importer.defaultSampleSettings.preloadAudioData,Is.True);}
            foreach(var a in finish.Ambience){Assert.That(a.loop,Is.True);Assert.That(a.playOnAwake,Is.False);Assert.That(a.dopplerLevel,Is.Zero);Assert.That(a.volume,Is.InRange(.01f,.13f));Assert.That(a.priority,Is.EqualTo(220));}
        }
        [Test] public void NewStoneCopiesKeepSourcesAndTopologyRecoverable()
        {
            var group=Object.FindAnyObjectByType<FirstLamentArchitecture>().Presentation.transform.Find("ApprovedConceptPresentation");
            for(int i=0;i<4;i++)foreach(var prefix in new[]{"StoneRoomChunk","UpperRoomChunk"})
            {var mesh=group.Find(prefix+i).GetComponent<MeshFilter>().sharedMesh;Assert.That(AssetDatabase.GetAssetPath(mesh),Does.StartWith(FirstLamentArchitectureAuthor.FinishArt));var original=AssetDatabase.LoadAssetAtPath<Mesh>(FirstLamentArchitectureAuthor.TargetArt+"/"+prefix+i+".asset");Assert.That(original,Is.Not.Null);Assert.That(mesh.GetIndexCount(0),Is.EqualTo(original.GetIndexCount(0)));}
        }
    }
}
