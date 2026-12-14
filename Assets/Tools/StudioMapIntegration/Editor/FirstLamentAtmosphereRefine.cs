using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Edrath.Veldrath;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;
namespace Edrath.StudioMap.Editor
{
    public static partial class FirstLamentArchitectureAuthor
    {
        static Vector3 Bezier(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float t){float u=1-t;return u*u*u*a+3*u*u*t*b+3*u*t*t*c+t*t*t*d;}
        static void RootTube(Geo mesh,Vector3[] points,float radius)
        {
            const int sides=9;var rings=new Vector3[points.Length][];
            for(int i=0;i<points.Length;i++){float t=i/(float)(points.Length-1);var axis=(points[Mathf.Min(i+1,points.Length-1)]-points[Mathf.Max(0,i-1)]).normalized;var u=Vector3.Cross(axis,Vector3.forward).normalized;if(u.sqrMagnitude<.01f)u=Vector3.right;var v=Vector3.Cross(axis,u).normalized;rings[i]=new Vector3[sides];
                for(int k=0;k<sides;k++){float angle=k*Mathf.PI*2/sides+.12f*i,r=radius*Mathf.Pow(1-t,.7f)+.009f;r*=1+.06f*Mathf.Sin(angle*3+i*.3f);rings[i][k]=points[i]+r*(u*Mathf.Cos(angle)+v*Mathf.Sin(angle));}}
            for(int i=0;i<points.Length-1;i++)for(int k=0;k<sides;k++)mesh.Quad(rings[i][k],rings[i][(k+1)%sides],rings[i+1][(k+1)%sides],rings[i+1][k]);
        }
        static void RefineAtmosphere(AtmosphereReceipt receipt)
        {
            var scene=Open();var state=All<FirstLamentAtmosphere>(scene).Single();var mesh=new Geo();
            Vector3 Trunk(float t)=>Bezier(new Vector3(-3.15f,0,106.25f),new Vector3(-2.65f,1.8f,106.3f),new Vector3(-3.5f,3.6f,106.1f),new Vector3(-3.2f,5.6f,105.9f),t);
            RootTube(mesh,Enumerable.Range(0,26).Select(i=>Trunk(i/25f)).ToArray(),.38f);
            for(int branch=-3;branch<=3;branch++)if(branch!=0)
            {
                var a=Trunk(.46f+Mathf.Abs(branch)*.035f);var b=a+new Vector3(branch*.48f,.9f,-.18f);var c=new Vector3(-3+branch*1.05f,4.2f+Mathf.Abs(branch)*.15f,105.6f);var d=new Vector3(-3+branch*1.65f,5.25f+Mathf.Abs(branch)*.08f,105.4f);
                var points=Enumerable.Range(0,23).Select(i=>{float t=i/22f;var p=Bezier(a,b,c,d,t);p.x+=.045f*Mathf.Sin(t*13+branch)*Mathf.Sin(t*Mathf.PI);p.z+=.05f*Mathf.Sin(t*9+branch)*Mathf.Sin(t*Mathf.PI);return p;}).ToArray();RootTube(mesh,points,.13f-Mathf.Abs(branch)*.015f);
            }
            var asset=AssetDatabase.LoadAssetAtPath<Mesh>(AtmosphereArt+"/VigiaRootCrown.asset");int before=(int)asset.GetIndexCount(0)/3;var replacement=mesh.Mesh("VigiaRootCrown");EditorUtility.CopySerialized(replacement,asset);Object.DestroyImmediate(replacement);EditorUtility.SetDirty(asset);state.AuthoredTriangles+=mesh.t.Count/3-before;receipt.triangles=state.AuthoredTriangles;receipt.stoneBlocks=state.StoneBlocks;receipt.physicsPreserved=true;receipt.navigationPreserved=true;AuditAtmosphere(scene,receipt);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);VerifyAtmosphere(scene);
        }
    }
}
