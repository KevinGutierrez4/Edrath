using System;
using System.Collections.Generic;
using Edrath.Exploration;
using UnityEngine;
using UnityEngine.Rendering;
namespace Edrath.Atlas
{
    public static class AtlasModuleBatch
    {
        public static Rect[] IllustrationBounds(Texture2D texture)
        {
            if(!texture.isReadable)throw new InvalidOperationException("Atlas module import has not been configured");var pixels=texture.GetPixels32();var bounds=new Rect[24];int cellW=texture.width/6,cellH=texture.height/4;
            for(int row=0;row<4;row++)for(int col=0;col<6;col++){
                int x0=col*cellW,y0=(3-row)*cellH,xmin=x0+cellW,ymin=y0+cellH,xmax=x0,ymax=y0,best=0,bestSeed=-1;var seen=new bool[cellW*cellH];var queue=new Queue<int>();
                // Metadata only: isolate the largest prop component so a neighbour's
                // tiny spill across a grid boundary never becomes a floating fragment.
                for(int start=0;start<seen.Length;start++){
                    int sx=start%cellW,sy=start/cellW;if(seen[start]||pixels[(y0+sy)*texture.width+x0+sx].a<=70)continue;seen[start]=true;queue.Enqueue(start);int count=0,loX=cellW,loY=cellH,hiX=0,hiY=0;
                    while(queue.Count>0){int at=queue.Dequeue(),x=at%cellW,y=at/cellW;count++;loX=Mathf.Min(loX,x);hiX=Mathf.Max(hiX,x);loY=Mathf.Min(loY,y);hiY=Mathf.Max(hiY,y);
                        void Visit(int xx,int yy){if(xx<0||xx>=cellW||yy<0||yy>=cellH)return;int id=yy*cellW+xx;if(seen[id])return;seen[id]=true;if(pixels[(y0+yy)*texture.width+x0+xx].a>70)queue.Enqueue(id);}
                        Visit(x-1,y);Visit(x+1,y);Visit(x,y-1);Visit(x,y+1);
                    }
                    if(count>best){best=count;bestSeed=(y0+sy)*texture.width+x0+sx;xmin=x0+loX;ymin=y0+loY;xmax=x0+hiX;ymax=y0+hiY;}
                }
                // A cell finds the intended connected prop; it must not crop that prop.
                // Continue its flood in the full source image, including overhanging towers.
                // Alpha-separated neighbours still cannot join this component.
                if(bestSeed>=0){
                    var visited=new HashSet<int>();queue.Clear();queue.Enqueue(bestSeed);visited.Add(bestSeed);
                    while(queue.Count>0){int at=queue.Dequeue(),x=at%texture.width,y=at/texture.width;xmin=Math.Min(xmin,x);xmax=Math.Max(xmax,x);ymin=Math.Min(ymin,y);ymax=Math.Max(ymax,y);
                        void VisitGlobal(int xx,int yy){if(xx<0||yy<0||xx>=texture.width||yy>=texture.height)return;int id=yy*texture.width+xx;if(pixels[id].a<=70||!visited.Add(id))return;queue.Enqueue(id);}
                        VisitGlobal(x-1,y);VisitGlobal(x+1,y);VisitGlobal(x,y-1);VisitGlobal(x,y+1);
                    }
                }
                if(xmax<=xmin||ymax<=ymin)throw new InvalidOperationException("Empty illustrated atlas module "+row+":"+col);
                bounds[row*6+col]=new Rect(xmin/(float)texture.width,ymin/(float)texture.height,(xmax-xmin+1f)/texture.width,(ymax-ymin+1f)/texture.height);
            }return bounds;
        }
        public static void Build(AtlasCatalogue catalogue,Transform root,Material material,Texture2D texture)
        {
            var bounds=IllustrationBounds(texture);var rotation=Quaternion.Euler(55.713f,0,0);
            for(int region=0;region<4;region++){
                var r=catalogue.regions[region];var positions=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();var random=new System.Random(78031+region*43);
                void Add(int column,Vector2 at,float width){if(!AtlasRelief.Inside(r,at))return;var rect=bounds[region*6+column];float height=width*rect.height*texture.height/(rect.width*texture.width);var p=AtlasRelief.Point(r,region,at,.25f);int n=positions.Count;positions.Add(p+rotation*new Vector3(-width*.5f,0,0));positions.Add(p+rotation*new Vector3(-width*.5f,height,0));positions.Add(p+rotation*new Vector3(width*.5f,height,0));positions.Add(p+rotation*new Vector3(width*.5f,0,0));uv.Add(new Vector2(rect.xMin,rect.yMin));uv.Add(new Vector2(rect.xMin,rect.yMax));uv.Add(new Vector2(rect.xMax,rect.yMax));uv.Add(new Vector2(rect.xMax,rect.yMin));triangles.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});}
                for(int i=0;i<r.sites.Length;i++){var s=r.sites[i];if(s.kind==AtlasSiteKind.City)Add(i==4?0:1,s.uv,region==0?(i==4?20.6f:16.36f):(i==4?23:12));else if(s.kind==AtlasSiteKind.Dungeon)Add(4,s.uv,s.principal?12:8);}
                Vector2[][] peaks={new[]{new Vector2(.30f,.76f),new Vector2(.48f,.80f),new Vector2(.66f,.82f)},new[]{new Vector2(.28f,.71f),new Vector2(.40f,.76f),new Vector2(.54f,.68f),new Vector2(.65f,.78f),new Vector2(.71f,.47f)},new[]{new Vector2(.24f,.48f),new Vector2(.42f,.72f),new Vector2(.60f,.69f)},new[]{new Vector2(.56f,.63f),new Vector2(.26f,.62f),new Vector2(.77f,.39f)}};
                foreach(var peak in peaks[region])Add(2,peak,region==1?26:region==3?24:20);
                for(int i=0;i<(region==3?75:210);i++){
                    var p=new Vector2(.08f+(float)random.NextDouble()*.84f,.08f+(float)random.NextDouble()*.78f);bool clear=false;foreach(var s in r.sites)if(s.kind<=AtlasSiteKind.City&&Vector2.Distance(p,s.uv)<.08f){clear=true;break;}if(clear||AtlasRelief.Height(region,p)>(region==1?6:5.5f))continue;Add(i%5==0?5:3,p,2.6f+(float)random.NextDouble()*(region==2?5:3.3f));
                }
                var go=new GameObject(r.id+"_illustrated_modules",typeof(MeshFilter),typeof(MeshRenderer));go.layer=AtlasWorldRig.Layer;go.transform.SetParent(root,false);var mesh=new Mesh{name=r.id+"_module_batch",indexFormat=IndexFormat.UInt32};mesh.SetVertices(positions);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);mesh.RecalculateBounds();go.GetComponent<MeshFilter>().sharedMesh=mesh;var renderer=go.GetComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
            }
        }
    }
}
