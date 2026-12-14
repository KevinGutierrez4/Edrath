using System.Collections.Generic;
using UnityEngine;

namespace Edrath.Nivoria
{
    public sealed partial class NivoriaLandscape
    {
        public readonly List<TextMesh> JunctionLabels=new List<TextMesh>();
        void SpatialJunctionGuides(Vector3 off,int id)
        {
            var plan=NivoriaSpatialPlans.Get(id);
            var material=Mat("NivoriaJunctionInlay_"+id,new Color(.24f,.36f,.38f));
            foreach(var node in plan.rooms)
            {
                var neighbours=new List<NivoriaSpatialPlans.Node>();
                foreach(var edge in plan.links)
                {
                    if(edge.a==node.key)neighbours.Add(plan.Room(edge.b));
                    else if(edge.b==node.key)neighbours.Add(plan.Room(edge.a));
                }
                if(neighbours.Count<3)continue;
                foreach(var target in neighbours)
                {
                    if(target.key=="secret")continue; // No breadcrumb reveals an undiscovered side tomb.
                    var direction=Vector3.ProjectOnPlane(target.position-node.position,Vector3.up).normalized;
                    var side=Vector3.Cross(Vector3.up,direction);
                    var p=off+node.position+direction*(NivoriaSpatialPlans.BoundaryDistance(node,direction)-2.8f);
                    var vertices=new List<Vector3>();var triangles=new List<int>();
                    // Two narrow metal chevrons: a floor inlay, not a large filled UI arrow.
                    for(int mark=0;mark<2;mark++)foreach(int hand in new[]{-1,1}){
                        var centre=p+direction*(mark*.3f-.15f)+Vector3.up*.055f;
                        var from=centre-direction*.2f+side*(hand*.26f);var to=centre+direction*.2f;
                        var half=Vector3.Cross(Vector3.up,(to-from).normalized)*.028f;int start=vertices.Count;
                        vertices.AddRange(new[]{from-half,from+half,to-half,to+half});
                        triangles.AddRange(new[]{start,start+2,start+1,start+1,start+2,start+3});
                    }
                    Geometry("NivoriaJunctionDirection_"+id,Vector3.zero,vertices.ToArray(),triangles.ToArray(),material,false);
                    var sign=new GameObject("NivoriaJunctionLabel_"+id);sign.transform.SetParent(transform,false);
                    sign.transform.localPosition=p+side*2.6f+Vector3.up*2.1f;
                    var text=sign.AddComponent<TextMesh>();text.text=target.label;JunctionLabels.Add(text);
                }
            }
        }
    }
}
