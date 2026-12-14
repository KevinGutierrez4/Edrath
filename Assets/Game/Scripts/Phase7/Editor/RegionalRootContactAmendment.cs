using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Edrath.Veldrath.Editor
{
    public static partial class RegionalVisualCorrectionAuthor
    {
        public static void AmendRootContact(bool smoothed=false)
        {
            Saved();string folder=Folder+(smoothed?"/ForestContact_v003":"/ForestContact_v002");if(Directory.Exists(folder))throw new IOException("Preserve root contact revision");var setup=EditorSceneManager.GetSceneManagerSetup();try
            {
                townScene=EditorSceneManager.OpenScene(Edrath.Core.PhaseSevenScenes.Reference);townGround=All<VeldrathGround>(townScene).Single();var grid=townGround.RegionalSurface;var library=Resources.Load<VeldrathVegetationLibrary>("VeldrathVegetationLibrary");var trees=All<VeldrathGrassBatch>(townScene).Single(b=>b.name=="TreeInstances");Directory.CreateDirectory(folder);AssetDatabase.Refresh();var height=new Texture2D(grid.CellsX+1,grid.CellsZ+1,TextureFormat.RFloat,false,true){name="PhysicalTerrainHeights",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};height.SetPixelData(grid.Heights,0);height.Apply(false,false);AssetDatabase.CreateAsset(height,folder+"/PhysicalTerrainHeights.asset");var meshes=new Dictionary<Mesh,Mesh>();var materials=new Dictionary<Material,Material>();
                foreach(var batch in trees.Batches)
                {
                    var entry=library.Entries.Single(e=>ReferenceEquals(e.Sprite.texture,batch.Material.GetTexture("_MainTex")));
                    if(!meshes.TryGetValue(batch.Mesh,out var mesh))
                    {
                        const int nx=64,ny=12;var sprite=entry.Sprite;var texture=sprite.texture;var pixels=texture.GetPixels32();float ppu=sprite.pixelsPerUnit,w=sprite.rect.width/ppu,h=sprite.rect.height/ppu,l=-sprite.pivot.x/ppu-RootCentre(sprite),b=-sprite.pivot.y/ppu;var v=new List<Vector3>();var uv=new List<Vector2>();var contact=new List<Vector2>();var t=new List<int>();
                        for(int y=0;y<=ny;y++)for(int x=0;x<=nx;x++)
                        {
                            int sx=Mathf.Clamp(Mathf.RoundToInt(x/(float)nx*(texture.width-1)),0,texture.width-1),bottom=texture.height;
                            for(int xx=Mathf.Max(0,sx-2);xx<=Mathf.Min(texture.width-1,sx+2);xx++)for(int yy=0;yy<texture.height;yy++)if(pixels[yy*texture.width+xx].a>=128){bottom=Mathf.Min(bottom,yy);break;}
                            float contour=(bottom-sprite.pivot.y)/ppu;if(smoothed)contour=Mathf.Clamp(contour,0,.12f)*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.7f,1.4f,(bottom-sprite.pivot.y)/ppu)));else if(contour<0||contour>.95f)contour=0;v.Add(new Vector3(l+w*x/nx,b+h*y/ny,0));uv.Add(new Vector2(x/(float)nx,y/(float)ny));contact.Add(new Vector2(contour,0));
                        }
                        if(smoothed){var profile=contact.Take(nx+1).Select(c=>c.x).ToArray();for(int x=0;x<=nx;x++){float sum=0,weight=0;for(int k=-4;k<=4;k++){float a=5-Mathf.Abs(k);sum+=profile[Mathf.Clamp(x+k,0,nx)]*a;weight+=a;}for(int y=0;y<=ny;y++)contact[y*(nx+1)+x]=new Vector2(sum/weight,0);}}
                        for(int y=0;y<ny;y++)for(int x=0;x<nx;x++){int n=y*(nx+1)+x;t.AddRange(new[]{n,n+nx+1,n+1,n+nx+1,n+nx+2,n+1});}
                        mesh=new Mesh{name=entry.Id+"OpaqueRootContact"};mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetUVs(1,contact);mesh.SetTriangles(t,0);mesh.normals=Enumerable.Repeat(Vector3.back,v.Count).ToArray();mesh.colors=Enumerable.Repeat(Color.white,v.Count).ToArray();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,folder+"/"+entry.Id+".asset");meshes[batch.Mesh]=mesh;
                    }
                    if(!materials.TryGetValue(batch.Material,out var material))
                    {material=new Material(batch.Material){name=entry.Id+"PhysicalRootContact",shader=Shader.Find("Edrath/VeldrathRootContactV2"),enableInstancing=true};material.SetTexture("_GroundHeights",height);material.SetVector("_GroundInfo",new Vector4(grid.Origin.x,grid.Origin.y,grid.Step,0));material.SetVector("_GroundSize",new Vector4(grid.CellsX+1,grid.CellsZ+1,0,0));AssetDatabase.CreateAsset(material,folder+"/"+entry.Id+".mat");materials[batch.Material]=material;}
                    batch.Mesh=mesh;batch.Material=material;var padded=batch.Bounds;padded.Expand(new Vector3(0,3,0));batch.Bounds=padded;
                }
                EditorUtility.SetDirty(trees);EditorSceneManager.MarkSceneDirty(townScene);EditorSceneManager.SaveScene(townScene);AssetDatabase.SaveAssets();File.WriteAllText(Evidence+(smoothed?"/RootContact03.json":"/RootContact02.json"),"{\"families\":"+meshes.Count+",\"instances\":"+trees.TotalInstances+",\"trianglesPerTree\":1536,\"smoothed\":"+smoothed.ToString().ToLowerInvariant()+",\"scope\":\"Actual physical triangular terrain samples; no global sinking or source texture edits. Revision03 limits contour correction to12cm and smooths its profile to avoid sawtooth root silhouettes. Prior candidates preserved; requires visual and performance verification.\"}");
            }finally{EditorSceneManager.RestoreSceneManagerSetup(setup);}
        }
    }
}
