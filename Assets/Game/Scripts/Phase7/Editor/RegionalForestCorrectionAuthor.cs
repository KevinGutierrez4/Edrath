using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.Core;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;
namespace Edrath.Veldrath.Editor
{
    public static partial class RegionalVisualCorrectionAuthor
    {
        const string NaturalFolder=Folder+"/ForestContact";
        [Serializable]sealed class NatureReceipt{public string scope;public int trees,groundCover,movedCover,batches,rocks,rootVertices;public float minimumRootShift,maximumRootShift;}
        static Vector3 SurfaceNormal(Vector2 p)
        {float e=.12f;return Vector3.Cross(townGround.At(p+Vector2.up*e)-townGround.At(p-Vector2.up*e),townGround.At(p+Vector2.right*e)-townGround.At(p-Vector2.right*e)).normalized;}
        static float RootCentre(Sprite sprite)
        {
            var tex=sprite.texture;var pixels=tex.GetPixels32();double sum=0,weight=0;int low=tex.height;
            for(int y=0;y<tex.height;y++)for(int x=0;x<tex.width;x++)if(pixels[y*tex.width+x].a>127)low=Math.Min(low,y);
            for(int y=low;y<Math.Min(tex.height,low+19);y++)for(int x=0;x<tex.width;x++)if(pixels[y*tex.width+x].a>127){sum+=x+.5;weight++;}
            if(weight==0)throw new InvalidDataException("Root requires opaque pixels "+sprite.name);return (float)((sum/weight-sprite.pivot.x)/sprite.pixelsPerUnit);
        }
        static Mesh RootGrid(Sprite sprite,float centre)
        {
            const int nx=12,ny=12;float ppu=sprite.pixelsPerUnit,w=sprite.rect.width/ppu,h=sprite.rect.height/ppu,l=-sprite.pivot.x/ppu-centre,b=-sprite.pivot.y/ppu;
            var v=new List<Vector3>();var uv=new List<Vector2>();var t=new List<int>();
            for(int y=0;y<=ny;y++)for(int x=0;x<=nx;x++){v.Add(new Vector3(l+w*x/nx,b+h*y/ny,0));uv.Add(new Vector2(x/(float)nx,y/(float)ny));}
            for(int y=0;y<ny;y++)for(int x=0;x<nx;x++){int n=y*(nx+1)+x;t.AddRange(new[]{n,n+nx+1,n+1,n+nx+1,n+nx+2,n+1});}
            var mesh=new Mesh{name=sprite.name+"GroundContact"};mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(t,0);mesh.normals=Enumerable.Repeat(Vector3.back,v.Count).ToArray();mesh.colors=Enumerable.Repeat(Color.white,v.Count).ToArray();mesh.RecalculateBounds();return mesh;
        }
        static void Rebatch(VeldrathGrassBatch batcher,List<(Matrix4x4 matrix,Mesh mesh,Material material)> instances)
        {
            var batches=new List<VeldrathGrassBatch.Batch>();foreach(var group in instances.GroupBy(a=>AssetDatabase.GetAssetPath(a.mesh)+"/"+AssetDatabase.GetAssetPath(a.material)+"/"+Mathf.FloorToInt(a.matrix.m03/24)+"/"+Mathf.FloorToInt(a.matrix.m23/24)))
            {
                var list=group.ToArray();for(int start=0;start<list.Length;start+=400)
                {var rows=list.Skip(start).Take(400).ToArray();var bounds=new Bounds((Vector3)rows[0].matrix.GetColumn(3),Vector3.zero);foreach(var row in rows){var p=(Vector3)row.matrix.GetColumn(3);float width=row.mesh.bounds.size.x+2,height=row.mesh.bounds.size.y+1;bounds.Encapsulate(p-new Vector3(width,.6f,width));bounds.Encapsulate(p+new Vector3(width,height,width));}batches.Add(new VeldrathGrassBatch.Batch{Mesh=rows[0].mesh,Material=rows[0].material,Matrices=rows.Select(r=>r.matrix).ToArray(),Bounds=bounds});}
            }
            batcher.Batches=batches.ToArray();EditorUtility.SetDirty(batcher);
        }
        public static void NaturalForest()
        {
            Saved();if(Directory.Exists(NaturalFolder))throw new IOException("Preserve nature revision");var setup=EditorSceneManager.GetSceneManagerSetup();
            try
            {
                townScene=EditorSceneManager.OpenScene(Edrath.Core.PhaseSevenScenes.Reference);townGround=All<VeldrathGround>(townScene).Single();townRoads=Resources.Load<VeldrathRegionalRoadNetwork>("F9RegionalRoads");var data=Resources.Load<VeldrathRegionalForest>("F9RegionalForest");var library=Resources.Load<VeldrathVegetationLibrary>("VeldrathVegetationLibrary");Directory.CreateDirectory(NaturalFolder);AssetDatabase.Refresh();var report=new NatureReceipt{scope="Existing pixel textures/palette; root mass centered on existing colliders, ground-normal conformity limited to lowest1.35m, no global sinking. Existing grass counts preserved; seeded organic clusters outside reserved routes/sites/rivers. No new gameplay or continent."};
                var random=new System.Random(25112509);float Unit()=>(float)random.NextDouble();var reserved=new[]{VeldrathRegionalLocations.ExteriorXZ(0),VeldrathRegionalLocations.ExteriorXZ(1),VeldrathRegionalLocations.ExteriorXZ(2),VeldrathRegionalLocations.ExteriorXZ(3)};
                bool Safe(Vector2 p)
                {if(VeldrathRegionalTerrainGrid.InLegacy(p)||!townGround.RegionalSurface.TrySample(p,out _)||!TownRiverClear(p,11)||TownRoadGap(p)<4.15f)return false;if(p.x>-58&&p.x<58&&p.y>-22&&p.y<110)return false;for(int i=0;i<2;i++)if(Vector2.Distance(p,Centres[i])<(i==0?74:60))return false;return reserved.All(r=>Vector2.Distance(p,r)>25);}
                var centres=new Dictionary<Vector2Int,Vector2>();Vector2 Cloud(Vector2Int cell)
                {if(centres.TryGetValue(cell,out var result))return result;var hash=new System.Random(unchecked(251125+cell.x*73856093^cell.y*19349663));result=new Vector2((cell.x+.2f+(float)hash.NextDouble()*.6f)*28,(cell.y+.2f+(float)hash.NextDouble()*.6f)*28);centres[cell]=result;return result;}
                Vector3 Cluster(Vector3 before)
                {
                    var origin=Xz(before);var cell=new Vector2Int(Mathf.FloorToInt(origin.x/28),Mathf.FloorToInt(origin.y/28));
                    for(int trial=0;trial<16;trial++)
                    {var c=Cloud(cell+new Vector2Int(random.Next(-1,2),random.Next(-1,2)));float a=Unit()*Mathf.PI*2,r=Mathf.Sqrt(Unit())*(3+Unit()*7);var p=c+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r;if(Safe(p)){report.movedCover++;return townGround.At(p);}}
                    return before;
                }
                var moves=new Dictionary<Vector3,Vector3>();foreach(var p in data.Placements.Where(p=>!p.Solid)){var old=p.Position;p.Position=Cluster(old);moves[old]=p.Position;}EditorUtility.SetDirty(data);
                var treeMeshes=new Dictionary<Mesh,Mesh>();var treeMaterials=new Dictionary<Material,Material>();var shader=Shader.Find("Edrath/VeldrathRootContact");if(shader==null)throw new InvalidDataException("Root contact shader not imported");
                foreach(var batcher in All<VeldrathGrassBatch>(townScene).Where(b=>b.name=="TreeInstances"||b.name=="UndergrowthInstances"||b.name=="StoreGroundCoverInstances"))
                {
                    var list=new List<(Matrix4x4,Mesh,Material)>();bool trees=batcher.name=="TreeInstances";
                    foreach(var batch in batcher.Batches)
                    {
                        var mesh=batch.Mesh;var mat=batch.Material;
                        if(trees)
                        {
                            var entry=library.Entries.Single(e=>ReferenceEquals(e.Sprite.texture,mat.GetTexture("_MainTex")));if(!treeMeshes.TryGetValue(mesh,out var replacement)){float shift=RootCentre(entry.Sprite);replacement=RootGrid(entry.Sprite,shift);AssetDatabase.CreateAsset(replacement,NaturalFolder+"/"+entry.Id+".asset");treeMeshes[mesh]=replacement;report.rootVertices+=replacement.vertexCount;report.minimumRootShift=Mathf.Min(report.minimumRootShift,shift);report.maximumRootShift=Mathf.Max(report.maximumRootShift,shift);}mesh=replacement;
                            if(!treeMaterials.TryGetValue(mat,out var replacementMat)){replacementMat=new Material(mat){name=mat.name+"GroundContact",shader=shader,enableInstancing=true};AssetDatabase.CreateAsset(replacementMat,NaturalFolder+"/"+entry.Id+".mat");treeMaterials[mat]=replacementMat;}mat=replacementMat;
                        }
                        foreach(var old in batch.Matrices)
                        {var p=(Vector3)old.GetColumn(3);if(trees){list.Add((Matrix4x4.TRS(p,Quaternion.FromToRotation(Vector3.up,SurfaceNormal(Xz(p))),Vector3.one),mesh,mat));report.trees++;}else{if(batcher.name=="StoreGroundCoverInstances")p=Cluster(p);else if(moves.TryGetValue(p,out var target))p=target;float scale=.90f+Unit()*.2f;list.Add((Matrix4x4.TRS(p,Quaternion.Euler(0,Unit()*360,0),Vector3.one*scale),mesh,mat));report.groundCover++;}}
                    }
                    Rebatch(batcher,list);report.batches+=batcher.Batches.Length;
                }
                data.Validate();AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(townScene);EditorSceneManager.SaveScene(townScene);File.WriteAllText(Evidence+"/NaturalForest.json",JsonUtility.ToJson(report,true));
            }
            finally{EditorSceneManager.RestoreSceneManagerSetup(setup);}
        }
    }
}
