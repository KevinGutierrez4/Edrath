using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace Edrath.Nivoria
{
    public sealed partial class NivoriaLandscape
    {
        void DungeonRitual(Vector3 p,int id,int room,NivoriaDungeonPresentation view)
        {
            var shader=Resources.Load<Shader>("Nivoria/DungeonExpansion/DungeonRitual");if(shader==null)throw new InvalidOperationException("Dungeon ritual shader missing");
            var mat=new Material(shader){name="DungeonRitual_"+id+"_"+room};mat.SetColor("_Tint",id==0?new Color(.2f,.65f,.85f,.18f):id==1?new Color(.5f,.8f,1,.25f):id==2?new Color(.4f,.7f,1,.22f):new Color(.65f,.4f,1,.22f));mat.SetFloat("_Flow",id==0?3:id==2?-2:1);materials.Add(mat);
            if(id==0){
                // Actual tubular falling streams into a catch basin, with concentric ripples.
                for(int k=0;k<3;k++){float x=7+k*.5f;RitualTube(p,60,.06f,t=>new Vector3(x+Mathf.Sin(t*12+k)*.07f,4*(1-t),-4+t*.7f),mat,view);}
                for(int k=0;k<4;k++){float radius=.7f+k*.55f;RitualTube(p,80,.035f,t=>new Vector3(8+Mathf.Cos(t*Mathf.PI*2)*radius,.16f,-4+Mathf.Sin(t*Mathf.PI*2)*radius),mat,view);}
            }else if(id==1){
                // Two intersecting 3D orbital tracks and a volumetric shaft from the vault.
                for(int k=0;k<3;k++){int n=k;RitualTube(p,128,.045f,t=>{float a=t*Mathf.PI*2;return new Vector3(Mathf.Cos(a)*(2+n*.5f),2.5f+Mathf.Sin(a)*(.4f+n*.5f),Mathf.Sin(a)*(2+n*.5f));},mat,view);}
                RitualCone(p+new Vector3(0,3.1f,6),8,.15f,2.8f,mat,view);
            }else if(id==2){
                // Wide rising cold-current helices stay beside the route instead of hiding its floor.
                for(int k=0;k<3;k++){int n=k;RitualTube(p,180,.12f,t=>{float a=t*Mathf.PI*5+n*2;return new Vector3(8+Mathf.Cos(a)*(1.5f+t),.3f+t*7,-5+Mathf.Sin(a)*(1.5f+t));},mat,view);}
                for(int n=0;n<4;n++)RitualCone(p+new Vector3(-9+n*.5f,0,5),3+n*.6f,.3f,.02f,mat,view);
            }else{
                // Memorial wisps orbit the sepulchre, with a crown of solid spectral needles.
                for(int k=0;k<4;k++){int n=k;RitualTube(p+new Vector3(0,.5f,3),128,.065f,t=>{float a=t*Mathf.PI*3+n*Mathf.PI*.5f;return new Vector3(Mathf.Cos(a)*(1.8f-t*.9f),t*5,Mathf.Sin(a)*(1.8f-t*.9f));},mat,view);}
                for(int n=0;n<9;n++){float a=n*Mathf.PI*2/9;RitualCone(p+new Vector3(Mathf.Cos(a)*3,0,3+Mathf.Sin(a)*3),1.8f+n%3*.5f,.18f,0,mat,view);}
            }
        }
        void RitualTube(Vector3 p,int sections,float radius,Func<float,Vector3> path,Material material,NivoriaDungeonPresentation view)
        {
            const int sides=8;var v=new List<Vector3>();var t=new List<int>();
            for(int i=0;i<=sections;i++){float u=i/(float)sections;var center=path(u);var dir=(path(Mathf.Min(1,u+.001f))-path(Mathf.Max(0,u-.001f))).normalized;var axis=Vector3.Cross(dir,Mathf.Abs(dir.y)<.9f?Vector3.up:Vector3.right).normalized;var other=Vector3.Cross(dir,axis);for(int s=0;s<sides;s++){float a=s*Mathf.PI*2/sides;v.Add(center+(axis*Mathf.Cos(a)+other*Mathf.Sin(a))*radius);if(i<sections){int n=i*sides+s,next=i*sides+(s+1)%sides;t.AddRange(new[]{n,n+sides,next,next,n+sides,next+sides});}}}
            var go=Geometry("DungeonVolumetricFlowTube",p,v.ToArray(),t.ToArray(),material,false);go.AddComponent<NivoriaDynamicGeometry>();var r=go.GetComponent<MeshRenderer>();r.shadowCastingMode=ShadowCastingMode.Off;view.Volume(r);
        }
        void RitualCone(Vector3 p,float height,float bottom,float top,Material material,NivoriaDungeonPresentation view)
        {
            var v=new List<Vector3>();var t=new List<int>();const int sides=48;
            for(int h=0;h<2;h++)for(int i=0;i<sides;i++){float a=i*Mathf.PI*2/sides,r=h==0?bottom:top;v.Add(new Vector3(Mathf.Cos(a)*r,h*height,Mathf.Sin(a)*r));if(h==0){int next=(i+1)%sides;t.AddRange(new[]{i,i+sides,next,next,i+sides,next+sides});}}
            var go=Geometry("DungeonVolumetricLightCone",p,v.ToArray(),t.ToArray(),material,false);go.AddComponent<NivoriaDynamicGeometry>();var renderer=go.GetComponent<MeshRenderer>();renderer.shadowCastingMode=ShadowCastingMode.Off;view.Volume(renderer);
        }
    }
}
