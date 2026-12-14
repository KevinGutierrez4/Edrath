using UnityEngine;
namespace Edrath.Enemies
{
    // All vertices describe actual spatial solids; no sprite, texture atlas or facing-camera quad.
    public static class EnemyStatusGeometry3D
    {
        public static void Build(EnemyAbilityGeometry3D b,int id,float p,Color color,Matrix4x4? localToWorld=null)
        {
            b.Clear();p=Mathf.Clamp01(p);color.a*=Mathf.Clamp01((1-p)*3);
            Vector3 P(Vector3 v)=>localToWorld.HasValue?localToWorld.Value.MultiplyPoint3x4(v):v;
            Vector3 D(Vector3 v)=>localToWorld.HasValue?localToWorld.Value.MultiplyVector(v):v;
            Vector3 up=Vector3.up,c=up*.9f;
            void Rod(Vector3 a,Vector3 z,float r=.06f)=>b.Segment(P(a),P(z),r,r*.45f,color,5);
            void Crystal(Vector3 at,Vector3 axis,float h=.5f,float r=.12f)=>b.Crystal(P(at),D(axis),h,r,p*80,color);
            void Loop(Vector3 center,float radius,Quaternion rotation,int segments=12)
            {for(int i=0;i<segments;i++){float a=i*Mathf.PI*2/segments,z=(i+1)*Mathf.PI*2/segments;Rod(center+rotation*new Vector3(Mathf.Cos(a)*radius,Mathf.Sin(a)*radius,0),center+rotation*new Vector3(Mathf.Cos(z)*radius,Mathf.Sin(z)*radius,0),.035f);}}
            switch(id)
            {
                case 0: // armor fragments and vertical sound fronts, not a flat ground ring
                    for(int i=0;i<3;i++)Loop(c+Vector3.forward*(.15f+p*3+i*.35f),.35f+p*(1+i*.2f),Quaternion.identity);
                    for(int i=0;i<4;i++)Crystal(c+Quaternion.Euler(0,i*90,0)*Vector3.forward*(.3f+p*.4f),up,.35f,.16f);break;
                case 1:case 6:
                    for(int i=0;i<(id==1?4:6);i++){var d=Quaternion.Euler(0,i*(id==1?90:60),0)*Vector3.forward;var baseAt=d*.7f;var tip=baseAt+up*(.5f+p*1.4f);Rod(baseAt,tip,.13f);Rod(tip,tip-d*.4f+up*.25f,.08f);if(id==6)Rod(tip,tip+d*.3f+up*.2f,.07f);}break;
                case 2:case 8:
                    for(int i=0;i<(id==2?26:36);i++){float a=i*2.39996f+p*2;var at=new Vector3(Mathf.Cos(a),Mathf.Sin(i*1.7f)*.5f,Mathf.Sin(a))*(.25f+p*1.1f)+up*(.7f+p*.4f);Crystal(at,up,.09f+(i%3)*.04f,.07f);}if(id==8)b.Dome(P(c),.5f+p*.5f,.7f,color,1,12,4);break;
                case 3:
                    for(int i=0;i<5;i++){var d=Quaternion.Euler(0,i*72,0)*Vector3.forward;Rod(d*.9f,d*.4f+up*1.5f,.08f);Crystal(d*.5f+up,.05f*d+up,.45f,.1f);}break;
                case 4:
                    for(int i=0;i<12;i++){float a=i*.65f+p*6;var at=new Vector3(Mathf.Cos(a)*.6f,i*.1f,Mathf.Sin(a)*.6f);Crystal(at,new Vector3(-Mathf.Sin(a),.2f,Mathf.Cos(a)),.35f,.13f);}break;
                case 5:
                    for(int i=0;i<16;i++){float a=i*2.4f;float fall=Mathf.Repeat(p*2+i*.14f,1);var at=new Vector3(Mathf.Cos(a)*.55f,1.8f-fall*1.7f,Mathf.Sin(a)*.55f);b.Dome(P(at),.08f,.17f,color,0,6,3);Rod(at,at+up*.22f,.035f);}break;
                case 7:
                    for(int i=0;i<5;i++){float a=i*Mathf.PI*2/5;var at=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*.65f;Rod(at,at+up*1.6f,.02f);Rod(at+up*1.6f,-at+up*.4f,.02f);}Loop(c,.65f,Quaternion.Euler(90,0,0));break;
                case 9:
                    for(int s=-1;s<=1;s+=2)for(int i=0;i<4;i++){var at=c+new Vector3(s*(.15f+i*.2f),i*.25f,0);Rod(at,at+new Vector3(s*.25f,.3f,0),.07f);Rod(at,at+Vector3.forward*.3f+up*.25f,.035f);}break;
                case 10:
                    for(int i=0;i<18;i++){float q=Mathf.Repeat(p+i*.067f,1);float a=i*2.4f;var at=new Vector3(Mathf.Cos(a)*q*.6f,.8f+Mathf.Sin(a)*q*.5f,q*2);Crystal(at,Vector3.forward,.25f,.06f);}break;
                case 11:
                    for(int i=0;i<3;i++)Loop(c+up*(i-1)*.35f+Vector3.right*(i-1)*.2f,.22f,Quaternion.Euler(0,i*90,20));for(int i=0;i<6;i++)Crystal(c+Quaternion.Euler(0,i*60,0)*Vector3.forward*(.4f+p*.3f),up,.3f,.07f);break;
                case 12:
                    for(int arm=0;arm<3;arm++)for(int i=0;i<9;i++){float a=i*.4f+arm*2.1f+p*2;var at=new Vector3(Mathf.Sin(a)*.5f,i*.18f,Mathf.Cos(a)*.5f);Rod(at,at+new Vector3(.08f,.18f,.04f),.045f);}break;
                case 13:
                    for(int i=0;i<8;i++){var d=Quaternion.Euler(0,i*45,0)*Vector3.forward;Crystal(d*(.25f+p*.8f),d+up*.6f,.65f,.12f);}break;
                case 14:
                    for(int i=0;i<6;i++){var d=Quaternion.Euler(0,i*60,0)*Vector3.forward;var mid=d*(.3f+p*.6f)+up*.05f;Rod(Vector3.zero,mid,.045f);Rod(mid,mid+d*.5f+Vector3.Cross(d,up)*.2f,.025f);Crystal(mid,up,.3f,.08f);}break;
                case 15:
                    for(int i=0;i<6;i++){var d=Quaternion.Euler(0,i*60,0)*Vector3.right;Rod(c,c+d*.85f,.045f);for(int j=1;j<3;j++){var at=c+d*j*.28f;Rod(at,at+d*.12f+up*.18f,.025f);Rod(at,at+d*.12f-up*.18f,.025f);}}break;
                case 16:
                    Rod(c-up*.5f,c+up*.6f,.08f);Rod(c+up*.15f-Vector3.right*.4f,c+up*.15f+Vector3.right*.4f,.06f);for(int s=-1;s<=1;s+=2){Rod(c-up*.5f,c+Vector3.right*s*.55f-up*.25f,.06f);Crystal(c+Vector3.right*s*.55f-up*.25f,up,.3f,.08f);}for(int i=0;i<3;i++)Loop(c+up*(.8f+i*.25f),.13f,Quaternion.Euler(0,i*90,0));break;
                case 17:
                    for(int i=0;i<7;i++){var d=Quaternion.AngleAxis(i*360f/7,Vector3.forward)*Vector3.up;Crystal(c,d,.9f,.12f);}Loop(c,.9f,Quaternion.Euler(55,p*90,0));break;
                case 18:
                    for(int i=0;i<10;i++){float a=i*Mathf.PI*2/10;var at=c+new Vector3(Mathf.Cos(a)*.75f,Mathf.Sin(a)*.65f,0);Crystal(at,(c-at).normalized,.5f,.12f);}for(int i=0;i<6;i++)Crystal(new Vector3(Mathf.Sin(i)*.9f,.05f,Mathf.Cos(i)*.9f),up,.5f,.15f);break;
                case 19:
                    Loop(c,.65f,Quaternion.Euler(90,0,0));for(int i=0;i<7;i++){var at=c+Quaternion.Euler(0,i*360f/7,0)*Vector3.forward*.65f;Crystal(at,up,.3f+(i%2)*.35f,.12f);}for(int i=-1;i<=1;i++)Crystal(new Vector3(i*.5f,2-p*1.2f,.2f),Vector3.down,.9f,.09f);break;
                default:throw new System.ArgumentOutOfRangeException(nameof(id));
            }
        }
    }
}
