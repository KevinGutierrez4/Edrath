using System;
using System.Collections.Generic;
using UnityEngine;
namespace Edrath.Nivoria
{
    public sealed partial class NivoriaLandscape
    {
        void BuildTraversableBridgeModel(Vector3 offset)
        {
            var model=new GameObject("Model_PermafrostBridge");model.transform.SetParent(transform,false);
            int first=transform.childCount;
            // The real 6 x 12 m deck and its collision remain owned by the ascent route.
            foreach(int side in new[]{-1,1})
            {
                Box("BridgeLongitudinalUnderbeam",offset+new Vector3(side*2.7f,-.3f,6),new Vector3(.4f,.5f,12),entranceWoodTex,false);
                foreach(float z in new[]{.8f,11.2f})
                {
                    var p=offset+new Vector3(side*4.15f,0,z);
                    Bevel("BridgeSideAnchorFoundation",p+Vector3.down*2.8f,new Vector3(2.2f,3,2.6f),entranceStoneTex,false);
                    Bevel("BridgeSideAnchorPier",p,new Vector3(1.1f,3.8f,1.3f),entranceStoneTex,false);
                    Bevel("BridgeAnchorSnowCapital",p+Vector3.up*3.8f,new Vector3(1.5f,.25f,1.7f),Snow,false);
                    Strut("BridgeSideAnchoredStay",p+Vector3.up*3.7f,offset+new Vector3(side*3.35f,1.2f,6),.11f,Metal);
                }
                Vector3 Cable(float u)=>offset+new Vector3(side*3.35f,3.8f-2.3f*Mathf.Sin(u*Mathf.PI),u*12);
                for(int i=0;i<16;i++)
                {
                    float u=i/16f,v=(i+1)/16f;Strut("BridgeSuspensionCable",Cable(u),Cable(v),.095f,Metal);
                    if(i>0&&i%2==0)Strut("BridgeVerticalHanger",offset+new Vector3(side*3.35f,.15f,u*12),Cable(u),.045f,Metal);
                }
            }
            for(int i=0;i<5;i++)Strut("BridgeUnderdeckCrossBrace",offset+new Vector3(-2.7f,-.45f,1+i*2.3f),offset+new Vector3(2.7f,-.45f,2.5f+i*2.3f),.18f,Wood);
            for(int i=transform.childCount-1;i>=first;i--)transform.GetChild(i).SetParent(model.transform,false);
        }
        void EntranceRearScenery(Transform entrance,int id)
        {
            var holder=new GameObject("RearScenery_"+id);holder.transform.SetParent(entrance,false);int first=transform.childCount;
            // Closed 3D models, behind the architecture; never billboard panels or route collision.
            for(int i=0;i<5;i++)
            {
                float x=(i-2)*16,z=42+(i%2)*8,height=26+(i*7+id*3)%17;
                RearMountainModel(new Vector3(x,-3,z),new Vector3(32,height,25),id*37+i);
            }
            foreach(int side in new[]{-1,1})RearMountainModel(new Vector3(side*25,-2,22),new Vector3(18,18+id*2,24),id*13+side+91);
            if(id==0)RearPrefab("Ship",new Vector3(-17,-2,22),.55f,new Vector3(0,35,-12));
            if(id==1)foreach(int s in new[]{-1,1})RearPrefab("Observatory",new Vector3(s*19,-.5f,24),.4f,new Vector3(0,s*17,0));
            if(id==3)foreach(int s in new[]{-1,1})RearPrefab("Crypt",new Vector3(s*18,-1,23),.42f,new Vector3(0,s*25,0));
            if(id==2)foreach(int s in new[]{-1,1})
            {
                var p=new Vector3(s*16,0,22);DPier(p,7,false);DPier(p+Vector3.forward*7,9,false);
                Strut("RearExpeditionRuinedAqueduct",p+Vector3.up*7,p+new Vector3(0,9,7),.7f,entranceStoneTex);
            }
            for(int i=transform.childCount-1;i>=first;i--)transform.GetChild(i).SetParent(holder.transform,false);
        }
        void AscentRearScenery(Vector3 offset)
        {
            LoadConstructionKit();var holder=new GameObject("AscentRearScenery3D");holder.transform.SetParent(transform,false);int first=transform.childCount;
            for(int i=0;i<4;i++)foreach(int side in new[]{-1,1})
                RearMountainModel(offset+new Vector3(side*(43+i%2*4),-8+i*3,16+i*32),new Vector3(26,34+i%3*8,42),i*17+side+140);
            foreach(int side in new[]{-1,1})RearMountainModel(offset+new Vector3(side*19,5,151),new Vector3(45,51,35),side+170);
            for(int i=transform.childCount-1;i>=first;i--)transform.GetChild(i).SetParent(holder.transform,false);
        }
        void RearPrefab(string key,Vector3 p,float scale,Vector3 rotation)
        {
            var source=Resources.Load<GameObject>("Nivoria/Entrances/Models/"+key);if(source==null)throw new InvalidOperationException("Rear model missing: "+key);
            var go=Instantiate(source,transform,false);go.name="RearModel_"+key;go.transform.localPosition=p;go.transform.localScale=Vector3.one*scale;go.transform.localRotation=Quaternion.Euler(rotation);
            foreach(var c in go.GetComponentsInChildren<Collider>(true)){c.enabled=false;Destroy(c);}
        }
        void RearMountainModel(Vector3 p,Vector3 size,int seed)
        {
            const int nx=48,nz=28;var v=new List<Vector3>();var rock=new List<int>();var snow=new List<int>();
            // An eroded ridge with several offset summits, rather than a cone of latitude rings.
            for(int z=0;z<=nz;z++)for(int x=0;x<=nx;x++)
            {
                float u=x/(float)nx*2-1,w=z/(float)nz*2-1;
                float crest=.17f*Mathf.Sin(u*4+seed)+.08f*Mathf.Cos(u*9+seed*.3f);
                float edge=Mathf.Clamp01(1-Mathf.Pow(Mathf.Abs(u),4));
                float cross=Mathf.Pow(Mathf.Clamp01(1-Mathf.Abs(w-crest)),.8f);
                float profile=.65f+.18f*Mathf.Sin(u*4.2f+seed)+.11f*Mathf.Cos(u*9.3f+seed*.7f);
                float erosion=.055f*Mathf.Sin(u*23+w*7+seed)+.03f*Mathf.Cos(w*31-u*17);
                float height=Mathf.Max(0,edge*cross*(profile+erosion))*size.y;
                v.Add(new Vector3(u*size.x*.5f,height,w*size.z*.5f));
            }
            for(int z=0;z<nz;z++)for(int x=0;x<nx;x++)
            {
                int n=z*(nx+1)+x,k=n+nx+1;int[] faces={n,k,n+1,n+1,k,k+1};
                for(int f=0;f<6;f+=3)
                {
                    var a=v[faces[f]];var b=v[faces[f+1]];var c=v[faces[f+2]];var center=(a+b+c)/3;
                    float line=size.y*(.42f+.065f*Mathf.Sin(center.x*.21f+seed)+.035f*Mathf.Cos(center.z*.4f));
                    float slope=Vector3.Cross(b-a,c-a).normalized.y;
                    var list=center.y>line&&slope>.22f?snow:rock;list.AddRange(new[]{faces[f],faces[f+1],faces[f+2]});
                }
            }
            // Close all four sides below the embedded base.
            var perimeter=new List<int>();for(int x=0;x<=nx;x++)perimeter.Add(x);for(int z=1;z<=nz;z++)perimeter.Add(z*(nx+1)+nx);for(int x=nx-1;x>=0;x--)perimeter.Add(nz*(nx+1)+x);for(int z=nz-1;z>0;z--)perimeter.Add(z*(nx+1));
            int bottom=v.Count;v.Add(new Vector3(0,-2,0));for(int i=0;i<perimeter.Count;i++)rock.AddRange(new[]{bottom,perimeter[(i+1)%perimeter.Count],perimeter[i]});
            Geometry("RearMountainRockModel",p,v.ToArray(),rock.ToArray(),dressingStoneMaterial,false);
            Geometry("RearMountainSnowModel",p,v.ToArray(),snow.ToArray(),dressingSnowMaterial,false);
        }
    }
}
