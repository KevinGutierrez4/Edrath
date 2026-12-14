using System;
using System.IO;
using UnityEditor;
using UnityEngine;
namespace Edrath.Enemies.Editor
{
    // Import-time rigid alignment only: no remesh, rebake, collider or gameplay movement changes.
    public static class NivoriaBridgePoseAuthor
    {
        [Serializable]class Report{public bool success;public int samples;public float slopeX,slopeZ,deckHeight;public Vector3 normal;public string note;}
        public static void Fit()
        {
            const string path="Assets/Game/Resources/Nivoria/Entrances/Models/Bridge.prefab",doc="Docs/Phase10/EntrancesImplementation_20261207/";
            if(File.Exists(doc+"BridgeFitResult.json"))throw new IOException("Preserve previous fitting evidence");File.Copy(path,doc+"Stage/Bridge-before-deck-fit.prefab",false);
            var root=PrefabUtility.LoadPrefabContents(path);
            try
            {
                var filter=root.GetComponentInChildren<MeshFilter>();var mesh=filter.sharedMesh;var v=mesh.vertices;var normals=mesh.normals;var triangles=mesh.triangles;var matrix=root.transform.worldToLocalMatrix*filter.transform.localToWorldMatrix;
                var a=new double[3,4];int count=0;
                for(int i=0;i<triangles.Length;i+=3)
                {
                    int i0=triangles[i],i1=triangles[i+1],i2=triangles[i+2];var p0=matrix.MultiplyPoint3x4(v[i0]);var p1=matrix.MultiplyPoint3x4(v[i1]);var p2=matrix.MultiplyPoint3x4(v[i2]);var p=(p0+p1+p2)/3;var normal=matrix.MultiplyVector(normals[i0]+normals[i1]+normals[i2]).normalized;
                    if(Mathf.Abs(p.x)>1||Mathf.Abs(p.z)>3.5f||p.y<-.5f||p.y>1.3f||normal.y<.7f)continue;
                    double weight=Vector3.Cross(p1-p0,p2-p0).magnitude*.5;double[] row={p.x,p.z,1};for(int r=0;r<3;r++){for(int c=0;c<3;c++)a[r,c]+=weight*row[r]*row[c];a[r,3]+=weight*row[r]*p.y;}count++;
                }
                if(count<100)throw new IOException("Insufficient real deck samples");
                for(int pivot=0;pivot<3;pivot++){int best=pivot;for(int r=pivot+1;r<3;r++)if(Math.Abs(a[r,pivot])>Math.Abs(a[best,pivot]))best=r;for(int c=0;c<4;c++){double tmp=a[pivot,c];a[pivot,c]=a[best,c];a[best,c]=tmp;}double d=a[pivot,pivot];if(Math.Abs(d)<1e-9)throw new IOException("Singular deck plane");for(int c=pivot;c<4;c++)a[pivot,c]/=d;for(int r=0;r<3;r++)if(r!=pivot){double k=a[r,pivot];for(int c=pivot;c<4;c++)a[r,c]-=k*a[pivot,c];}}
                float sx=(float)a[0,3],sz=(float)a[1,3],height=(float)a[2,3];var n=new Vector3(-sx,1,-sz).normalized;if(n.y<.9f||Mathf.Abs(height)>1.3f)throw new IOException("Unexpected bridge pose; inspect manually");
                var model=root.transform.Find("Model");if(model==null)throw new IOException("Imported model child required");var alignment=new GameObject("DeckAlignment");alignment.transform.SetParent(root.transform,false);model.SetParent(alignment.transform,false);var rotation=Quaternion.FromToRotation(n,Vector3.up);alignment.transform.localRotation=rotation;alignment.transform.localPosition=-(rotation*new Vector3(0,height,0));
                PrefabUtility.SaveAsPrefabAsset(root,path);var report=new Report{success=true,samples=count,slopeX=sx,slopeZ=sz,deckHeight=height,normal=n,note="Measured imported Unity mesh; one rigid model-child pose levels its central deck to the existing collision plane. Geometry/UVs/maps and root scale remain unchanged. Irregular generated planks still require human visual review."};File.WriteAllText(doc+"BridgeFitResult.json",JsonUtility.ToJson(report,true));
            }
            finally{PrefabUtility.UnloadPrefabContents(root);}
        }
    }
}
