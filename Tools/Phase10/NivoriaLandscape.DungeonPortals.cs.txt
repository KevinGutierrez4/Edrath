using System.Collections.Generic;
using UnityEngine;
namespace Edrath.Nivoria
{
    public sealed partial class NivoriaLandscape
    {
        void DungeonPortal(Vector3 p,float width,Material material)
        {
            // Real arched aperture: the spandrel fills the curved gap up to the vault.
            // Eight metres clear at floor level; the decoration does not narrow the route.
            foreach(int side in new[]{-1,1}){
                Box("ExpeditionPortalCheek",p+new Vector3(side*(width*.25f+2),7,0),new Vector3(width*.5f-4,14,1),material);
                Bevel("ExpeditionCarvedPortalPier",p+new Vector3(side*4.25f,0,-.12f),new Vector3(.5f,6.15f,1.3f),material,false);
                for(int j=0;j<4;j++)Box("ExpeditionPortalPierBand",p+new Vector3(side*4.25f,.8f+j*1.5f,-.1f),new Vector3(.7f,.16f,1.5f),Metal,false);
            }
            var v=new List<Vector3>();var t=new List<int>();const int segments=40;
            for(int i=0;i<=segments;i++){
                float a=i*Mathf.PI/segments,x=Mathf.Cos(a)*4,y=6+Mathf.Sin(a)*4;v.Add(new Vector3(x,y,0));v.Add(new Vector3(x,14,0));
                if(i<segments){int n=i*2;t.AddRange(new[]{n,n+1,n+2,n+2,n+1,n+3});}
            }
            int count=v.Count;v.AddRange(v.ToArray());var front=t.ToArray();for(int i=0;i<front.Length;i+=3)t.AddRange(new[]{front[i+2]+count,front[i+1]+count,front[i]+count});
            Geometry("ExpeditionCurvedPortalSpandrel",p,v.ToArray(),t.ToArray(),material,false);
            for(int i=0;i<24;i++){
                float a=i*Mathf.PI/24,b=(i+1)*Mathf.PI/24;
                Strut("ExpeditionArchVoussoir",p+new Vector3(Mathf.Cos(a)*4.2f,6+Mathf.Sin(a)*4.2f,-.12f),p+new Vector3(Mathf.Cos(b)*4.2f,6+Mathf.Sin(b)*4.2f,-.12f),.42f,material);
            }
        }
    }
}
