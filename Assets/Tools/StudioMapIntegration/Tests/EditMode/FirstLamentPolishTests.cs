using System;
using System.Linq;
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
    public sealed class FirstLamentPolishTests
    {
        [SetUp]public void Load()=>EditorSceneManager.OpenScene(PhaseSevenScenes.FirstLament,OpenSceneMode.Single);
        [Test]public void SevenPointPresentationRetainsBoundedOneOwnerAndReadableResponseReferences()
        {
            var finish=Object.FindAnyObjectByType<FirstLamentFinish>();Assert.That(finish.PolishRevision,Is.EqualTo(1));
            Assert.That(finish.TotemResponses.Length,Is.EqualTo(3));Assert.That(finish.GateResponses.Length,Is.EqualTo(1));Assert.That(finish.SecretResponses.Length,Is.EqualTo(1));
            Assert.That(finish.TotemResponses.Concat(finish.GateResponses).Concat(finish.SecretResponses).All(r=>r!=null&&r.GetComponent<Collider>()==null),Is.True);
            Assert.That(finish.AddedTriangles,Is.LessThan(100000));Assert.That(finish.FineBranches,Is.EqualTo(216));Assert.That(finish.GetComponentsInChildren<Collider>().Length,Is.Zero);
            Assert.That(finish.GetComponentsInChildren<Light>().Length,Is.EqualTo(3),"Reuse the existing bounce lights rather than increase their count");
        }
        [Test]public void PortalKeepsPhysicalBaseButMovesOnlyItsVisualCrownAboveTheCameraBand()
        {
            var finish=Object.FindAnyObjectByType<FirstLamentFinish>();Assert.That(finish.ReturnArchMeshes.Length,Is.EqualTo(2));
            for(int i=0;i<2;i++)
            {
                var mesh=finish.ReturnArchMeshes[i];Assert.That(mesh,Is.Not.Null);Assert.That(mesh.bounds.max.y,Is.GreaterThan(5));
                float side=i==0?-1:1;
                // The prior inclined segment crossed the camera sightline here; this model has
                // no middle vertex at2.9m and keeps the rising segment on the original jamb side.
                Assert.That(mesh.vertices.Take(12).Average(v=>v.x),Is.EqualTo(side*1.7f).Within(.01f));
                Assert.That(mesh.vertices.Skip(12).Take(12).Average(v=>v.y),Is.EqualTo(1.4f).Within(.01f));
                Assert.That(mesh.vertices.Skip(24).Take(12).Average(v=>v.x),Is.EqualTo(side*1.65f).Within(.01f));
            }
        }
        [Test]public void PavingUsesRecoverableNewCopiesAndProvidesARecessedBedAcrossTheSameUnion()
        {
            var shell=Object.FindAnyObjectByType<FirstLamentArchitecture>();
            var floors=shell.Presentation.GetComponentsInChildren<MeshFilter>().Where(f=>f.name.StartsWith("IrregularFlagstones")).ToArray();Assert.That(floors.Length,Is.EqualTo(3));
            foreach(var f in floors)
            {
                Assert.That(AssetDatabase.GetAssetPath(f.sharedMesh),Does.StartWith(FirstLamentArchitectureAuthor.PolishArt));
                Assert.That(f.sharedMesh.vertices.All(v=>Mathf.Abs(v.y-.015f)<.0001f),Is.True);
                var mat=f.GetComponent<Renderer>().sharedMaterial;Assert.That(mat.GetFloat("_BumpScale"),Is.LessThanOrEqualTo(.11f));
            }
            var bed=Object.FindObjectsByType<MeshFilter>().Single(f=>f.name=="SoftMortarBed");Assert.That(bed.sharedMesh.bounds.center.y,Is.EqualTo(.006f).Within(.0001f));
            Assert.That(bed.GetComponent<Collider>(),Is.Null);
        }
        [Test]public void ShortMechanismCuesContainSignalWithoutClippingOrAnEndClick()
        {
            var f=Object.FindAnyObjectByType<FirstLamentFinish>();var clips=new[]{f.CorrectCue,f.IncorrectCue,f.OpeningCue,f.SecretCue};
            Assert.That(clips.Distinct().Count(),Is.EqualTo(4));
            foreach(var clip in clips)
            {
                Assert.That(clip,Is.Not.Null);Assert.That(clip.channels,Is.EqualTo(1));Assert.That(clip.length,Is.LessThan(1));
                var data=new float[clip.samples];Assert.That(clip.GetData(data,0),Is.True);Assert.That(data.Max(x=>Mathf.Abs(x)),Is.InRange(.02f,.6f));
                Assert.That(Mathf.Abs(data[0])+Mathf.Abs(data[data.Length-1]),Is.LessThan(.001f));
            }
            Assert.That(f.MechanismAudio.loop,Is.False);Assert.That(f.MechanismAudio.playOnAwake,Is.False);Assert.That(f.MechanismAudio.spatialBlend,Is.EqualTo(1));
            Assert.That(f.MechanismAudio.volume,Is.LessThanOrEqualTo(.25f));Assert.That(f.Ambience.Length,Is.EqualTo(6));
        }
    }
}
