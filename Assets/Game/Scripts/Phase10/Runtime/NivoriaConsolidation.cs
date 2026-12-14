using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace Edrath.Nivoria
{
    public sealed class NivoriaDynamicGeometry:MonoBehaviour {}
    public sealed partial class NivoriaLandscape
    {
        public int CombinedSources{get;private set;}public int CombinedGroups{get;private set;}
        Mesh readableBox;
        Mesh ReadableBox {get{if(readableBox!=null)return readableBox;var v=new List<Vector3>();var t=new List<int>();var normals=new[]{Vector3.forward,Vector3.back,Vector3.right,Vector3.left,Vector3.up,Vector3.down};var axes=new[]{Vector3.right,Vector3.left,Vector3.back,Vector3.forward,Vector3.right,Vector3.right};for(int face=0;face<6;face++){var n=normals[face];var u=axes[face];var w=Vector3.Cross(n,u);int start=v.Count;v.Add((n-u-w)*.5f);v.Add((n+u-w)*.5f);v.Add((n+u+w)*.5f);v.Add((n-u+w)*.5f);t.AddRange(new[]{start,start+1,start+2,start,start+2,start+3});}readableBox=new Mesh{name="NivoriaReadableUnitBox"};readableBox.SetVertices(v);readableBox.SetTriangles(t,0);readableBox.RecalculateNormals();readableBox.RecalculateBounds();meshes.Add(readableBox);return readableBox;}}
        // Explicit local mesh consolidation. Colliders and interactive objects retain their ownership.
        public void Consolidate()
        {
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-edrath-nivoria-no-consolidation")>=0)return;
            var groups=new Dictionary<string,List<MeshFilter>>();
            foreach(var filter in GetComponentsInChildren<MeshFilter>(true)){
                var renderer=filter.GetComponent<MeshRenderer>();var mesh=filter.sharedMesh;if(mesh==null||!mesh.isReadable||mesh.vertexCount>5000||renderer==null||!renderer.enabled||renderer.sharedMaterials.Length!=1||renderer.sharedMaterial==null||renderer.sharedMaterial.renderQueue>2500||renderer.HasPropertyBlock()||filter.GetComponentInParent<NivoriaDynamicGeometry>()!=null||filter.GetComponentInParent<Edrath.Enemies.EnemyActor>()!=null||filter.GetComponent<TextMesh>()!=null)continue;
                string n=filter.name.ToLowerInvariant();if(n.Contains("mirror")||n.Contains("gate")||n.Contains("door")||n.Contains("freezable")||n.Contains("meltable")||n.Contains("meltwater")||n.Contains("remains"))continue;
                var owner=Container(filter.transform);var local=transform.InverseTransformPoint(filter.transform.position);string key=owner.GetEntityId()+":"+renderer.sharedMaterial.GetEntityId()+":"+Mathf.FloorToInt(local.x/12)+":"+Mathf.FloorToInt(local.z/12)+":"+(int)renderer.shadowCastingMode+":"+renderer.receiveShadows;
                if(!groups.TryGetValue(key,out var list)){list=new List<MeshFilter>();groups.Add(key,list);}list.Add(filter);
            }
            foreach(var group in groups.Values){if(group.Count<3)continue;var first=group[0];var sourceRenderer=first.GetComponent<MeshRenderer>();var owner=Container(first.transform);
                var root=new GameObject("NivoriaCombinedStaticChunk");root.transform.SetParent(owner,false);
                var instances=new CombineInstance[group.Count];int vertices=0;for(int i=0;i<group.Count;i++){instances[i]=new CombineInstance{mesh=group[i].sharedMesh,subMeshIndex=0,transform=root.transform.worldToLocalMatrix*group[i].transform.localToWorldMatrix};vertices+=group[i].sharedMesh.vertexCount;}
                var combined=new Mesh{name="NivoriaStaticChunk",indexFormat=vertices>65000?IndexFormat.UInt32:IndexFormat.UInt16};combined.CombineMeshes(instances,true,true,false);combined.RecalculateBounds();meshes.Add(combined);root.AddComponent<MeshFilter>().sharedMesh=combined;var target=root.AddComponent<MeshRenderer>();target.sharedMaterial=sourceRenderer.sharedMaterial;target.shadowCastingMode=sourceRenderer.shadowCastingMode;target.receiveShadows=sourceRenderer.receiveShadows;
                foreach(var source in group){var r=source.GetComponent<MeshRenderer>();r.enabled=false;Destroy(r);Destroy(source);}CombinedSources+=group.Count;CombinedGroups++;
            }
        }
        Transform Container(Transform leaf){var owner=leaf.parent;while(owner!=null&&owner!=transform&&owner.parent!=transform)owner=owner.parent;return owner??transform;}
    }
}
