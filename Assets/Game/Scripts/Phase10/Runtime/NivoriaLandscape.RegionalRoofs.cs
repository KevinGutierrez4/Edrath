using System.Collections.Generic;
using UnityEngine;
namespace Edrath.Nivoria
{
    public static class NivoriaRoofProfiles
    {
        public static float Height(int kind,float x,float z,float halfWidth,bool wing)
        {
            if(kind==1){float nearest=wing?z:Mathf.Min(Mathf.Abs(z-12),Mathf.Abs(z-43),Mathf.Abs(z-75));float radius=wing?halfWidth+.5f:15;float r2=(x*x+nearest*nearest)/(radius*radius);return (wing?10.4f:12.8f)+(wing?6.5f:8)*Mathf.Sqrt(Mathf.Max(0,1-r2));}
            if(kind==2){float arch=Mathf.Sqrt(Mathf.Max(0,1-x*x/(halfWidth*halfWidth)));return (wing?10:11)+arch*(wing?4.2f:6)+Mathf.Sin(z*.41f+x*.57f)*.65f+Mathf.Sin(z*.17f-x*.9f)*.45f;}
            float cell=Mathf.Min(Mathf.Abs(Mathf.Sin(x*Mathf.PI/6)),Mathf.Abs(Mathf.Sin((z+10)*Mathf.PI/8)));
            return (wing?11.5f:16)+(wing?1.2f:1.8f)*Mathf.SmoothStep(0,1,Mathf.Clamp01((cell-.12f)/.22f));
        }
    }
    public sealed partial class NivoriaLandscape
    {
        void RegionalRoofShell(Vector3 off,int kind)=>BuildDistinctRoof(off,kind,17,-10,92,false);
        void RegionalWingRoof(Vector3 p,float radius,float depth,int kind)=>BuildDistinctRoof(p,kind,radius,-depth,depth,true);
        void BuildDistinctRoof(Vector3 off,int kind,float width,float from,float to,bool wing)
        {
            var root=new GameObject((wing?"WingRoof_":"MainRoof_")+kind);root.transform.SetParent(transform,false);int first=transform.childCount;
            var mat=DungeonSurfaceMaterial(kind==2?Ice:Masonry,kind);mat.SetFloat("_Cull",0);
            int columns=kind==2?18:Mathf.CeilToInt(width*2/.65f),rows=kind==2?Mathf.CeilToInt((to-from)/3):Mathf.CeilToInt((to-from)/.7f);
            var vertices=new List<Vector3>();var triangles=new List<int>();
            for(int row=0;row<=rows;row++)for(int col=0;col<=columns;col++){
                float x=Mathf.Lerp(-width,width,col/(float)columns),z=Mathf.Lerp(from,to,row/(float)rows);
                vertices.Add(off+new Vector3(x,NivoriaRoofProfiles.Height(kind,x,z,width,wing),z));
                if(row<rows&&col<columns){int n=row*(columns+1)+col;triangles.AddRange(new[]{n,n+1,n+columns+1,n+1,n+columns+2,n+columns+1});}
            }
            Geometry(kind==1?"AstralDomedRoofShell":kind==2?"FracturedGlacialRoofShell":"CofferedFuneraryRoofShell",Vector3.zero,vertices.ToArray(),triangles.ToArray(),mat,false);
            // Seal to the existing eight-metre walls and end closures, including the flat spandrels.
            foreach(int side in new[]{-1,1})for(int row=0;row<rows;row++){
                float a=Mathf.Lerp(from,to,row/(float)rows),b=Mathf.Lerp(from,to,(row+1)/(float)rows),x=side*width;
                var v=new[]{off+new Vector3(x,8,a),off+new Vector3(x,NivoriaRoofProfiles.Height(kind,x,a,width,wing),a),off+new Vector3(x,8,b),off+new Vector3(x,NivoriaRoofProfiles.Height(kind,x,b,width,wing),b)};
                Geometry("RoofWallSpandrel",Vector3.zero,v,new[]{0,1,2,1,3,2},mat,false);
            }
            foreach(float z in new[]{from,to})for(int col=0;col<columns;col++){
                float a=Mathf.Lerp(-width,width,col/(float)columns),b=Mathf.Lerp(-width,width,(col+1)/(float)columns);
                Geometry("RoofEndTympanum",Vector3.zero,new[]{off+new Vector3(a,wing?Mathf.Min(10,NivoriaRoofProfiles.Height(kind,a,z,width,wing)):8,z),off+new Vector3(b,wing?Mathf.Min(10,NivoriaRoofProfiles.Height(kind,b,z,width,wing)):8,z),off+new Vector3(a,NivoriaRoofProfiles.Height(kind,a,z,width,wing),z),off+new Vector3(b,NivoriaRoofProfiles.Height(kind,b,z,width,wing),z)},new[]{0,2,1,1,2,3},mat,false);
            }
            if(kind==1)AstralRoofRibs(off,width,wing,mat);
            else if(kind==2)GlacialRoofFissures(off,width,from,to,wing,mat);
            else FuneraryRoofCoffers(off,width,from,to,wing,mat);
            for(int i=transform.childCount-1;i>=first;i--)transform.GetChild(i).SetParent(root.transform,true);
        }
        void AstralRoofRibs(Vector3 off,float width,bool wing,Material mat)
        {
            var brass=Mat("RoofAstralBronze",new Color(.42f,.32f,.17f));
            foreach(float centre in wing?new[]{0f}:new[]{12f,43f,75f}){
                float radius=wing?width+.5f:15,spring=wing?10.4f:12.8f,height=wing?6.5f:8;
                for(int rib=0;rib<12;rib++)for(int j=0;j<16;j++){
                    float azimuth=rib*Mathf.PI/6,a=j*Mathf.PI*.5f/16,b=(j+1)*Mathf.PI*.5f/16;
                    Vector3 Point(float angle)=>off+new Vector3(Mathf.Cos(azimuth)*radius*Mathf.Cos(angle),spring+height*Mathf.Sin(angle)-.12f,centre+Mathf.Sin(azimuth)*radius*Mathf.Cos(angle));
                    Strut("AstralDomeRadialRib",Point(a),Point(b),.13f,brass);
                }
                // A substantial central boss makes the radial dome readable from normal play height.
                Crystal("AstralDomeKeystone",off+new Vector3(0,spring+height-.4f,centre),.35f,brass).transform.localRotation=Quaternion.Euler(180,0,0);
            }
        }
        void GlacialRoofFissures(Vector3 off,float width,float from,float to,bool wing,Material mat)
        {
            for(int row=0;row<6;row++){
                float z=Mathf.Lerp(from+3,to-3,row/5f);
                for(int side=-1;side<=1;side+=2){float x=side*(width*.65f+Mathf.Sin(row*2.3f)*1.1f),y=NivoriaRoofProfiles.Height(2,x,z,width,wing);
                    var icicle=Crystal("RoofPressureIcicle",off+new Vector3(x,y-.1f,z),.8f+(row%3)*.35f,mat);icicle.transform.localRotation=Quaternion.Euler(180,row*39,side*13);
                    for(int segment=0;segment<4;segment++){
                        float x1=x-side*segment*1.4f,z1=z+Mathf.Sin(segment*2+row)*.6f,x2=x-side*(segment+1)*1.4f,z2=z+Mathf.Sin((segment+1)*2+row)*.6f;
                        Strut("GlacierRoofCompressionSeam",off+new Vector3(x1,NivoriaRoofProfiles.Height(2,x1,z1,width,wing)-.06f,z1),off+new Vector3(x2,NivoriaRoofProfiles.Height(2,x2,z2,width,wing)-.06f,z2),.09f,Snow);
                    }
                }
            }
        }
        void FuneraryRoofCoffers(Vector3 off,float width,float from,float to,bool wing,Material mat)
        {
            float baseHeight=wing?11.5f:16;
            for(float z=from+2;z<to;z+=8){Box("FuneraryRoofCrossLintel",off+new Vector3(0,baseHeight-.28f,z),new Vector3(width*2,.55f,.65f),mat,false);
                for(float x=-width+3;x<width-1;x+=6){
                    Bevel("CofferedCeilingRosette",off+new Vector3(x,baseHeight-.5f,z+3.5f),new Vector3(.7f,.22f,.7f),Metal,false);
                    foreach(int side in new[]{-1,1})Strut("FuneraryCofferDiagonal",off+new Vector3(x+side*2,baseHeight+.55f,z+1),off+new Vector3(x-side*2,baseHeight+.55f,z+6),.1f,mat);
                }
            }
            for(float x=-width+1;x<=width;x+=6)Box("FuneraryLongitudinalArchitrave",off+new Vector3(x,baseHeight-.18f,(from+to)*.5f),new Vector3(.5f,.36f,to-from),mat,false);
        }
    }
}
