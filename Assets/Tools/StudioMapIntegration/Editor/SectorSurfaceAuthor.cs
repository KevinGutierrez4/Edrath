using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Edrath.Core;
using Edrath.Veldrath;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace Edrath.StudioMap.Editor
{
    public static partial class SectorGroundAuthor
    {
        [Serializable]sealed class SurfaceReceipt
        {public bool success,physicsPreserved;public int surfaces,triangles;public float d3YawBefore,d3YawAfter,frontDot;public string[] treatments;}
        static readonly string[] Treatments={"D1_MossyBrokenStone","D2_DampLeafEarth","D3_PaleCryptFlagstone","D4_SacredSlatePaving"};
        static Vector2 XZ(Vector3 p)=>new Vector2(p.x,p.z);
        static float SegmentDistance(Vector2 p,Vector2 a,Vector2 b)
        {var d=b-a;return Vector2.Distance(p,a+d*Mathf.Clamp01(Vector2.Dot(p-a,d)/Mathf.Max(.001f,d.sqrMagnitude)));}
        static float RoadEdge(Vector2 p,VeldrathRegionalRoadNetwork roads)
        {float best=float.PositiveInfinity;foreach(var r in roads.Routes)for(int j=1;j<r.Points.Length;j++)best=Mathf.Min(best,SegmentDistance(p,XZ(r.Points[j-1]),XZ(r.Points[j]))-r.Width*.5f);return best;}
        static bool Wet(Vector2 p,VeldrathGround ground)
        {var river=ground.RegionalSurface?.RiverTerrain;if(river==null)return false;foreach(var arm in river.Arms)for(int i=1;i<arm.Points.Length;i++)if(SegmentDistance(p,XZ(arm.Points[i-1]),XZ(arm.Points[i]))<river.WaterHalfWidth+1.3f)return true;return false;}
        static float Hash(int x,int y,int seed)
        {unchecked{uint h=(uint)(x*374761393+y*668265263+seed*1442695041);h=(h^(h>>13))*1274126177;return (h^(h>>16))/(float)uint.MaxValue;}}
        static Color SurfaceColor(float x,float y,int index)
        {
            Color[] soils={new Color(.36f,.32f,.22f),new Color(.24f,.21f,.13f),new Color(.38f,.34f,.27f),new Color(.29f,.31f,.28f)};
            Color[] stones={new Color(.50f,.50f,.38f),new Color(.34f,.30f,.17f),new Color(.61f,.57f,.48f),new Color(.49f,.52f,.48f)};
            float scale=index==3?1.55f:1.25f;int ix=Mathf.FloorToInt(x/scale),iy=Mathf.FloorToInt(y/scale),nearestX=0,nearestY=0;float first=999,second=999;
            for(int cy=iy-1;cy<=iy+1;cy++)for(int cx=ix-1;cx<=ix+1;cx++)
            {var center=new Vector2((cx+.2f+Hash(cx,cy,47)*.6f)*scale,(cy+.2f+Hash(cx,cy,19)*.6f)*scale);float d=Vector2.Distance(new Vector2(x,y),center);if(d<first){second=first;first=d;nearestX=cx;nearestY=cy;}else second=Mathf.Min(second,d);}
            float stoneChance=index==1?.12f:index==0?.66f:.87f;
            bool slab=Hash(nearestX,nearestY,17+index)<stoneChance&&second-first>.065f;
            var color=slab?stones[index]*(.82f+Hash(nearestX,nearestY,53)*.28f):soils[index];
            float moss=Mathf.PerlinNoise(x*.23f+index*8,y*.23f+91);
            if(moss>.60f)color=Color.Lerp(color,new Color(.26f,.32f,.17f),(moss-.60f)*1.7f);
            if(index==1&&Hash(Mathf.FloorToInt(x*8),Mathf.FloorToInt(y*8),129)>.97f)color=new Color(.43f,.35f,.17f);
            return color*(.90f+.18f*Mathf.PerlinNoise(x*4+71,y*4+13));
        }
        static Material Paint(int index,Vector3 center,Vector3 right,Vector3 outward,float width,float length,VeldrathGround ground,VeldrathRegionalRoadNetwork roads)
        {
            const int size=512;var pixels=new Color32[size*size];
            var corners=new[]{center-right*width*.5f-outward*length*.5f,center+right*width*.5f-outward*length*.5f,center-right*width*.5f+outward*length*.5f,center+right*width*.5f+outward*length*.5f};
            float minX=corners.Min(p=>p.x),maxX=corners.Max(p=>p.x),minZ=corners.Min(p=>p.z),maxZ=corners.Max(p=>p.z);
            bool Nearby(Vector2 a,Vector2 b,float margin)=>Mathf.Min(a.x,b.x)<maxX+margin&&Mathf.Max(a.x,b.x)>minX-margin&&Mathf.Min(a.y,b.y)<maxZ+margin&&Mathf.Max(a.y,b.y)>minZ-margin;
            var pieces=new List<(Vector2 a,Vector2 b,float half)>();foreach(var r in roads.Routes)for(int i=1;i<r.Points.Length;i++){var a=XZ(r.Points[i-1]);var b=XZ(r.Points[i]);if(Nearby(a,b,r.Width))pieces.Add((a,b,r.Width*.5f));}
            var walk=Object.FindObjectsByType<DungeonExteriorSector>().Single(s=>s.DungeonIndex==index).WalkPoints;for(int i=1;i<walk.Length;i++)pieces.Add((XZ(walk[i-1]),XZ(walk[i]),2.4f));
            var water=new List<(Vector2 a,Vector2 b)>();var river=ground.RegionalSurface?.RiverTerrain;if(river!=null)foreach(var arm in river.Arms)for(int i=1;i<arm.Points.Length;i++){var a=XZ(arm.Points[i-1]);var b=XZ(arm.Points[i]);if(Nearby(a,b,river.WaterHalfWidth+2))water.Add((a,b));}
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                float u=x/(float)(size-1),v=y/(float)(size-1),lx=(u-.5f)*width,lz=(v-.5f)*length;var world=center+right*lx+outward*lz;
                float n=Mathf.PerlinNoise(world.x*.13f+32,world.z*.13f+17),radial=Mathf.Sqrt(Mathf.Pow((u-.5f)*2,2)+Mathf.Pow((v-.5f)*2,2));
                float mask=Mathf.Clamp01((1.0f+(n-.5f)*.16f-radial)/.13f);
                // Retain the original road surface and river; irregular cutout shoulders blend into grass.
                float edge=float.PositiveInfinity;foreach(var piece in pieces)edge=Mathf.Min(edge,SegmentDistance(XZ(world),piece.a,piece.b)-piece.half);mask*=Mathf.Clamp01((edge-.12f)/.85f);
                foreach(var piece in water)if(SegmentDistance(XZ(world),piece.a,piece.b)<river.WaterHalfWidth+1.3f){mask=0;break;}
                var c=SurfaceColor(lx,lz,index);c.a=mask>Hash(x,y,74)*.65f+.15f?1:0;pixels[y*size+x]=c;
            }
            string file=Art+"/"+Treatments[index]+".png";var texture=new Texture2D(size,size,TextureFormat.RGBA32,false);texture.SetPixels32(pixels);texture.Apply();File.WriteAllBytes(file,texture.EncodeToPNG());Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(file,ImportAssetOptions.ForceSynchronousImport);var importer=(TextureImporter)AssetImporter.GetAtPath(file);importer.sRGBTexture=true;importer.alphaSource=TextureImporterAlphaSource.FromInput;importer.alphaIsTransparency=true;importer.mipmapEnabled=true;importer.wrapMode=TextureWrapMode.Clamp;importer.filterMode=FilterMode.Trilinear;importer.anisoLevel=4;importer.maxTextureSize=size;importer.textureCompression=TextureImporterCompression.CompressedHQ;importer.SaveAndReimport();
            string materialPath=Art+"/"+Treatments[index]+".mat";var material=AssetDatabase.LoadAssetAtPath<Material>(materialPath);bool fresh=material==null;if(fresh)material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=Treatments[index],renderQueue=(int)RenderQueue.AlphaTest};material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(file));material.SetColor("_BaseColor",Color.white);material.SetFloat("_Smoothness",.10f);material.SetFloat("_AlphaClip",1);material.SetFloat("_Cutoff",.45f);material.SetOverrideTag("RenderType","TransparentCutout");material.EnableKeyword("_ALPHATEST_ON");if(fresh)AssetDatabase.CreateAsset(material,materialPath);else EditorUtility.SetDirty(material);return material;
        }
        static void Apply(string id)
        {
            if(Directory.Exists(Art))throw new IOException("Preserve existing ground version");
            var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Single);if(scene.GetRootGameObjects().Any(g=>g.name==RootName))throw new IOException("Ground revision already applied");
            var physics=Object.FindObjectsByType<Collider>().ToDictionary(c=>c,c=>EditorJsonUtility.ToJson(c));var obstacles=Object.FindObjectsByType<UnityEngine.AI.NavMeshObstacle>().ToDictionary(c=>c,c=>EditorJsonUtility.ToJson(c));
            var ground=Object.FindAnyObjectByType<VeldrathGround>();var roads=Resources.Load<VeldrathRegionalRoadNetwork>("F9RegionalRoads");var sectors=Object.FindObjectsByType<DungeonExteriorSector>().OrderBy(s=>s.DungeonIndex).ToArray();
            Directory.CreateDirectory(Art);AssetDatabase.Refresh();var root=new GameObject(RootName);int triangles=0;
            foreach(var sector in sectors)
            {
                int index=sector.DungeonIndex;var outward=Outward(sector);var right=Vector3.Cross(Vector3.up,outward);var center=sector.transform.position+outward*sector.ApproachLength*.38f;float width=sector.Width*.9f,length=sector.ApproachLength*1.38f;
                var material=Paint(index,center,right,outward,width,length,ground,roads);int nx=Mathf.CeilToInt(width/1.3f),nz=Mathf.CeilToInt(length/1.3f);var vs=new Vector3[(nx+1)*(nz+1)];var uv=new Vector2[vs.Length];var ix=new List<int>();
                for(int z=0;z<=nz;z++)for(int x=0;x<=nx;x++)
                {int k=z*(nx+1)+x;var t=new Vector2(x/(float)nx,z/(float)nz);var p=center+right*((t.x-.5f)*width)+outward*((t.y-.5f)*length);vs[k]=ground.At(XZ(p))+Vector3.up*.055f;uv[k]=t;if(z<nz&&x<nx)ix.AddRange(new[]{k,k+nx+1,k+1,k+1,k+nx+1,k+nx+2});}
                // Confirm upward winding instead of assuming a global sector orientation.
                if(Vector3.Cross(vs[ix[1]]-vs[ix[0]],vs[ix[2]]-vs[ix[0]]).y<0)for(int t=0;t<ix.Count;t+=3){int swap=ix[t+1];ix[t+1]=ix[t+2];ix[t+2]=swap;}
                var mesh=new Mesh{name=Treatments[index]+"_Surface"};mesh.vertices=vs;mesh.uv=uv;mesh.triangles=ix.ToArray();mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,Art+"/"+Treatments[index]+".asset");triangles+=ix.Count/3;
                var go=new GameObject(Treatments[index]);go.transform.SetParent(root.transform,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=true;
            }
            var d3=sectors[2];var gate=Gate(d3);float before=gate.eulerAngles.y;
            // The four-angle audit proves the existing +Z front already faces the approach.
            // Keep the instance orientation: the previous gallery's side view was a capture reset.
            bool preserved=physics.Count==Object.FindObjectsByType<Collider>().Length&&physics.All(v=>v.Key!=null&&EditorJsonUtility.ToJson(v.Key)==v.Value)&&obstacles.All(v=>v.Key!=null&&EditorJsonUtility.ToJson(v.Key)==v.Value);
            if(!preserved)throw new IOException("Ground presentation must preserve original collision/navigation");
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("Failed saving cumulative scene");
            File.WriteAllText(Doc+"/Runs/"+id+".json",JsonUtility.ToJson(new SurfaceReceipt{success=true,physicsPreserved=preserved,surfaces=4,triangles=triangles,d3YawBefore=before,d3YawAfter=gate.eulerAngles.y,frontDot=Vector3.Dot(gate.forward,Outward(d3)),treatments=Treatments},true));
        }
    }
}
