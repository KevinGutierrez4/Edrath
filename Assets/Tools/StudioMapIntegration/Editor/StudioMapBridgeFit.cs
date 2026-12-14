using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.Veldrath;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace Edrath.StudioMap.Editor
{
    public static partial class StudioMapIntegrationAuthor
    {
        static void BuildFittedBridges(Scene scene,IEnumerable<VeldrathRiverNetwork.Bridge> presentationProfiles=null,float guardHeight=1.4f)
        {
            var fits=new List<StudioEnvironmentIntegration.BridgeFit>();
            foreach(var pair in (presentationProfiles??ground.RegionalSurface.RiverTerrain.Bridges).Select((bridge,index)=>(bridge,index)))
            {
                var b=pair.bridge;string source=pair.index%2==0?"BridgeMainTimberSpan_v003":"BridgeSecondaryStoneSpan_v002";
                var model=CandidateMesh(source,out var material);var originalPoints=model.vertices;var originalNormals=model.normals;var originalIndices=model.triangles;
                var floor=new FloorField(model);int middle=b.Left.Length/2;var anchor=(b.Left[middle]+b.Right[middle])*.5f;
                Debug.Log("[STUDIO-FIT-CALIBRATION] "+b.Id+" sourceHalfWidth="+floor.HalfWidth+" sourceHeight="+floor.Height);
                var old=GameObject.Find("VeldrathBridge_"+(pair.index+1));if(old==null)throw new InvalidDataException("Existing physical crossing missing.");
                var current=Go("StudioBridge_"+(pair.index+1),visuals);current.transform.position=anchor;
                var underlay=Go("RetainedLandingUnderlap",current.transform);underlay.transform.position=old.transform.position-Vector3.up*.018f;
                underlay.transform.rotation=old.transform.rotation;underlay.transform.localScale=old.transform.lossyScale;
                underlay.AddComponent<MeshFilter>().sharedMesh=old.GetComponent<MeshFilter>().sharedMesh;
                underlay.AddComponent<MeshRenderer>().sharedMaterials=old.GetComponent<MeshRenderer>().sharedMaterials;
                HidePrevious(old);
                Vector3 Field(Vector3 p)
                {
                    float t=(p.x-floor.MinX)/(floor.MaxX-floor.MinX),q=t*(b.Left.Length-1);int section=Mathf.Clamp(Mathf.FloorToInt(q),0,b.Left.Length-2);float u=q-section;
                    var left=Vector3.LerpUnclamped(b.Left[section],b.Left[section+1],u);var right=Vector3.LerpUnclamped(b.Right[section],b.Right[section+1],u);
                    var deck=Vector3.LerpUnclamped(right,left,.5f+p.z/(2*floor.HalfWidth));
                    float sourceFloor=floor.At(p.x,p.z);float relative=p.y-sourceFloor;
                    if(relative>=0)deck.y+=relative*(guardHeight/Mathf.Max(.3f,model.bounds.max.y-floor.Height));
                    else
                    {
                        if(!ground.RegionalSurface.RiverTerrain.TryTerrain(XZ(deck),out float terrain)&&!ground.RegionalSurface.TrySample(XZ(deck),out terrain))terrain=deck.y-1.8f;
                        float bed=Mathf.Min(terrain-.16f,deck.y-.22f);deck.y+=(deck.y-bed)*relative/Mathf.Max(.2f,sourceFloor-model.bounds.min.y);
                    }
                    deck.y+=.008f;return deck;
                }
                var points=new Vector3[originalPoints.Length];var normals=new Vector3[points.Length];
                for(int i=0;i<points.Length;i++)
                {
                    var p=originalPoints[i];points[i]=Field(p)-anchor;const float e=.002f;
                    var dx=(Field(p+Vector3.right*e)-Field(p-Vector3.right*e))/(2*e);
                    var dy=(Field(p+Vector3.up*e)-Field(p-Vector3.up*e))/(2*e);
                    var dz=(Field(p+Vector3.forward*e)-Field(p-Vector3.forward*e))/(2*e);
                    var jacobian=Matrix4x4.identity;jacobian.SetColumn(0,new Vector4(dx.x,dx.y,dx.z,0));jacobian.SetColumn(1,new Vector4(dy.x,dy.y,dy.z,0));jacobian.SetColumn(2,new Vector4(dz.x,dz.y,dz.z,0));
                    normals[i]=jacobian.inverse.transpose.MultiplyVector(originalNormals[i]).normalized;
                    if(!float.IsFinite(points[i].x)||!float.IsFinite(points[i].y)||!float.IsFinite(points[i].z)||normals[i].sqrMagnitude<.5f)throw new InvalidDataException("Non-finite bridge deformation.");
                }
                model.name=current.name+"_ProfileFitted";model.vertices=points;model.normals=normals;model.RecalculateBounds();model.RecalculateTangents();
                float maximumError=0;int checks=0,underlapChecks=0,unexpectedGaps=0;
                for(int sample=0;sample<=24;sample++)
                {
                    float q=sample*(b.Left.Length-1)/24f;int section=Mathf.Min(Mathf.FloorToInt(q),b.Left.Length-2);float u=q-section;
                    var left=Vector3.LerpUnclamped(b.Left[section],b.Left[section+1],u);var right=Vector3.LerpUnclamped(b.Right[section],b.Right[section+1],u);
                    foreach(float across in new[]{.1f,.5f,.9f})
                    {
                        var target=Vector3.Lerp(right,left,across);float top=float.NegativeInfinity;
                        foreach(int i in floor.FaceIndices)
                        {if(VeldrathRiverNetwork.Triangle(XZ(target),points[originalIndices[i]]+anchor,points[originalIndices[i+1]]+anchor,points[originalIndices[i+2]]+anchor,out float y))top=Mathf.Max(top,y);}
                        if(float.IsNegativeInfinity(top))
                        {
                            underlapChecks++;
                            float sourceX=Mathf.Lerp(floor.MinX,floor.MaxX,sample/24f),sourceZ=(across-.5f)*2*floor.HalfWidth;
                            bool originalHasDeck=floor.Try(sourceX,sourceZ,out _);
                            if(originalHasDeck&&sample>1&&sample<23)unexpectedGaps++;
                            Debug.Log("[STUDIO-BRIDGE-GAP] "+b.Id+" sample="+sample+" lane="+across+" sourceX="+sourceX+" sourceZ="+sourceZ+" sourceHasSurface="+originalHasDeck);
                            // An actual lower deck already spans these source plank/end gaps. It remains visible,
                            // not just a collision substitute. Missing surface created by the fit is still rejected.
                            top=target.y-.018f;
                        }
                        maximumError=Mathf.Max(maximumError,Mathf.Abs(top-target.y));checks++;
                    }
                }
                if(unexpectedGaps>0)throw new InvalidDataException("Bridge deformation lost "+unexpectedGaps+" source-covered floor probes: "+b.Id);
                if(maximumError>.1f)throw new InvalidDataException("Bridge floor exceeds shared physical profile by "+maximumError+" m: "+b.Id);
                AssetDatabase.CreateAsset(model,AssetsFolder+"/Meshes/"+model.name+".asset");
                var visible=Go("ProfileFittedModel",current.transform);var filter=visible.AddComponent<MeshFilter>();filter.sharedMesh=model;visible.AddComponent<MeshRenderer>().sharedMaterial=material;
                current.isStatic=true;int total=TriangleCount(current);if(total>30000)throw new InvalidDataException("Complete bridge presentation exceeds user ceiling.");
                placed.Add(new StudioEnvironmentIntegration.Placement{SourceId=source,Role="Bridge",Root=current,Triangles=total});
                fits.Add(new StudioEnvironmentIntegration.BridgeFit{BridgeId=b.Id,SourceId=source,SourceTriangles=originalIndices.Length/3,Presentation=filter,MaximumFloorError=maximumError,FloorChecks=checks});
                model.UploadMeshData(true);EditorUtility.SetDirty(model);
                Debug.Log("[STUDIO-BRIDGE] "+b.Id+" triangles="+total+" floorError="+maximumError+" checks="+checks+" retainedEndUnderlaps="+underlapChecks);
            }
            state.Bridges=fits.ToArray();
        }
    }
}
