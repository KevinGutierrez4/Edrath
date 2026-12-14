using UnityEngine;
using static UnityEngine.Mathf;

namespace Edrath.Enemies
{
    // The title, combat art, shadow and entrance share a stable definition ID.
    public static class GuardianHeraldry
    {
        public static int Motif(string id)=>id switch {
            "veldrath:vigia-corteza"=>1,"veldrath:viuda-musgosa"=>2,
            "veldrath:sepulturero-micelar"=>3,"veldrath:ciervo-mil-raices"=>4,_=>0};
        public static float Scale(string id)=>Motif(id) switch {1=>1.46f,2=>1.42f,3=>1.48f,4=>1.6f,_=>1f};
        public static Color Accent(int m)=>m switch {
            5=>new Color32(235,137,77,255),6=>new Color32(166,195,91,255),7=>new Color32(245,178,62,255),
            8=>new Color32(150,211,178,255),9=>new Color32(211,151,90,255),
            1=>new Color32(255,151,49,255),2=>new Color32(91,235,143,255),
            3=>new Color32(219,114,255,255),4=>new Color32(80,216,255,255),_=>new Color32(255,87,62,255)};

        // Author the two halves on one pixel grid, leaving open channels for both live fills.
        public static Sprite Carve(int m)
        {
            const int w=264,h=38;
            var pixels=new Color32[w*h];
            Color ink=new Color32(10,9,18,255),baseTone=m switch {
                1=>new Color32(112,60,36,255),2=>new Color32(42,95,61,255),
                3=>new Color32(95,49,109,255),_=>new Color32(49,86,116,255)};
            if(m>=5)baseTone=Color.Lerp(ink,Accent(m),.38f);
            Color gem=Accent(m),shade=Color.Lerp(ink,baseTone,.53f),edge=Color.Lerp(baseTone,gem,.45f),shine=Color.Lerp(gem,Color.white,.75f);
            void Dot(int x,int y,Color c){
                if(x<0||x>=132||y<0||y>=h)return;
                pixels[y*w+132+x]=pixels[y*w+131-x]=c;
            }
            void Stroke(int x,int y,int u,int v,Color c,int size=0){
                int steps=Max(1,Max(Abs(u-x),Abs(v-y)));
                for(int j=0;j<=steps;j++){
                    int a=x+RoundToInt((u-x)*j/(float)steps),b=y+RoundToInt((v-y)*j/(float)steps);
                    for(int dx=-size;dx<=size;dx++)for(int dy=-size;dy<=size;dy++)Dot(a+dx,b+dy,c);
                }
            }
            void Limb(int x,int y,int u,int v,int r=1){
                Stroke(x,y,u,v,ink,r+1);Stroke(x,y,u,v,baseTone,r);Stroke(x,y+r,u,v+r,edge);
                if(r>0)Stroke(x,y-r,u,v-r,shade);
            }
            void Oval(int x,int y,int rx,int ry,Color c){
                for(int j=-ry;j<=ry;j++){
                    int span=RoundToInt(rx*Sqrt(Max(0,1-j*j/(float)(ry*ry))));
                    Stroke(x-span,y+j,x+span,y+j,c);
                }
            }
            void Jewel(int x,int y,int r){
                for(int j=-r;j<=r;j++){
                    int span=r-Abs(j);
                    Stroke(x-span,y+j,x+span,y+j,ink);
                    if(span>0)Stroke(x-span+1,y+j,x+span-1,y+j,j>=0?gem:edge);
                }
                Dot(x,y,shine);Dot(x,y+1,shine);
            }
            for(int y=9;y<=20;y++)if(y<12||y>=18)Stroke(9,y,108,y,ink);
            Stroke(14,17,104,17,new Color(1,1,1,.32f));
            Stroke(14,12,104,12,new Color(.06f,.02f,.09f,.46f));
            for(int x=37;x<105;x+=23){
                Stroke(x,12,x,17,new Color(.04f,.02f,.08f,.5f));
                Dot(x,18,gem);
            }
            Stroke(11,19,106,19,edge);Stroke(11,10,106,10,baseTone);
            for(int x=18;x<104;x+=14){
                Stroke(x,10,x+5,7,shade,1);Stroke(x+5,7,x+14,10,baseTone);
                Dot(x+5,7,gem);Dot(x+6,8,edge);
            }
            if(m>=5){
                foreach(int x in new[]{4,101}){
                    switch(m){
                        case 5:
                            for(int j=0;j<3;j++){
                                int u=x+6*j;
                                Limb(u,21,u+4,27+j*2,1);Stroke(u+4,27+j*2,u+2,31+j*2,gem);
                                Limb(u,10,u+4,3+j,1);Stroke(u+4,4+j,u+7,2+j,shine);
                            }
                            break;
                        case 6:
                            Limb(x,18,x+13,27,2);Limb(x+13,27,x+21,25);
                            for(int j=0;j<4;j++){int u=x+j*4;Limb(u,19+j*2,u-2,26+j*2,0);Jewel(u,9-j,2);}
                            break;
                        case 7:
                            for(int j=0;j<3;j++){Jewel(x+6*j,23+j%2*4,6);Jewel(x+6*j,6,4);}break;
                        case 8:
                            for(int j=0;j<3;j++)for(int t=0;t<23;t++)
                                Dot(x+t,24+j*3+RoundToInt(2*Sin(t*.35f+j)),j==1?gem:edge);
                            for(int j=0;j<4;j++)Jewel(x+j*5,6+j%2*2,2);break;
                        case 9:
                            Limb(x,20,x+15,29,1);Limb(x+15,29,x+18,33);
                            Oval(x+9,23,5,6,ink);Oval(x+9,23,4,5,baseTone);
                            Stroke(x+3,20,x+15,20,gem,1);Jewel(x+9,17,2);
                            Limb(x+2,10,x+2,4,0);Jewel(x+2,3,2);break;
                    }
                }
            }else if(m==1){
                for(int x=16;x<99;x+=22){
                    Limb(x,10,x+12,5);Limb(x+12,5,x+18,8,0);Limb(x+9,6,x+10,2,0);
                }
                Limb(102,15,118,23,2);Limb(118,23,130,22);Limb(117,22,120,30);
                Limb(103,13,117,8,2);Limb(117,8,129,12);Limb(117,8,121,2,0);
                Limb(6,20,19,25,2);Limb(19,25,24,33);Limb(15,24,14,31);
            }else if(m==2){
                for(int x=20;x<=90;x+=14){
                    Stroke(x,10,x+7,4,edge);Stroke(x+7,4,x+14,10,edge);
                    Stroke(x+7,4,x+7,10,baseTone);
                }
                for(int j=0;j<4;j++){
                    Limb(7,15,14+j*3,29-6*j);
                    Limb(14+j*3,29-6*j,21+3*j,24-7*j,0);
                    Limb(104,14,117+j*2,28-6*j);
                    Limb(117+j*2,28-6*j,128,21-6*j,0);
                }
            }else if(m==3){
                void Cap(int x,int y,int r){
                    Limb(x,12,x+1,y);
                    Oval(x,y,r+1,r/2+1,ink);Oval(x,y,r,r/2,baseTone);
                    Stroke(x-r+1,y-1,x+r-1,y-1,gem);
                    Stroke(x-r+2,y+1,x-1,y+2,edge);Dot(x+2,y+1,shine);
                }
                Cap(16,22,6);Cap(109,22,7);Cap(119,26,8);Cap(126,16,5);
                Cap(0,26,9);
                for(int x=13;x<115;x+=12){
                    int y=4+x%5;
                    Stroke(x,10,x+1,y,baseTone);Jewel(x+1,y,2);Dot(x+4,y-2,gem);
                }
            }else{
                for(int j=0;j<=1;j++){
                    int x=j==0?6:103;
                    Limb(x,17,x+11,23,2);Limb(x+11,23,x+20,25);Limb(x+20,25,x+25,34,0);
                    Limb(x+11,23,x+8,33);Limb(x+16,24,x+16,30,0);
                    Limb(x,13,x+9,6);Limb(x+9,6,x+18,8,0);
                }
                for(int x=23;x<100;x+=19)Jewel(x,8,3);
            }
            Oval(110,15,7,6,ink);Oval(110,15,6,5,baseTone);Jewel(110,15,5);
            Oval(0,15,13,11,ink);Oval(0,15,11,10,shade);Oval(0,17,9,8,baseTone);
            Limb(10,18,5,10);Limb(5,10,2,4);
            if(m==2){
                Jewel(6,17,3);Jewel(4,21,2);Jewel(9,20,2);
                Stroke(3,10,2,5,shine);
            }else{
                Stroke(4,16,8,18,ink,1);Stroke(4,16,8,18,gem);Dot(5,17,shine);
            }
            Jewel(0,19,m==3?5:4);
            if(m==5){Limb(7,13,5,4);Stroke(7,13,5,3,shine);Jewel(0,14,3);}
            if(m==6){Limb(7,21,13,31);Limb(12,29,7,33,0);Jewel(0,13,4);}
            if(m==7){Jewel(0,16,10);Jewel(0,16,6);Stroke(0,19,0,13,shine);}
            if(m==8){Oval(0,15,10,6,ink);Oval(0,15,8,3,gem);Oval(0,15,2,4,ink);Dot(2,16,shine);}
            if(m==9){Oval(0,16,8,8,ink);Oval(0,16,6,7,edge);Stroke(0,11,8,11,shine,1);Jewel(0,7,4);}
            if(m==4)Stroke(0,13,0,7,gem);
            if(m==1)Stroke(2,13,1,6,edge);
            var tex=new Texture2D(w,h,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            tex.SetPixels32(pixels);tex.Apply(false,true);
            return Sprite.Create(tex,new Rect(0,0,w,h),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
        }
    }
}

