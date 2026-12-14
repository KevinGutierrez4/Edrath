using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Edrath.Veldrath;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;
namespace Edrath.StudioMap.Editor
{
    public static partial class FirstLamentArchitectureAuthor
    {
        [Serializable]sealed class PlacementAudit{public string id;public Vector3 position,size;public float baseY,scale;}
        [Serializable]sealed class PlacementAudits{public PlacementAudit[] placements;}
        static void Refine(Receipt receipt)
        {
            var scene=Open();var state=All<FirstLamentArchitecture>(scene).Single();if(state.Presentation.transform.Find("VaultSeamSpandrels")!=null)throw new IOException("Refinement exists");
            var floorA=new Geo();var floorB=new Geo();var random=new System.Random(28112026);
            List<Vector2> Rectangle(Vector2[] polygon,float x,float z,float width,float depth)=>Clip(polygon.Select(p=>new Vector2(p.x,z+(p.y-z)*width/depth)).ToArray(),x,z,width).Select(p=>new Vector2(p.x,z+(p.y-z)*depth/width)).ToList();
            foreach(var area in Plan())for(float z=Mathf.Floor(area.Points.Min(p=>p.y));z<area.Points.Max(p=>p.y);z+=.8f)for(float x=Mathf.Floor(area.Points.Min(p=>p.x));x<area.Points.Max(p=>p.x);x+=1.2f)
            foreach(var cell in new[]{Rectangle(area.Points,x+.022f,z+.022f,.756f,.756f),Rectangle(area.Points,x+.8f,z+.022f,.356f,.756f)})
            {var g=random.Next(3)==0?floorB:floorA;for(int i=1;i<cell.Count-1;i++)g.Tri(new Vector3(cell[0].x,.003f,cell[0].y),new Vector3(cell[i+1].x,.003f,cell[i+1].y),new Vector3(cell[i].x,.003f,cell[i].y));}
            foreach(var row in new[]{("DetailedFloorA",floorA),("DetailedFloorB",floorB)}){var asset=AssetDatabase.LoadAssetAtPath<Mesh>(Art+"/"+row.Item1+".asset");var next=row.Item2.Mesh(row.Item1);EditorUtility.CopySerialized(next,asset);EditorUtility.SetDirty(asset);Object.DestroyImmediate(next);}
            var orm=new Texture2D(2,2,TextureFormat.RGBA32,false,true);orm.LoadImage(File.ReadAllBytes(Raw+"/texture-1.jpeg"));var pixels=orm.GetPixels32();for(int i=0;i<pixels.Length;i++)pixels[i]=new Color32(0,pixels[i].r,0,(byte)(255-pixels[i].g));orm.SetPixels32(pixels);orm.Apply();File.WriteAllBytes(Kit+"/MetalOcclusionSmoothness.png",orm.EncodeToPNG());Object.DestroyImmediate(orm);AssetDatabase.ImportAsset(Kit+"/MetalOcclusionSmoothness.png",ImportAssetOptions.ForceSynchronousImport);var material=AssetDatabase.LoadAssetAtPath<Material>(Kit+"/VaultCollectionURP.mat");material.SetFloat("_Smoothness",.45f);material.SetFloat("_BumpScale",.35f);EditorUtility.SetDirty(material);
            var seams=new Geo();foreach(float z in new[]{14f,18f,42f,50f,70f,82f})
            {
                const float y0=6.8f,y1=10.4f;float centre=z==18?2:0;var a=new Vector3(centre-3.3f,y0,z);var b=new Vector3(centre+3.3f,y0,z);seams.Quad(a,b,b+Vector3.up*(y1-y0),a+Vector3.up*(y1-y0));seams.Quad(b+Vector3.forward*.2f,a+Vector3.forward*.2f,a+Vector3.forward*.2f+Vector3.up*(y1-y0),b+Vector3.forward*.2f+Vector3.up*(y1-y0));
                Box(state.Collision.transform,"VaultSeamProxy",new Vector3(centre,(y0+y1)*.5f,z+.1f),new Vector3(6.6f,y1-y0,.2f),Quaternion.identity);
            }
            seams.Save("VaultSeamSpandrels",state.Presentation.transform,AssetDatabase.LoadAssetAtPath<Material>(FirstLamentRoomArtAuthor.Art+"/RuinsLimestone.mat"));state.Triangles+=seams.t.Count/3;
            var sky=new Geo();sky.Quad(new Vector3(-100,-10,-80),new Vector3(-100,30,-80),new Vector3(100,30,-80),new Vector3(100,-10,-80));sky.Quad(new Vector3(100,-10,180),new Vector3(100,30,180),new Vector3(-100,30,180),new Vector3(-100,-10,180));sky.Quad(new Vector3(-100,-10,180),new Vector3(-100,30,180),new Vector3(-100,30,-80),new Vector3(-100,-10,-80));sky.Quad(new Vector3(100,-10,-80),new Vector3(100,30,-80),new Vector3(100,30,180),new Vector3(100,-10,180));var background=sky.Save("OvercastHorizonBackdrop",state.Presentation.transform,AssetDatabase.LoadAssetAtPath<Material>(Art+"/OvercastRoofOpenings.mat"));background.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
            var placements=state.Presentation.transform.Find("CollectionDetails").Cast<Transform>().Select(t=>{var b=t.GetComponentInChildren<Renderer>().bounds;return new PlacementAudit{id=t.name,position=t.position,size=b.size,baseY=b.min.y,scale=t.GetChild(0).localScale.x};}).ToArray();File.WriteAllText(Doc+"/PlacementAudit.json",JsonUtility.ToJson(new PlacementAudits{placements=placements},true));if(placements.Any(p=>Mathf.Abs(p.baseY+.04f)>.04f))throw new InvalidDataException("Generated prop base not at intended ground");
            var surface=All<Unity.AI.Navigation.NavMeshSurface>(scene).Single();surface.RemoveData();surface.BuildNavMesh();var old=AssetDatabase.LoadAssetAtPath<UnityEngine.AI.NavMeshData>(Navigation);if(surface.navMeshData!=old){EditorUtility.CopySerialized(surface.navMeshData,old);surface.RemoveData();surface.navMeshData=old;surface.AddData();EditorUtility.SetDirty(old);}
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);receipt.triangles=state.Triangles;receipt.roofPanels=state.RoofPanels;Verify(scene);
        }
    }
}
