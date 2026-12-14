#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
namespace Edrath.Enemies.Tests
{
    public sealed class AttackStatusSpatialReviewTests
    {
        [Serializable]public class Evidence{public bool success;public string folder;public List<string> images=new List<string>();}
        [UnityTest]public IEnumerator TwentyModelsRenderFromThreeAnglesWithoutSpritesOrBillboards()
        {
            Time.timeScale=1;var library=Resources.Load<AttackIdentityLibrary>("AttackIdentity_v001/Library");Assert.NotNull(library);
            var evidence=new Evidence{folder="Docs/VFX/AttackIdentity_20261206/SpatialReview/"+Guid.NewGuid().ToString("N")};Directory.CreateDirectory(evidence.folder);
            var root=new GameObject("3D-only effect review");root.layer=30;var camera=new GameObject("Independent review camera").AddComponent<Camera>();camera.transform.SetParent(root.transform,false);camera.enabled=false;camera.cullingMask=1<<30;camera.orthographic=true;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.025f,.035f,.045f);camera.nearClipPlane=.01f;camera.farClipPlane=30;
            var meshObject=new GameObject("True spatial model");meshObject.layer=30;meshObject.transform.SetParent(root.transform,false);var filter=meshObject.AddComponent<MeshFilter>();var renderer=meshObject.AddComponent<MeshRenderer>();var material=new Material(Resources.Load<Shader>("AttackIdentity_v001/SpatialStatus"));renderer.sharedMaterials=new[]{material,material};
            var texture=new Texture2D(640,480,TextureFormat.RGB24,false);var target=new RenderTexture(640,480,24);camera.targetTexture=target;
            var directions=new[]{new Vector3(-4,2,-4),new Vector3(4,2,-1),new Vector3(0,3,5)};
            try
            {
                for(int id=0;id<20;id++)
                {
                    var mesh=library.Models[id];filter.sharedMesh=mesh;material.SetFloat("_Pattern",id);material.SetFloat("_Clock",.75f);var center=mesh.bounds.center;camera.orthographicSize=Mathf.Max(1.5f,mesh.bounds.extents.magnitude*1.1f);camera.aspect=640f/480;
                    var fixedModelMatrix=meshObject.transform.localToWorldMatrix;
                    for(int angle=0;angle<3;angle++)
                    {
                        camera.transform.position=center+directions[angle].normalized*9;camera.transform.LookAt(center);Assert.AreEqual(fixedModelMatrix,meshObject.transform.localToWorldMatrix,"Model must not move with the camera");yield return null;var old=RenderTexture.active;camera.Render();RenderTexture.active=target;texture.ReadPixels(new Rect(0,0,640,480),0,0);texture.Apply();RenderTexture.active=old;
                        int visible=0,pink=0;for(int y=8;y<480;y+=12)for(int x=8;x<640;x+=12){var c=texture.GetPixel(x,y);if(c.r>.1f||c.g>.1f||c.b>.1f){visible++;if(c.r>.85f&&c.g<.1f&&c.b>.85f)pink++;}}
                        Assert.Greater(visible,10,"Empty spatial render "+id+" / "+angle);Assert.Less(pink,Mathf.Max(4,visible/3),"Unsupported shader");
                        string file=evidence.folder+"/Model"+id+"-Angle"+angle+".png";File.WriteAllBytes(file,texture.EncodeToPNG());evidence.images.Add(file);
                    }
                }
                Assert.IsEmpty(root.GetComponentsInChildren<SpriteRenderer>());Assert.IsEmpty(root.GetComponentsInChildren<ParticleSystem>());Assert.AreEqual(60,evidence.images.Count);evidence.success=true;File.WriteAllText(evidence.folder+"/Result.json",JsonUtility.ToJson(evidence,true));File.WriteAllText("Docs/VFX/AttackIdentity_20261206/SpatialReview/Latest.json",JsonUtility.ToJson(evidence,true));
            }
            finally{camera.targetTexture=null;Object.Destroy(root);Object.Destroy(material);Object.Destroy(texture);target.Release();Object.Destroy(target);}
        }
    }
}
#endif
