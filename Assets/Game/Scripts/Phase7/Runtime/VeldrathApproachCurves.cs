using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Edrath.Veldrath
{
    // Original mesh references survive static batching. All edits below are local to this scene.
    public sealed class VeldrathApproachCurves : ScriptableObject
    {
        public Mesh[] Source;
        public Mesh[] WheelMarks;
        // Distance along the last stretch, then signed metres to the right.
        static readonly Vector2[][] Keys={
            new Vector2[]{new(0,0),new(12,-4.9f),new(29,6.25f),new(44,0)},
            new Vector2[]{new(0,0),new(16,-6.8f),new(38,5.1f),new(52,-4.3f),new(63,0)},
            new Vector2[]{new(0,0),new(15,6.8f),new(36,-6.6f),new(48,1.55f),new(53,0)},
            new Vector2[]{new(0,0),new(20,7.9f),new(48,-8.25f),new(71,5.85f),new(87,0)}
        };

        sealed class Bend
        {
            readonly Vector3 start,axis,side;
            readonly Vector2[] keys;
            readonly VeldrathGround ground;
            public Bend(int index,Vector3 from,Vector3 to,VeldrathGround terrain){
                start=from;axis=Vector3.ProjectOnPlane(to-from,Vector3.up).normalized;
                side=Vector3.Cross(Vector3.up,axis);
                keys=Keys[index];ground=terrain;
            }
            public bool InApproach(Vector3 point){
                var delta=point-start;
                return Vector3.Dot(delta,axis)>=-1f && Abs(Vector3.Dot(delta,side))<26f;
            }
            public Vector3 Shift(Vector3 point){
                float s=Vector3.Dot(point-start,axis);
                if(s<=0||s>=keys[keys.Length-1].x||Abs(Vector3.Dot(point-start,side))>26)return point;
                int j=1;
                while(s>keys[j].x)j++;
                var a=keys[j-1];var b=keys[j];
                float t=InverseLerp(a.x,b.x,s);
                float offset=Lerp(a.y,b.y,t*t*(3-2*t));
                float shoulder=InverseLerp(26,6,Abs(Vector3.Dot(point-start,side)));
                var p=point+side*(offset*shoulder);
                p.y+=ground.At(new Vector2(p.x,p.z)).y-ground.At(new Vector2(point.x,point.z)).y;
                return p;
            }
            public Vector3[] Follow(Vector3[] points){
                var result=new List<Vector3>();
                result.Add(points[0]);
                for(int j=1;j<points.Length;j++){
                    var a=points[j-1];var b=points[j];
                    int steps=Vector3.Dot(a-start,axis)<keys[keys.Length-1].x?CeilToInt(Vector3.Distance(a,b)/1.5f):1;
                    for(int i=1;i<=steps;i++)
                        result.Add(Shift(Vector3.Lerp(a,b,i/(float)steps)));
                }
                return result.ToArray();
            }
        }
        public void Apply(DungeonThresholdPresentation owner){
            var scene=owner.gameObject.scene;
            var roots=scene.GetRootGameObjects();
            var ground=roots.SelectMany(o=>o.GetComponentsInChildren<VeldrathGround>()).First();
            var sectors=roots.SelectMany(o=>o.GetComponentsInChildren<DungeonExteriorSector>()).ToArray();
            var skins=new[]{"D1_MossyBrokenStone","D2_DampLeafEarth","D3_PaleCryptFlagstone","D4_SacredSlatePaving"};
            var ribbons=roots.SelectMany(o=>o.GetComponentsInChildren<MeshFilter>(true))
                .Where(m=>skins.Contains(m.name)||m.name.StartsWith("RegionalRoad_",System.StringComparison.Ordinal)||
                    m.name.StartsWith("WearStrip_",System.StringComparison.Ordinal)||
                    m.name.StartsWith("RoadShoulder_",System.StringComparison.Ordinal)||
                    m.name=="CurvedApproachToSouthThreshold"||m.name.EndsWith("_ThresholdTrail",System.StringComparison.Ordinal))
                .ToDictionary(m=>m.name);
            var lifetime=owner.gameObject.AddComponent<CanonicalGeometryLifetime>();
            foreach(var entrance in owner.Entries){
                int d=entrance.Index;
                var sector=sectors.Single(s=>s.DungeonIndex==d);
                var bend=new Bend(d,sector.WalkPoints[0],entrance.Portal,ground);
                void Shape(string name,Mesh source,bool trimTracks=false){
                    if(!ribbons.TryGetValue(name,out var filter))return;
                    var original=filter.GetComponent<MeshRenderer>();
                    if(!original||!original.enabled)return;
                    if(source==null)source=filter.sharedMesh;
                    if(!source||!source.isReadable){Debug.LogError("Unreadable path "+name);return;}
                    var points=source.vertices;
                    var frame=filter.transform;
                    bool changed=false;
                    List<int> kept=null;
                    if(trimTracks){
                        // Only remove wheel marks on the footpath. Preserve the regional road upstream.
                        var triangles=source.triangles;
                        kept=new List<int>(triangles.Length);
                        for(int k=0;k<triangles.Length;k+=3){
                            int a=triangles[k],b=triangles[k+1],c=triangles[k+2];
                            if(bend.InApproach(frame.TransformPoint((points[a]+points[b]+points[c])/3f))){
                                changed=true;
                                continue;
                            }
                            kept.Add(a);kept.Add(b);kept.Add(c);
                        }
                        if(!changed)Debug.LogError("No wheel marks removed on "+name);
                        if(kept.Count==0){original.enabled=false;return;}
                    }
                    else for(int k=0;k<points.Length;k++){
                        var world=frame.TransformPoint(points[k]);
                        var target=bend.Shift(world);
                        if(world==target)continue;
                        points[k]=frame.InverseTransformPoint(target);
                        changed=true;
                    }
                    if(!changed)return;
                    var mesh=Instantiate(source);
                    lifetime.Track(mesh);
                    if(trimTracks)mesh.SetTriangles(kept,0);
                    else mesh.vertices=points;
                    mesh.RecalculateBounds();mesh.RecalculateNormals();
                    if(mesh.tangents.Length>0&&mesh.uv.Length>0)mesh.RecalculateTangents();
                    var node=new GameObject("Vereda · "+name);
                    node.transform.SetParent(frame,false);node.layer=filter.gameObject.layer;
                    node.AddComponent<MeshFilter>().sharedMesh=mesh;
                    var r=node.AddComponent<MeshRenderer>();r.sharedMaterials=original.sharedMaterials;
                    r.shadowCastingMode=original.shadowCastingMode;r.receiveShadows=original.receiveShadows;
                    r.renderingLayerMask=original.renderingLayerMask;r.sortingOrder=original.sortingOrder;
                    var props=new MaterialPropertyBlock();original.GetPropertyBlock(props);r.SetPropertyBlock(props);
                    original.enabled=false;
                }
                for(int i=d*2;i<d*2+2;i++)Shape("WearStrip_"+i,WheelMarks[i],true);
                Shape(skins[d],Source[12+d]);
                Shape("RegionalRoad_"+d,Source[d*3]);
                Shape("RoadShoulder_"+(2*d),Source[d*3+1]);
                Shape("RoadShoulder_"+(2*d+1),Source[d*3+2]);
                Shape("D"+(d+1)+"_ThresholdTrail",null);
                if(d==0)Shape("CurvedApproachToSouthThreshold",null);
                sector.WalkPoints=bend.Follow(sector.WalkPoints);
                // Keep the original threshold samples, including the exact return and rest anchors.
                entrance.Approach=entrance.Approach.Select(bend.Shift).ToArray();
                sector.ApproachLength=VeldrathWayfindingPlan.Length(sector.WalkPoints);
            }
        }
    }
}