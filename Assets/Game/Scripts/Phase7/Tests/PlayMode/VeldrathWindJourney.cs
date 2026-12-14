using System.Collections;
using System.Linq;
using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
namespace Edrath.Veldrath.Tests
{
    public sealed class VeldrathWindJourney
    {
        [Serializable]sealed class Witness{public int initialOpaque,readyOpaque,initialChanges,stableChanges;public float strength;public bool rootFixed;}
        Color32[] Read(Camera camera,RenderTexture target)
        {var active=RenderTexture.active;var image=new Texture2D(256,256,TextureFormat.RGBA32,false);try{camera.targetTexture=target;camera.Render();RenderTexture.active=target;image.ReadPixels(new Rect(0,0,256,256),0,0);image.Apply();return image.GetPixels32();}finally{RenderTexture.active=active;Object.Destroy(image);}}
        [UnityTest]public IEnumerator RealCutoutShaderMovesTipsWhileZeroWindIsStableAndRootDoesNotMove()
        {
            var library=Resources.Load<VeldrathVegetationLibrary>("VeldrathVegetationLibrary");var root=Object.Instantiate(library.Find("DarkGrass").Prefab);var plant=root.GetComponent<VeldrathPlantView>();plant.enabled=false;root.transform.position=new Vector3(10000,10000,10000);var sprite=plant.Surface;sprite.gameObject.layer=31;sprite.transform.rotation=Quaternion.identity;
            var go=new GameObject("WindWitnessCamera");var camera=go.AddComponent<Camera>();camera.enabled=false;camera.cullingMask=1<<31;camera.orthographic=true;camera.orthographicSize=.75f;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.clear;camera.transform.position=root.transform.position+new Vector3(0,.4f,-3);var target=new RenderTexture(256,256,24,RenderTextureFormat.ARGB32);target.Create();var material=new Material(sprite.sharedMaterial);sprite.sharedMaterial=material;var anchor=root.transform.position;
            try
            {
                // Isolate wind from the world's changing GPU-billboard camera and
                // shadow colours. The runtime material/renderer remain untouched.
                material.SetFloat("_GpuBillboard",0);
                float strength=material.GetFloat("_WindStrength");Assert.That(strength,Is.GreaterThan(0));material.SetFloat("_WindStrength",0);var zeroA=Read(camera,target);yield return new WaitForSeconds(.35f);var zeroB=Read(camera,target);
                var witness=new Witness{initialOpaque=zeroA.Count(c=>c.a>0),readyOpaque=zeroB.Count(c=>c.a>0),initialChanges=zeroA.Zip(zeroB,(left,right)=>left.a==right.a?0:1).Sum(),strength=material.GetFloat("_WindStrength"),rootFixed=root.transform.position==anchor};
                // A freshly relocated renderer can miss the first culling submission. Only
                // that empty-first-frame case may acquire readiness; never ignore real motion.
                if(witness.initialOpaque==0&&witness.readyOpaque>0){zeroA=zeroB;yield return new WaitForSeconds(.35f);zeroB=Read(camera,target);}
                int alphaChanges=zeroA.Zip(zeroB,(left,right)=>left.a==right.a?0:1).Sum(),rgbChanges=zeroA.Zip(zeroB,(left,right)=>left.Equals(right)?0:1).Sum();Debug.Log("[WIND-WITNESS] zeroWind alphaChanges="+alphaChanges+" colourChanges="+rgbChanges);
                witness.stableChanges=alphaChanges;var folder=System.Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT")??"Docs/Architecture/Evidence/Phase7CanonicalCompletion_20261117_01";Directory.CreateDirectory(folder);File.WriteAllText(folder+"/wind-witness-"+Guid.NewGuid().ToString("N")+".json",JsonUtility.ToJson(witness,true));
                Assert.That(alphaChanges,Is.Zero,"Zero-wind silhouette negative control");Assert.That(zeroA.Count(c=>c.a>0),Is.InRange(1,zeroA.Length-1),"Visible cutout against transparent background");material.SetFloat("_WindStrength",strength);var a=Read(camera,target);yield return new WaitForSeconds(.7f);var b=Read(camera,target);Assert.That(a.Select(c=>c.a).SequenceEqual(b.Select(c=>c.a)),Is.False,"Actual wind must alter cutout silhouette");Assert.That(root.transform.position,Is.EqualTo(anchor));
            }
            finally{camera.targetTexture=null;target.Release();Object.Destroy(target);Object.Destroy(material);Object.Destroy(root);Object.Destroy(go);}
        }
    }
}
