using System.Collections.Generic;
using UnityEngine;
namespace Edrath.Xalkora
{
    public sealed partial class XalkoraMapArt
    {
        public int LandscapeEntrances{get;private set;}
        // Own random stream: added dressing cannot move caches, trees or campaign objects.
        void FinishEntranceLandscape(int dungeon)
        {
            var prior=random;random=new System.Random(711904+dungeon*193);
            int first=transform.childCount,island=dungeon+1;var p=XalkoraArchipelagoLayout.Mouth(dungeon);
            try{
                for(int side=-1;side<=1;side+=2)for(int patch=0;patch<16;patch++){
                    var at=Ground(island,p+new Vector3(side*(15+patch%4*6+Range(-2,2)),0,-38+patch*5));
                    if(XalkoraArchipelagoLayout.PathDistance(island,at)<9||EntranceGroundCut(island,at))continue;
                    float h=Range(.8f,3.3f);var rock=Fit(patch%3==0?"RockCluster":"MossRock",at-Vector3.up*h*.24f,h,Range(0,360));rock.name="EmbeddedEntranceOutcrop";
                    for(int plant=0;plant<4;plant++){
                        var foot=Ground(island,at+new Vector3(Range(-2.7f,2.7f),0,Range(-2.7f,2.7f)));
                        if(XalkoraArchipelagoLayout.PathDistance(island,foot)<7)continue;
                        Canopy(foot+Vector3.up*.07f,18,Range(.6f,1.8f),.25f,plant%3==0?leafLight:leaf);
                        Canopy(foot+Vector3.up*.025f,8,Range(.18f,.42f),.65f,bark);
                        if(dungeon==2)Mushroom(foot,Range(.3f,1.3f),plant%3==0?capBlue:cap);
                    }
                    if(dungeon!=1&&patch%2==0){
                        var path=new Vector3[11];for(int n=0;n<path.Length;n++){
                            float t=n/10f;var q=at+new Vector3(side*(t*6),0,-t*8);
                            path[n]=Ground(island,q)+Vector3.up*(.10f+Mathf.Sin(t*Mathf.PI)*.3f);
                        }RootStrand("BuriedEntranceFeederRoot",path,.32f,bark);
                    }
                }
                // Ground the imported facade with a broad irregular skirt, never a new frame.
                for(int side=-1;side<=1;side+=2)for(int n=0;n<8;n++){
                    var q=Ground(island,p+new Vector3(side*(10+n*1.8f),0,Range(-2.5f,4)));
                    Fit("MossRock",q-Vector3.up*.35f,Range(1.1f,2.8f),Range(0,360));
                    Canopy(q+Vector3.up*.07f,22,Range(.65f,1.3f),.4f,leaf);
                }
                ThresholdDepth(dungeon,p);
                if(dungeon==3)TempleSurfaceHistory(p);
                for(int veil=0;veil<3;veil++)MistVeil(p+new Vector3((veil%2==0?-1:1)*9,.4f+veil*.32f,-14+veil*12),9,5);
                LandscapeEntrances++;
            }finally{random=prior;}
            int last=transform.childCount;var group=new GameObject("EntranceLandscape_"+dungeon);group.transform.SetParent(transform,false);
            for(int n=last-1;n>=first;n--)transform.GetChild(n).SetParent(group.transform,true);
        }
        void ThresholdDepth(int dungeon,Vector3 p)
        {
            var stone=dungeon==3?MatchedTempleStone():roof;
            // Low asymmetric silhouettes reveal depth behind the original facade; middle stays open.
            for(int side=-1;side<=1;side+=2)for(int bay=0;bay<3;bay++){
                var q=p+new Vector3(side*(6.5f+bay*.6f),0,4+bay*5);
                var go=Fit(dungeon==3?"BrokenPillar":"MossRock",q-Vector3.up*.25f,3+bay*.65f,side*(17+bay*29));go.name="ThresholdDepthLandmark";
                if(dungeon!=3)foreach(var r in go.GetComponentsInChildren<Renderer>())r.sharedMaterial=stone;
                if(dungeon==0)RootStrand("BuriedThresholdRoot",new[]{q+Vector3.up*3,q+new Vector3(-side*.5f,.5f,1),q+new Vector3(-side,.02f,3)},.35f,bark);
                if(dungeon==2)Mushroom(q+new Vector3(-side*1.4f,.02f,-1),1+bay*.25f,bay%2==0?cap:capBlue);
            }
            Color glow=dungeon==2?new Color(.34f,.23f,.55f):dungeon==1?new Color(.25f,.55f,.38f):new Color(.64f,.45f,.24f);
            LightAt(p+new Vector3(-4,2.2f,5),glow,3.5f,14);LightAt(p+new Vector3(4,2,13),glow*.8f,2.6f,12);
            for(int n=0;n<9;n++){
                float z=1+n*1.8f;var q=p+new Vector3(Mathf.Sin(n*.8f)*.6f,.035f,z);
                if(dungeon==3)Block("RecessWornFlagstone",q,new Vector3(3.8f,.045f,1.25f),stone,false,Quaternion.Euler(0,Mathf.Sin(n)*4,0));
                else Canopy(q,7,.22f,.75f,bark);
            }
        }
        void OrganicMushroom(Vector3 at,float height,Material material)
        {
            float phase=at.x*.71f+at.z*.29f;var bend=new Vector3(Mathf.Sin(phase)*height*.14f,0,Mathf.Cos(phase*.73f)*height*.11f);
            var stalkPath=new Vector3[9];for(int j=0;j<9;j++){float t=j/8f;stalkPath[j]=at+Vector3.up*(height*.87f*t)+bend*t*t;}
            RootStrand("CurvedOrganicFungalStem",stalkPath,height*.105f,stem);
            int sides=height>4?64:32,rings=height>4?16:10;var v=new List<Vector3>();var uv=new List<Vector2>();var tris=new List<int>();
            var crown=at+bend+Vector3.up*height*.87f;
            float Rim(float a)=>height*.77f*(1+.08f*Mathf.Sin(a*3+phase)+.035f*Mathf.Sin(a*7-phase));
            for(int ring=0;ring<=rings;ring++)for(int s=0;s<=sides;s++){
                float t=ring/(float)rings,a=s*Mathf.PI*2/sides,r=Mathf.Sin(t*Mathf.PI*.5f)*Rim(a);
                v.Add(crown+new Vector3(Mathf.Sin(a)*r,height*(.37f*Mathf.Cos(t*Mathf.PI*.5f)+.025f*Mathf.Sin(a*4+phase)*t*t),Mathf.Cos(a)*r*.87f));
                uv.Add(new Vector2(s/(float)sides,t));if(ring<rings&&s<sides){int n=ring*(sides+1)+s,m=n+sides+1;tris.AddRange(new[]{n,m,n+1,n+1,m,m+1});}
            }
            MeshObject("OrganicScallopedFungalCap",v.ToArray(),tris.ToArray(),uv.ToArray(),null,material);
            // Underside is separate geometry, with radial gills instead of a hollow cap.
            v.Clear();uv.Clear();tris.Clear();v.Add(crown-Vector3.up*height*.025f);uv.Add(Vector2.one*.5f);
            for(int s=0;s<=sides;s++){float a=s*Mathf.PI*2/sides,r=Rim(a)*.99f;v.Add(crown+new Vector3(Mathf.Sin(a)*r,height*(.025f*Mathf.Sin(a*4+phase)-.018f),Mathf.Cos(a)*r*.87f));uv.Add(new Vector2(s/(float)sides,1));if(s<sides)tris.AddRange(new[]{0,s+1,s+2});}
            MeshObject("FungalGillUnderside",v.ToArray(),tris.ToArray(),uv.ToArray(),null,stem);
            if(height>2)for(int g=0;g<28;g++){
                float a=g*Mathf.PI*2/28,r=Rim(a)*.96f;var radial=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a)*.87f);
                RootStrand("RadialFungalGill",new[]{crown+radial*height*.12f-Vector3.up*height*.04f,crown+radial*r*.55f-Vector3.up*height*.055f,crown+radial*r-Vector3.up*height*.035f},height*.008f,stem);
            }
        }
        void TempleSurfaceHistory(Vector3 mouth)
        {
            if(Resources.Load<XalkoraVisualLibrary>("Phase11/TempleCollection/Library")!=null)return; // Sculpted PBR replacement already carries its own relief.
            var model=transform.Find("MonumentalBackdrop_3/XalkoraMonumentalTemple");if(model==null)return;
            // Sample actual imported faces in region coordinates, so ornaments sit on stone.
            var filters=model.GetComponentsInChildren<MeshFilter>();var verts=new List<Vector3>();var faces=new List<int>();
            foreach(var filter in filters){int start=verts.Count;foreach(var v in filter.sharedMesh.vertices)verts.Add(transform.InverseTransformPoint(filter.transform.TransformPoint(v)));foreach(int index in filter.sharedMesh.triangles)faces.Add(start+index);}
            bool Front(float x,float y,out Vector3 hit){float z=float.MaxValue;hit=Vector3.zero;
                for(int n=0;n<faces.Count;n+=3){var a=verts[faces[n]];var b=verts[faces[n+1]];var c=verts[faces[n+2]];float det=(b.y-c.y)*(a.x-c.x)+(c.x-b.x)*(a.y-c.y);if(Mathf.Abs(det)<.01f)continue;float u=((b.y-c.y)*(x-c.x)+(c.x-b.x)*(y-c.y))/det,w=((c.y-a.y)*(x-c.x)+(a.x-c.x)*(y-c.y))/det,t=1-u-w;if(u<0||w<0||t<0)continue;float depth=u*a.z+w*b.z+t*c.z;if(depth<z)z=depth;}
                if(z==float.MaxValue)return false;hit=new Vector3(x,y,z-.10f);return true;
            }
            for(int level=0;level<10;level++)for(int bay=-7;bay<=7;bay++){
                float x=mouth.x+bay*6.5f,y=mouth.y+6+level*6.4f;
                if(Mathf.Abs(bay)<2&&level<6||!Front(x,y,out var q))continue;
                Block("WeatheredTempleReliefTablet",q,new Vector3(2.3f,3,.24f),MatchedTempleStone());
                var points=new[]{q+new Vector3(0,1.15f,-.2f),q+new Vector3(.75f,0,-.2f),q+new Vector3(0,-1.15f,-.2f),q+new Vector3(-.75f,0,-.2f),q+new Vector3(0,1.15f,-.2f)};
                RootStrand("ErodedGeometricStoneRelief",points,.11f,MatchedTempleStone());
                if((bay+level)%3==0){Canopy(q+new Vector3(.8f,1.5f,-.25f),28,.7f,.4f,leaf);Vine(q+new Vector3(.8f,1.2f,-.28f),2.5f+level%3,level*19+bay);}
            }
            for(int side=-1;side<=1;side+=2)for(int root=0;root<5;root++){
                float x=mouth.x+side*(18+root*7);if(!Front(x,mouth.y+17+root*3,out var top))continue;
                var foot=Ground(4,new Vector3(x+side*3,0,top.z-4));var path=new Vector3[15];for(int n=0;n<15;n++){float t=n/14f;path[n]=Vector3.Lerp(top,foot,t)+new Vector3(Mathf.Sin(t*5+root)*.6f,0,-Mathf.Sin(t*Mathf.PI)*.35f);}
                RootStrand("TempleWeatheringClimbingRoot",path,.45f,bark);Canopy(foot,35,1.5f,.5f,leaf);
            }
        }
    }
}
