using System;
using System.Collections.Generic;
using Edrath.Exploration;
using UnityEngine;
namespace Edrath.Atlas
{
    public static class AtlasRelief
    {
        public const float Width=118,Depth=78;
        const float SurfaceEdge=1.3f;
        static float EdgeSquared(Vector2 a,Vector2 b){var d=a-b;return d.x*d.x*Width*Width+d.y*d.y*Depth*Depth;}
        public static bool Inside(AtlasRegion region,Vector2 uv)
        {bool inside=false;for(int i=0,j=region.coast.Length-1;i<region.coast.Length;j=i++){var a=region.coast[i];var b=region.coast[j];if((a.y>uv.y)!=(b.y>uv.y)&&uv.x<(b.x-a.x)*(uv.y-a.y)/(b.y-a.y)+a.x)inside=!inside;}return inside;}
        public static float Height(int region,Vector2 uv)
        {
            float rim=Mathf.SmoothStep(0,1,Mathf.Clamp01((.49f-Vector2.Distance(uv,Vector2.one*.5f))*12));
            float ridge=0;switch(region){
                case 0:ridge=Peak(uv,.64f,.72f,.13f)*7+Peak(uv,.36f,.71f,.1f)*4;break;
                case 1:ridge=Peak(uv,.53f,.62f,.13f)*15+Peak(uv,.72f,.78f,.12f)*12+Peak(uv,.30f,.65f,.10f)*10+Peak(uv,.64f,.32f,.09f)*6;break;
                case 2:ridge=Peak(uv,.53f,.68f,.16f)*6+Peak(uv,.24f,.48f,.13f)*4;break;
                case 3:float d=Vector2.Distance(uv,new Vector2(.56f,.65f));ridge=12*Mathf.Exp(-d*d/.014f)-4*Mathf.Exp(-d*d/.0009f)+Peak(uv,.24f,.62f,.1f)*8+Peak(uv,.76f,.4f,.12f)*7;break;
            }
            return .8f+rim*(.6f+ridge+Mathf.PerlinNoise(uv.x*13+region*7,uv.y*13)*1.5f);
        }
        static float Peak(Vector2 uv,float x,float y,float spread){float d=(uv-new Vector2(x,y)).sqrMagnitude;return Mathf.Exp(-d/(spread*spread));}
        public static Vector3 Point(AtlasRegion region,int index,Vector2 uv,float lift=0)=>new Vector3(region.worldCentre.x+(uv.x-.5f)*Width,Height(index,uv)+lift,region.worldCentre.y+(uv.y-.5f)*Depth);
        public static void Build(AtlasRegion region,int index,Transform root,Material material,int layer)
        {
            var land=new AtlasGeometry();var sea=new AtlasGeometry();const int cells=88;
            Color[] low={Hex("47533c"),Hex("9aaeb5"),Hex("50643b"),Hex("51413c")};Color[] high={Hex("6e7464"),Hex("eff3ef"),Hex("75805a"),Hex("2d3235")};
            void Surface(Vector2 a,Vector2 b,Vector2 c,int depth){float ab=EdgeSquared(a,b),bc=EdgeSquared(b,c),ca=EdgeSquared(c,a);if(Mathf.Max(ab,Mathf.Max(bc,ca))>SurfaceEdge*SurfaceEdge){if(depth==0)throw new ArgumentException("Cartographic surface precision budget exceeded");if(ab>=bc&&ab>=ca){var mid=(a+b)*.5f;Surface(a,mid,c,depth-1);Surface(mid,b,c,depth-1);}else if(bc>=ca){var mid=(b+c)*.5f;Surface(a,b,mid,depth-1);Surface(a,mid,c,depth-1);}else{var mid=(c+a)*.5f;Surface(a,b,mid,depth-1);Surface(mid,b,c,depth-1);}return;}var uv=(a+b+c)/3;float height=Height(index,uv);var color=Color.Lerp(low[index],high[index],Mathf.Clamp01((height-2)/(index==1?9:7)));color*=.88f+Mathf.PerlinNoise(uv.x*cells*.26f+index*22,uv.y*cells*.26f)*.24f;land.Triangle(Point(region,index,a),Point(region,index,b),Point(region,index,c),color);}
            foreach(var tri in Triangulate(region.coast))Surface(region.coast[tri.x],region.coast[tri.y],region.coast[tri.z],24);
            // Shoreline is a continuous independent ribbon; land does not become a flat image.
            for(int i=0;i<region.coast.Length;i++){
                var uv=region.coast[i];var next=region.coast[(i+1)%region.coast.Length];var outA=Vector2.LerpUnclamped(Vector2.one*.5f,uv,1.025f);var outB=Vector2.LerpUnclamped(Vector2.one*.5f,next,1.025f);
                Vector3 P(Vector2 v)=>new Vector3(region.worldCentre.x+(v.x-.5f)*Width,.77f,region.worldCentre.y+(v.y-.5f)*Depth);
                sea.Quad(P(outA),P(outB),P(next),P(uv),index==1?Hex("b6d5d6"):Hex("58736d"));
                int segments=Mathf.NextPowerOfTwo(Mathf.Max(1,Mathf.CeilToInt(Mathf.Sqrt(EdgeSquared(uv,next))/SurfaceEdge)));
                for(int step=0;step<segments;step++){
                    var a=Vector2.Lerp(uv,next,step/(float)segments);var b=Vector2.Lerp(uv,next,(step+1f)/segments);var topA=Point(region,index,a);var topB=Point(region,index,b);var footA=topA;footA.y=.6f;var footB=topB;footB.y=.6f;land.Quad(footB,topB,topA,footA,index==1?Hex("829b9e"):index==3?Hex("403837"):Hex("6c6b58"));
                }
            }
            land.Finish(region.id+"_relief",root,material,layer);sea.Finish(region.id+"_coast",root,material,layer);
            BuildDetails(region,index,root,material,layer);
        }
        // Ear-clipped polygon preserves the exact coast. Centre-tested grid squares
        // previously left gaps between the land and the continuous shore ribbon.
        static List<Vector3Int> Triangulate(Vector2[] polygon)
        {
            var remaining=new List<int>();float area=0;for(int i=0;i<polygon.Length;i++){remaining.Add(i);var a=polygon[i];var b=polygon[(i+1)%polygon.Length];area+=a.x*b.y-b.x*a.y;}if(area>0)remaining.Reverse();var result=new List<Vector3Int>();
            float Cross(Vector2 a,Vector2 b,Vector2 c)=>(b.x-a.x)*(c.y-a.y)-(b.y-a.y)*(c.x-a.x);
            int guard=polygon.Length*polygon.Length;
            while(remaining.Count>3&&guard-->0){bool removed=false;for(int i=0;i<remaining.Count;i++){int a=remaining[(i+remaining.Count-1)%remaining.Count],b=remaining[i],c=remaining[(i+1)%remaining.Count];if(Cross(polygon[a],polygon[b],polygon[c])>=-1e-8f)continue;bool occupied=false;foreach(int p in remaining){if(p==a||p==b||p==c)continue;if(Cross(polygon[a],polygon[b],polygon[p])<=1e-8f&&Cross(polygon[b],polygon[c],polygon[p])<=1e-8f&&Cross(polygon[c],polygon[a],polygon[p])<=1e-8f){occupied=true;break;}}if(occupied)continue;result.Add(new Vector3Int(a,b,c));remaining.RemoveAt(i);removed=true;break;}if(!removed)throw new ArgumentException("Non-simple cartographic coastline");}
            if(remaining.Count!=3)throw new ArgumentException("Coast triangulation did not finish");result.Add(new Vector3Int(remaining[0],remaining[1],remaining[2]));return result;
        }
        static void BuildDetails(AtlasRegion r,int index,Transform root,Material material,int layer)
        {
            var roads=new AtlasGeometry();var rivers=new AtlasGeometry();var forest=new AtlasGeometry();var architecture=new AtlasGeometry();var random=new System.Random(8319+index*431);
            float Next()=> (float)random.NextDouble();
            // Dendritic waterways are raised ribbons over the relief, not baked into a background.
            Vector2[][] flows={new[]{new Vector2(.70f,.95f),new Vector2(.66f,.8f),new Vector2(.63f,.63f),new Vector2(.52f,.49f),new Vector2(.40f,.34f),new Vector2(.34f,.25f),new Vector2(.43f,.12f),new Vector2(.40f,.03f)},new[]{new Vector2(.80f,.86f),new Vector2(.69f,.63f),new Vector2(.54f,.5f),new Vector2(.43f,.4f),new Vector2(.32f,.22f),new Vector2(.37f,.07f)},new[]{new Vector2(.78f,.9f),new Vector2(.67f,.75f),new Vector2(.6f,.58f),new Vector2(.42f,.49f),new Vector2(.35f,.31f),new Vector2(.24f,.18f),new Vector2(.22f,.04f)},new[]{new Vector2(.56f,.65f),new Vector2(.62f,.53f),new Vector2(.55f,.41f),new Vector2(.58f,.26f),new Vector2(.70f,.15f),new Vector2(.73f,.07f)}};
            for(int branch=0;branch<3;branch++){
                var points=new List<Vector2>(flows[index]);if(branch>0){points=new List<Vector2>{new Vector2(branch==1?.20f:.88f,.69f),new Vector2(branch==1?.31f:.80f,.59f),flows[index][2]};}
                for(int segment=0;segment<points.Count-1;segment++){
                    var a=points[Mathf.Max(0,segment-1)];var b=points[segment];var c=points[segment+1];var d=points[Mathf.Min(points.Count-1,segment+2)];var previous=b;
                    for(int s=1;s<=20;s++){float t=s/20f;var uv=.5f*((2*b)+(-a+c)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t*t*t);Ribbon(r,index,rivers,previous,uv,branch==0?.0038f:.002f,index==3?Hex("e66c32"):index==1?Hex("7eb7be"):Hex("668f8a"));previous=uv;}
                }
            }
            var centre=r.sites[4].uv;
            if(index==1)foreach(var route in NivoriaAtlasLayout.RoutesUV)for(int segment=1;segment<route.Length;segment++){var a=route[segment-1];var b=route[segment];int steps=Mathf.Max(4,Mathf.CeilToInt(Vector2.Distance(a,b)*100));for(int k=1;k<=steps;k++)Ribbon(r,index,roads,Vector2.Lerp(a,b,(k-1f)/steps),Vector2.Lerp(a,b,k/(float)steps),.004f,Hex("a5946a"));}
            foreach(var site in r.sites){if(site.kind!=AtlasSiteKind.Dungeon&&site.kind!=AtlasSiteKind.City)continue;if(index!=1){var prev=centre;for(int k=1;k<=40;k++){float t=k/40f;var uv=Vector2.Lerp(centre,site.uv,t)+new Vector2(Mathf.Sin(t*Mathf.PI*2)*.012f,Mathf.Sin(t*Mathf.PI)*.018f);Ribbon(r,index,roads,prev,uv,.004f,Hex("a5946a"));prev=uv;}}
                if(site.kind==AtlasSiteKind.City)City(r,index,site,architecture,site==r.sites[4]);else Dungeon(r,index,site,architecture);
            }
            // Existing F7 routes are calibrated from their actual metre-based layout,
            // separately from the approved continental cartographic routes.
            // Only regional roads are painted; the prototype clearing is forest floor.
            for(int n=0;n<(index==3?380:1600);n++){
                var uv=new Vector2(.06f+Next()*.88f,.07f+Next()*.86f);if(!Inside(r,uv)||Height(index,uv)>(index==1?7:6))continue;
                bool clear=false;foreach(var site in r.sites)if(site.kind<=AtlasSiteKind.City&&Vector2.Distance(site.uv,uv)<.05f){clear=true;break;}if(clear)continue;
                var p=Point(r,index,uv);float size=.35f+Next()*.65f;
                if(index==3){forest.Cone(p,size*.65f,size*2,Hex("373335"),5);continue;}
                forest.Box(p+Vector3.up*size*.7f,new Vector3(.12f,size*1.4f,.12f),Hex("514239"));
                if(index==0){forest.Cone(p+Vector3.up*size*.5f,size*.65f,size*1.3f,Color.Lerp(Hex("273b31"),Hex("687046"),Next()),5);if(n%4==0)forest.Box(p+Vector3.up*size,new Vector3(size*1.25f,.1f,.1f),Hex("584c3b"),n*17);}
                else if(index==1){forest.Cone(p+Vector3.up*size*.3f,size*.65f,size*1.8f,Hex("3d6261"));forest.Cone(p+Vector3.up*size*.7f,size*.48f,size*1.4f,Hex("d1ded9"));}
                else{forest.Cone(p+Vector3.up*size*.6f,size,size*.9f,Color.Lerp(Hex("263f30"),Hex("7c8850"),Next()),7);forest.Cone(p+Vector3.up*size*1.05f,size*.7f,size*.6f,Hex("526d38"),7);}
            }
            roads.Finish(r.id+"_roads",root,material,layer);rivers.Finish(r.id+"_rivers",root,material,layer);forest.Finish(r.id+"_vegetation",root,material,layer);architecture.Finish(r.id+"_settlements_and_ruins",root,material,layer);
        }
        static void Ribbon(AtlasRegion r,int index,AtlasGeometry mesh,Vector2 a,Vector2 b,float halfWidth,Color color)
        {if(!Inside(r,a)||!Inside(r,b)||(a-b).sqrMagnitude<.000001f)return;var n=new Vector2(-(b-a).y,(b-a).x).normalized*halfWidth;mesh.Quad(Point(r,index,a-n,.14f),Point(r,index,a+n,.14f),Point(r,index,b+n,.14f),Point(r,index,b-n,.14f),color);}
        static void City(AtlasRegion r,int index,AtlasSite site,AtlasGeometry mesh,bool large)
        {
            Vector3 p=Point(r,index,site.uv,.3f);float scale=large?1:.60f;Color stone=index==1?Hex("b3c4ca"):index==2?Hex("a2976d"):index==3?Hex("514442"):Hex("a39477");Color roof=index==1?Hex("627d8c"):index==2?Hex("697a46"):index==3?Hex("663e31"):Hex("625147");
            // Distinct districts and masonry at cartographic scale; not a claim of gameplay interiors.
            for(int row=-3;row<=3;row++)for(int col=-4;col<=4;col++){
                if(row==0||col==0||col*col+row*row>24)continue;float yaw=(row<0?12:-8)+col*3;var pos=p+new Vector3(col*1.10f,0,row*1.22f)*scale;
                float h=(.75f+(col*row&3)*.17f)*scale;mesh.Box(pos+Vector3.up*h*.5f,new Vector3(.76f*scale,h,.93f*scale),stone,yaw);
                if(index==2){mesh.Box(pos+Vector3.up*(h+.13f*scale),new Vector3(.9f,.24f,1)*scale,roof,yaw);}else mesh.Roof(pos+Vector3.up*h,.93f*scale,1.06f*scale,.60f*scale,roof,yaw);
                mesh.Box(pos+new Vector3(0,h*.55f,-.475f*scale),new Vector3(.14f,.28f,.03f)*scale,Hex("292f2d"),yaw);
            }
            mesh.Box(p+Vector3.up*.10f,new Vector3(2.3f,.2f,2.4f)*scale,Hex("b3a180"));
            var keep=p+new Vector3(.3f,0,3)*scale;mesh.Box(keep+Vector3.up*1.5f*scale,new Vector3(2.1f,3,1.7f)*scale,stone);mesh.Roof(keep+Vector3.up*3*scale,2.5f*scale,2*scale,1.5f*scale,roof);
            for(int t=0;t<12;t++){
                float a=t*Mathf.PI*2/12,b=(t+1)*Mathf.PI*2/12;var c=p+new Vector3(Mathf.Cos(a)*5.8f,0,Mathf.Sin(a)*5.1f)*scale;var next=p+new Vector3(Mathf.Cos(b)*5.8f,0,Mathf.Sin(b)*5.1f)*scale;
                if(t!=8){var mid=(c+next)*.5f;float length=Vector3.Distance(c,next);mesh.Box(mid+Vector3.up*.55f*scale,new Vector3(.32f*scale,1.1f*scale,length),stone,Quaternion.LookRotation(next-c).eulerAngles.y);}
                mesh.Box(c+Vector3.up*.9f*scale,new Vector3(.85f,1.8f,.85f)*scale,stone);if(index!=2)mesh.Cone(c+Vector3.up*1.8f*scale,.64f*scale,.8f*scale,roof,4);
                else for(int step=0;step<3;step++)mesh.Box(c+Vector3.up*(1.8f+step*.2f)*scale,new Vector3(.9f-step*.2f,.2f,.9f-step*.2f)*scale,roof);
            }
        }
        static void Dungeon(AtlasRegion r,int index,AtlasSite site,AtlasGeometry mesh)
        {
            var p=Point(r,index,site.uv,.1f);var stone=index==1?Hex("c4d0d1"):index==2?Hex("8f9570"):index==3?Hex("5c4540"):Hex("8e8b75");float s=site.principal?1.7f:1;
            mesh.Box(p+Vector3.up*.3f,new Vector3(3,.6f,2.8f)*s,stone);mesh.Box(p+Vector3.up*1.3f*s,new Vector3(1.8f,2,1.4f)*s,stone);mesh.Roof(p+Vector3.up*2.3f*s,2.2f*s,1.8f*s,1*s,index==3?Hex("933f27"):Hex("555e53"));
            for(int j=-1;j<=1;j+=2){mesh.Box(p+new Vector3(j*1.2f,1.4f,-.3f)*s,new Vector3(.55f,2.8f,.7f)*s,stone);mesh.Cone(p+new Vector3(j*1.2f,2.8f,-.3f)*s,.5f*s,1.1f*s,Hex("514d42"),4);}
            mesh.Box(p+new Vector3(0,1,-.73f)*s,new Vector3(.6f,1.4f,.06f)*s,Hex("222d2c"));
        }
        public static Color Hex(string hex){ColorUtility.TryParseHtmlString("#"+hex,out var c);return c;}
    }
}
