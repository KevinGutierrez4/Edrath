using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;
namespace Edrath.Veldrath.Tests
{
    public sealed partial class VeldrathDungeonAuditJourney
    {
        [Serializable]sealed class PolishRow{public int dungeon,props,solids,storyProps,totems,enlarged;public string scope="Same actor/camera, reversible production dressing toggled only; frozen game clock for photographs. Original camera and shaders retained. Other poses/areas and physical routes tested separately.";public List<PolishView> views=new List<PolishView>();}
        [Serializable]sealed class PolishView{public Vector3 actor;public string name;public float yaw;}
        IEnumerator InspectProductionDressing(int index,DungeonCompositionPresentation owner)
        {
            var content=owner.PolishContent;Assert.That(content,Is.Not.Null,"Cumulative interior loads its production dressing resource");
            yield return Wait(()=>content.Bound,"Dressing bound to existing quest/mechanism owners");
            Assert.That(content.Dungeon,Is.EqualTo(index+1));Assert.That(content.AuthoredProps,Is.GreaterThan(5));Assert.That(content.ReplacedStoryProps,Is.GreaterThan(0));
            Assert.That(content.ImprovedTotems,Is.EqualTo(index==1?6:3));
            Assert.That(content.GetComponentsInChildren<Camera>(),Is.Empty);Assert.That(content.GetComponentsInChildren<Light>().All(l=>l.shadows==LightShadows.None&&l.range<=11),Is.True);
            foreach(var swap in content.Surfaces){Assert.That(swap.Original,Is.Not.Null);Assert.That(swap.Replacement.GetFloat("_Smoothness"),Is.LessThanOrEqualTo(.18f));Assert.That(swap.Original,Is.Not.SameAs(swap.Replacement));}
            foreach(var r in content.GetComponentsInChildren<MeshRenderer>())Assert.That(r.sharedMaterials.All(m=>m!=null&&m.shader!=null&&m.shader.isSupported),Is.True,r.name);
            foreach(var box in content.GetComponentsInChildren<BoxCollider>())Assert.That(box.GetComponents<NavMeshObstacle>().Length,Is.EqualTo(1),box.name);
            var result=new PolishRow{dungeon=index+1,props=content.AuthoredProps,solids=content.SolidProps,storyProps=content.ReplacedStoryProps,totems=content.ImprovedTotems,enlarged=content.EnlargedProps};
            Vector3[] points=index==0?new[]{new Vector3(0,0,29),new Vector3(0,0,59),new Vector3(0,0,94)}:index==1?GroveGroundLayout.Rooms:index==2?new[]{new Vector3(0,0,31),new Vector3(0,0,60),new Vector3(0,0,88),BlackPollenLayout.ArenaCenter}:new[]{new Vector3(0,0,13),new Vector3(0,0,36),new Vector3(0,0,64)};
            var volumes=Object.FindObjectsByType<PollenExposureVolume>().Where(v=>v.enabled).ToArray();foreach(var v in volumes)v.enabled=false;
            try
            {
                for(int i=0;i<points.Length;i++)
                {
                    Assert.That(NavMesh.SamplePosition(points[i],out var hit,1,NavMesh.AllAreas),Is.True);Relocate(hit.position);yield return null;
                    Time.timeScale=0;string name="D"+(index+1)+"-zone-"+(i+1);float yaw=i==1?35:0;
                    content.gameObject.SetActive(false);yield return Shot(name+"-before",yaw,26);
                    content.gameObject.SetActive(true);yield return Shot(name+"-after",yaw,26);Time.timeScale=1;
                    result.views.Add(new PolishView{name=name,actor=world.Host.Actor.transform.position,yaw=yaw});
                }
            }
            finally{Time.timeScale=1;if(content!=null)content.gameObject.SetActive(true);foreach(var v in volumes)if(v!=null)v.enabled=true;}
            // These material/shape changes must neither alter the canonical facts nor revive the old marker tubes.
            CheckPillars(true);Assert.That(world.Canonical.Facts.PreviousDungeonsCompleted,Is.Zero);Assert.That(world.Canonical.Facts.coreClaimed,Is.False);
            File.WriteAllText(folder+"/Polish.json",JsonUtility.ToJson(result,true));
        }
    }
}
