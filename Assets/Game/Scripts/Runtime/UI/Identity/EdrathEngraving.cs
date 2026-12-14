using UnityEngine;
using UnityEngine.UI;
namespace Edrath.UI
{
    // Original woodcut-style UI illustrations, expressed as filled geometry at any DPI.
    // 0 satchel; 1 roots; 2 grove; 3 crypt; 4 antlers; 5 compass;
    // 6 potion; 7 blade; 8 armour; 9 relic; 10 scroll; 11 coin; 12 crystal.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class EdrathEngraving:MaskableGraphic
    {
        public int Kind;public bool Medallion=true;public Color Accent=new Color32(183,157,104,255);
        VertexHelper mesh;Vector2 center;float scale;
        static readonly Color Ink=new Color32(17,25,26,255),Bronze=new Color32(91,74,48,255),Bone=new Color32(211,195,150,255),Leaf=new Color32(95,119,91,255);
        public static EdrathEngraving Create(Transform parent,string id,int kind,float x,float y,float w,float h,bool medallion=true)
        {var r=EdrathUiTheme.Fill(parent,id);EdrathPanelStyle.Place(r,x,y,w,h);var g=r.gameObject.AddComponent<EdrathEngraving>();g.Kind=kind;g.Medallion=medallion;g.raycastTarget=false;return g;}
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();mesh=vh;var rect=GetPixelAdjustedRect();scale=Mathf.Min(rect.width,rect.height);center=rect.center;if(scale<2)return;
            if(Medallion)
            {
                Disc(Vector2.down*.025f,.485f,new Color(0,0,0,.55f));Disc(Vector2.zero,.46f,Bronze);Disc(Vector2.up*.006f,.443f,Accent);Disc(Vector2.zero,.424f,Ink);
                for(int i=0;i<36;i++){float a=i*Mathf.PI/18;var p=new Vector2(Mathf.Cos(a),Mathf.Sin(a))*.397f;Line(p,p*.95f,.006f,new Color(.64f,.55f,.36f,.6f));}
                for(int i=0;i<4;i++){float a=i*Mathf.PI*.5f;Disc(new Vector2(Mathf.Cos(a),Mathf.Sin(a))*.448f,.014f,Bone);}
            }
            switch(Kind)
            {
                case 0:Satchel();break;case 1:Gate();break;case 2:Grove();break;case 3:Crypt();break;case 4:Antlers();break;case 5:Compass();break;
                case 14:Lyre();break;case 15:Keys();break;case 16:Pad();break;case 17:Eye();break;case 13:break;case 6:Potion();break;case 7:Blade();break;case 8:Armour();break;case 10:Scroll();break;case 11:Coin();break;case 12:Crystal();break;
                default:Relic();break;
            }
        }
        Vector2 P(Vector2 p)=>center+p*scale;
        Color C(Color c)=>c*color;
        void Poly(Color c,params Vector2[] points)
        {
            if(points.Length<3)return;int n=mesh.currentVertCount;foreach(var p in points)mesh.AddVert(P(p),C(c),Vector2.zero);for(int i=1;i<points.Length-1;i++)mesh.AddTriangle(n,n+i,n+i+1);
        }
        void Box(float x,float y,float w,float h,Color c)=>Poly(c,new Vector2(x,y),new Vector2(x,y+h),new Vector2(x+w,y+h),new Vector2(x+w,y));
        void Disc(Vector2 p,float r,Color c)
        {int n=mesh.currentVertCount;mesh.AddVert(P(p),C(c),Vector2.zero);for(int i=0;i<=48;i++){float a=i*Mathf.PI/24;mesh.AddVert(P(p+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r),C(c),Vector2.zero);if(i>0)mesh.AddTriangle(n,n+i,n+i+1);}}
        void Line(Vector2 a,Vector2 b,float width,Color c)
        {var d=(b-a).normalized;var n=new Vector2(-d.y,d.x)*width*.5f;Poly(c,a-n,a+n,b+n,b-n);}
        void Arc(Vector2 p,float r,float from,float to,float width,Color c)
        {var last=p+new Vector2(Mathf.Cos(from),Mathf.Sin(from))*r;for(int i=1;i<=28;i++){float a=Mathf.Lerp(from,to,i/28f);var next=p+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r;Line(last,next,width,c);last=next;}}
        void Lyre(){
            for(int i=-2;i<=2;i++)Line(new(i*.061f,-.17f),new(i*.061f,.18f),.009f,Bone);
            Line(new(-.21f,.18f),new(.21f,.18f),.034f,Accent);
            Arc(new(0,-.04f),.18f,Mathf.PI,Mathf.PI*2,.05f,Bronze);
            for(int s=-1;s<=1;s+=2){
                Line(new(s*.18f,-.04f),new(s*.24f,.25f),.045f,Accent);
                Disc(new(s*.24f,.25f),.035f,Bone);
            }
            Box(-.11f,-.25f,.22f,.06f,Accent);
        }
        void Keys(){
            Box(-.31f,-.17f,.62f,.34f,Bronze);Box(-.29f,-.15f,.58f,.30f,Ink);
            for(int j=0;j<3;j++)for(int i=0;i<6;i++)Box(-.267f+i*.091f,.066f-j*.089f,.073f,.069f,(i==2||j==1&&i==3)?Bone:Accent);
        }
        void Pad(){
            for(int s=-1;s<=1;s+=2){
                Disc(new(s*.18f,.04f),.14f,Bronze);
                Line(new(s*.19f,.04f),new(s*.246f,-.15f),.17f,Bronze);
                Disc(new(s*.246f,-.15f),.085f,Bronze);
                Disc(new(s*.18f,.04f),.113f,Ink);
                Disc(new(s*.064f,-.084f),.045f,Accent);
            }
            Box(-.086f,-.044f,.172f,.154f,Bronze);
            Box(-.252f,.021f,.144f,.038f,Bone);Box(-.199f,-.032f,.038f,.144f,Bone);
            for(int i=0;i<4;i++)Disc(new(.18f+.06f*Mathf.Cos(i*1.571f),.04f+.06f*Mathf.Sin(i*1.571f)),.024f,Bone);
        }
        void Eye(){
            for(int s=-1;s<=1;s+=2){
                Arc(new(0,s*.19f),.36f,-s*1.571f-.98f,-s*1.571f+.98f,.024f,Accent);
                for(int i=-2;i<=2;i++)Line(new(i*.078f,s*.215f),new(i*.097f,s*.28f),.013f,Bronze);
            }
            Disc(Vector2.zero,.128f,Leaf);Disc(Vector2.zero,.075f,Ink);Disc(new(-.04f,.04f),.03f,Bone);
        }
        void Satchel()
        {
            Arc(new Vector2(0,.11f),.23f,.15f,Mathf.PI-.15f,.055f,Bronze);Arc(new Vector2(0,.11f),.23f,.15f,Mathf.PI-.15f,.020f,Accent);
            Poly(new Color32(70,53,40,255),new Vector2(-.29f,-.27f),new Vector2(-.31f,.12f),new Vector2(-.21f,.23f),new Vector2(.22f,.23f),new Vector2(.31f,.12f),new Vector2(.28f,-.27f));
            Poly(new Color32(127,99,64,255),new Vector2(-.26f,.13f),new Vector2(-.22f,.26f),new Vector2(.23f,.26f),new Vector2(.27f,.13f),new Vector2(.18f,.01f),new Vector2(-.18f,.01f));
            Line(new Vector2(-.24f,-.23f),new Vector2(.23f,-.23f),.012f,Accent);
            for(int side=-1;side<=1;side+=2){float x=side*.16f;Box(x-.022f,-.26f,.044f,.43f,Bronze);Box(x-.036f,.025f,.072f,.085f,Accent);Box(x-.022f,.044f,.044f,.047f,Ink);for(int i=0;i<7;i++)Line(new Vector2(x-.07f,-.22f+i*.05f),new Vector2(x-.06f,-.21f+i*.05f),.006f,Bone);}
            Poly(Leaf,new Vector2(.24f,-.25f),new Vector2(.35f,-.12f),new Vector2(.32f,.03f),new Vector2(.26f,-.09f));Line(new Vector2(.26f,-.26f),new Vector2(.32f,-.01f),.009f,Accent);
        }
        void Gate()
        {
            Box(-.28f,-.27f,.12f,.37f,Bronze);Box(.16f,-.27f,.12f,.37f,Bronze);Arc(new Vector2(0,.08f),.22f,0,Mathf.PI,.11f,Bronze);Arc(new Vector2(0,.08f),.22f,0,Mathf.PI,.035f,Accent);
            for(int i=0;i<5;i++)Box(-.30f,-.25f+i*.075f,.15f,.012f,Ink);for(int i=0;i<5;i++)Box(.15f,-.25f+i*.075f,.15f,.012f,Ink);
            for(int side=-1;side<=1;side+=2){var last=new Vector2(side*.33f,-.29f);for(int i=1;i<=20;i++){float t=i/20f;var next=new Vector2(side*(.31f-.14f*t)+Mathf.Sin(t*9)*.025f,-.29f+t*.58f);Line(last,next,.024f,Leaf);last=next;}}
            Box(-.34f,-.30f,.68f,.035f,Accent);
        }
        void Grove()
        {
            for(int j=-1;j<=1;j++){float x=j*.18f;Box(x-.025f,-.28f,.05f,.45f,Accent);for(int k=0;k<3;k++){float y=.02f+k*.10f;Poly(k%2==0?Leaf:Bronze,new Vector2(x-.17f,y),new Vector2(x,y+.22f),new Vector2(x+.17f,y));}Line(new Vector2(x,-.27f),new Vector2(x+.07f,-.31f),.02f,Accent);}
        }
        void Crypt()
        {
            for(int j=-1;j<=1;j+=2){Box(j*.24f-.04f,-.25f,.08f,.40f,Bronze);Box(j*.24f-.065f,.12f,.13f,.055f,Accent);Box(j*.24f-.065f,-.28f,.13f,.05f,Accent);}
            Box(-.33f,.20f,.66f,.045f,Accent);Poly(Bronze,new Vector2(-.34f,.245f),new Vector2(0,.35f),new Vector2(.34f,.245f));Box(-.13f,-.22f,.26f,.24f,Bronze);Arc(new Vector2(0,.01f),.13f,0,Mathf.PI,.04f,Accent);Box(-.065f,-.22f,.13f,.23f,Ink);Box(-.33f,-.32f,.66f,.025f,Accent);
        }
        void Antlers()
        {
            Poly(Accent,new Vector2(-.09f,-.05f),new Vector2(-.06f,-.25f),new Vector2(0,-.32f),new Vector2(.06f,-.25f),new Vector2(.09f,-.05f),new Vector2(0,.01f));
            for(int side=-1;side<=1;side+=2){Line(new Vector2(side*.05f,-.07f),new Vector2(side*.17f,.05f),.034f,Accent);Line(new Vector2(side*.17f,.05f),new Vector2(side*.27f,.25f),.027f,Accent);Line(new Vector2(side*.27f,.25f),new Vector2(side*.24f,.35f),.015f,Bone);Line(new Vector2(side*.19f,.10f),new Vector2(side*.32f,.15f),.018f,Bone);Line(new Vector2(side*.14f,.02f),new Vector2(side*.10f,.25f),.018f,Bone);Line(new Vector2(side*.10f,.25f),new Vector2(side*.04f,.31f),.01f,Bone);Disc(new Vector2(side*.035f,-.15f),.012f,Ink);}
        }
        void Compass()
        {
            Arc(Vector2.zero,.30f,0,Mathf.PI*2,.009f,Accent);
            for(int i=0;i<8;i++){float a=i*Mathf.PI*.25f;Vector2 d=new Vector2(Mathf.Sin(a),Mathf.Cos(a)),n=new Vector2(d.y,-d.x);float r=i%2==0?.37f:.24f;Poly(i%2==0?Accent:Bronze,Vector2.zero,d*r,n*.055f);Poly(i%2==0?Bone:Ink,Vector2.zero,-n*.055f,d*r);}
            Disc(Vector2.zero,.042f,Bronze);Disc(Vector2.zero,.018f,Bone);
        }
        void Potion(){Box(-.09f,.15f,.18f,.075f,Bronze);Box(-.065f,.03f,.13f,.13f,Bone);Poly(Accent,new Vector2(-.22f,-.23f),new Vector2(-.23f,-.04f),new Vector2(-.06f,.05f),new Vector2(.06f,.05f),new Vector2(.23f,-.04f),new Vector2(.22f,-.23f));Box(-.025f,-.18f,.05f,.18f,Ink);Box(-.09f,-.115f,.18f,.05f,Ink);}
        void Blade(){Poly(Bone,new Vector2(-.035f,-.11f),new Vector2(-.06f,.19f),new Vector2(0,.34f),new Vector2(.06f,.19f),new Vector2(.035f,-.11f));Line(new Vector2(0,-.10f),new Vector2(0,.26f),.009f,Bronze);Box(-.16f,-.13f,.32f,.045f,Accent);Box(-.024f,-.29f,.048f,.16f,Bronze);Disc(new Vector2(0,-.30f),.038f,Accent);}
        void Armour(){Poly(Accent,new Vector2(-.24f,.21f),new Vector2(-.10f,.28f),new Vector2(-.08f,.16f),new Vector2(.08f,.16f),new Vector2(.10f,.28f),new Vector2(.24f,.21f),new Vector2(.17f,-.06f),new Vector2(.18f,-.25f),new Vector2(-.18f,-.25f),new Vector2(-.17f,-.06f));Line(new Vector2(0,-.22f),new Vector2(0,.12f),.017f,Bronze);Arc(new Vector2(0,.16f),.09f,Mathf.PI,Mathf.PI*2,.025f,Ink);}
        void Relic(){Disc(Vector2.zero,.25f,Bronze);Disc(Vector2.zero,.21f,Accent);Disc(Vector2.zero,.15f,Ink);Poly(Leaf,new Vector2(0,-.14f),new Vector2(-.11f,0),new Vector2(0,.16f),new Vector2(.11f,0));}
        void Scroll(){Box(-.19f,-.23f,.38f,.45f,Bone);Box(-.19f,-.23f,.065f,.45f,Accent);Disc(new Vector2(-.15f,.22f),.055f,Bronze);Disc(new Vector2(.15f,-.23f),.055f,Bronze);for(int i=0;i<4;i++)Box(-.075f,.10f-i*.07f,.20f,.012f,Bronze);}
        void Coin(){Disc(Vector2.zero,.28f,Bronze);Disc(Vector2.up*.015f,.24f,Accent);Arc(Vector2.zero,.19f,0,Mathf.PI*2,.012f,Bone);Poly(Bronze,new Vector2(0,-.16f),new Vector2(-.075f,0),new Vector2(0,.17f),new Vector2(.075f,0));}
        void Crystal(){Poly(Accent,new Vector2(0,-.30f),new Vector2(-.20f,-.06f),new Vector2(-.13f,.23f),new Vector2(0,.33f),new Vector2(.17f,.17f),new Vector2(.20f,-.07f));Poly(Bone,new Vector2(0,-.30f),new Vector2(0,.33f),new Vector2(.17f,.17f));Line(new Vector2(-.20f,-.06f),new Vector2(.20f,-.07f),.012f,Bronze);}
    }
}
