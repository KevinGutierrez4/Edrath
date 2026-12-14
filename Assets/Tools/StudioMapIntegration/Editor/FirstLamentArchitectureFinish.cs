using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Edrath.Veldrath;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
namespace Edrath.StudioMap.Editor
{
    public static partial class FirstLamentArchitectureAuthor
    {
        static void Finish(Receipt receipt)
        {
            var scene=Open();var state=All<FirstLamentArchitecture>(scene).Single();if(state.Presentation.transform.Find("DetailedMasonry")!=null)throw new IOException("Finish exists; inspect instead of duplicate");
            var stone=AssetDatabase.LoadAssetAtPath<Material>(FirstLamentRoomArtAuthor.Art+"/RuinsLimestone.mat");var floor=AssetDatabase.LoadAssetAtPath<Material>(FirstLamentRoomArtAuthor.Art+"/Floor_A.mat");
            var floorMaterial=new Material(floor){name="VaultFloorStone"};floorMaterial.SetColor("_BaseColor",new Color(.56f,.57f,.49f));AssetDatabase.CreateAsset(floorMaterial,Art+"/VaultFloorStone.mat");
            var floorA=new Geo();var floorB=new Geo();var masonry=new Geo();var ribs=new Geo();var joints=new Geo();var random=new System.Random(28112026);
            List<Vector2> Rectangle(Vector2[] polygon,float x,float z,float width,float depth)=>Clip(polygon.Select(p=>new Vector2(p.x,z+(p.y-z)*width/depth)).ToArray(),x,z,width).Select(p=>new Vector2(p.x,z+(p.y-z)*depth/width)).ToList();
            void Block(Geo g,Vector3 c,Vector3 right,Vector3 along,float width,float height,float depth)
            {
                var a=c-right*width*.5f-along*depth*.5f;var b=c+right*width*.5f-along*depth*.5f;var d=a+along*depth;var e=b+along*depth;
                g.Quad(a,b,b+Vector3.up*height,a+Vector3.up*height);g.Quad(e,d,d+Vector3.up*height,e+Vector3.up*height);g.Quad(d,a,a+Vector3.up*height,d+Vector3.up*height);g.Quad(b,e,e+Vector3.up*height,b+Vector3.up*height);g.Quad(a+Vector3.up*height,b+Vector3.up*height,e+Vector3.up*height,d+Vector3.up*height);
            }
            foreach(var area in Plan())
            {
                var original=state.Presentation.transform.Find(area.Name+"_Flagstones").GetComponent<Renderer>();original.enabled=false;state.SupersededRenderers=state.SupersededRenderers.Concat(new[]{original}).ToArray();
                float minX=area.Points.Min(p=>p.x),maxX=area.Points.Max(p=>p.x),minZ=area.Points.Min(p=>p.y),maxZ=area.Points.Max(p=>p.y);
                for(float z=Mathf.Floor(minZ);z<maxZ;z+=.8f)for(float x=Mathf.Floor(minX);x<maxX;x+=1.2f)
                {
                    var ring=Rectangle(area.Points,x+.022f,z+.022f,.756f,.756f);
                    foreach(var cell in new[]{ring,Rectangle(area.Points,x+.8f,z+.022f,.356f,.756f)})if(cell.Count>2)for(int i=1;i<cell.Count-1;i++)
                    {var g=random.Next(3)==0?floorB:floorA;float y=.003f;g.Tri(new Vector3(cell[0].x,y,cell[0].y),new Vector3(cell[i+1].x,y,cell[i+1].y),new Vector3(cell[i].x,y,cell[i].y));}
                    var bed=Rectangle(area.Points,x,z,1.2f,.8f);if(bed.Count>2)for(int i=1;i<bed.Count-1;i++)joints.Tri(new Vector3(bed[0].x,-.025f,bed[0].y),new Vector3(bed[i+1].x,-.025f,bed[i+1].y),new Vector3(bed[i].x,-.025f,bed[i].y));
                }
                for(int edge=0;edge<area.Points.Length;edge++)
                {
                    var a=area.Points[edge];var b=area.Points[(edge+1)%area.Points.Length];var vector=b-a;int steps=Mathf.CeilToInt(vector.magnitude/1.25f);Vector3 right=new Vector3(vector.x,0,vector.y).normalized;Vector3 outward=Vector3.Cross(Vector3.up,right);
                    for(int step=0;step<steps;step++)
                    {
                        var mid=Vector2.Lerp(a,b,(step+.5f)/steps);float height=Height(area,mid);bool opening=Opening(mid,area);float first=opening?6.8f:0;
                        for(float y=first;y<height;y+=.55f)Block(masonry,new Vector3(mid.x,y,mid.y)-outward*.025f,right,outward,vector.magnitude/steps-.025f,Mathf.Min(.52f,height-y),.09f);
                        if(opening&&height>6.8f)Box(state.Collision.transform,area.Name+"_LintelProxy",new Vector3(mid.x,(6.8f+height)*.5f,mid.y)+outward*.24f,new Vector3(vector.magnitude/steps,height-6.8f,.55f),Quaternion.LookRotation(outward));
                    }
                }
                // Structural ribs follow the actual analytic vault; they do not occupy the walking plane.
                foreach(float z in new[]{minZ+2,Mathf.Lerp(minZ,maxZ,.5f),maxZ-2})
                {
                    Vector3 previous=default;bool hasPrevious=false;for(float x=minX+.2f;x<maxX;x+=.55f)
                    {var p=new Vector2(x,z);if(!Inside(p,area.Points)||Hole(area,p)){hasPrevious=false;continue;}var next=new Vector3(x,Height(area,p)-.12f,z);if(hasPrevious){var d=next-previous;var side=new Vector3(-d.y,d.x,0).normalized*.11f;var front=Vector3.forward*.13f;ribs.Quad(previous-side-front,next-side-front,next+side-front,previous+side-front);ribs.Quad(previous+side+front,next+side+front,next-side+front,previous-side+front);ribs.Quad(previous-side+front,next-side+front,next-side-front,previous-side-front);}previous=next;hasPrevious=true;}
                }
            }
            foreach(var row in new[]{("DetailedFloorA",floorA,floorMaterial),("DetailedFloorB",floorB,floor),("DetailedMasonry",masonry,stone),("VaultRibs",ribs,stone),("EarthJoints",joints,AssetDatabase.LoadAssetAtPath<Material>(FirstLamentRoomArtAuthor.Art+"/DampEarth.mat"))})
            {if(row.Item2.v.Count>0){row.Item2.Save(row.Item1,state.Presentation.transform,row.Item3);state.Triangles+=row.Item2.t.Count/3;}}
            var sky=new Geo();sky.Quad(new Vector3(-45,19,-20),new Vector3(45,19,-20),new Vector3(45,19,125),new Vector3(-45,19,125));var skyMaterial=new Material(Shader.Find("Universal Render Pipeline/Unlit")){name="OvercastRoofOpenings"};skyMaterial.SetColor("_BaseColor",new Color(.34f,.39f,.35f));AssetDatabase.CreateAsset(skyMaterial,Art+"/OvercastRoofOpenings.mat");var backdrop=sky.Save("RoofOpeningSkyBackdrop",state.Presentation.transform,skyMaterial);backdrop.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
            var lights=All<FirstLamentRoomArt>(scene).Single().VisualRoot.GetComponentsInChildren<Light>(true).Where(l=>l.enabled).ToArray();var positions=new[]{new Vector3(0,5.5f,14),new Vector3(0,5.5f,56),new Vector3(0,6,94)};for(int i=0;i<lights.Length;i++){lights[i].transform.position=positions[i];lights[i].range=i==0?27:22;lights[i].intensity=5;}
            var surface=All<Unity.AI.Navigation.NavMeshSurface>(scene).Single();surface.RemoveData();surface.BuildNavMesh(); // Added lintels preserve the floor but must be reflected in navigation too.
            var old=AssetDatabase.LoadAssetAtPath<UnityEngine.AI.NavMeshData>(Navigation);if(surface.navMeshData!=old){EditorUtility.CopySerialized(surface.navMeshData,old);surface.RemoveData();surface.navMeshData=old;surface.AddData();EditorUtility.SetDirty(old);}
            receipt.triangles=state.Triangles;receipt.roofPanels=state.RoofPanels;AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);Verify(scene);
        }
    }
}
