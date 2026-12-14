using UnityEngine;
using Edrath.Character;
using static UnityEngine.Mathf;

namespace Edrath.Enemies
{
    // Every hunt owns its atlas. No edits to the regional species or their shared frames.
    public static class HuntBestiary
    {
        public static int Seal(string id)=>id switch {
            "veldrath:colmillo-hollin"=>5,"veldrath:desollarramas"=>6,"veldrath:coraza-ambar"=>7,
            "veldrath:tejedor-bruma"=>8,"veldrath:quebrantacampanas"=>9,_=>0};
        public static void Prepare(EnemyDefinition d,int n)
        {
            d.Id="veldrath:"+new[]{"colmillo-hollin","desollarramas","coraza-ambar","tejedor-bruma","quebrantacampanas"}[n];
            d.CanonicalDesignReference="Veldrath / Cacerías / "+d.DisplayName;
            d.DirectionalArt=Atlas(n,d.DirectionalArt);d.DirectionalArt.SourceId=d.Id;
            d.Role=n==3?EnemyRole.Ranged:n==2?EnemyRole.Armored:EnemyRole.Elite;
            d.PreferredDistance=n==3?5:0;
            Color tone=GuardianHeraldry.Accent(n+5);
            EnemyAttackDefinition Strike(string label,float damage,float range,float arc,float windup)=>new EnemyAttackDefinition{
                Label=label,Delivery=EnemyDelivery.Melee,Range=range,ArcDegrees=arc,Damage=damage,DefenseDamage=damage*.75f,SelectionWeight=.32f,
                Telegraph=tone,Windup=windup,ActiveSeconds=.19f,Recovery=.85f,Cooldown=.55f};
            EnemyAttackDefinition Trap(string label,float damage,int zones,int formation,float radius,EnemyAffliction status)=>new EnemyAttackDefinition{
                Label=label,Delivery=EnemyDelivery.GroundBurst,GroundZones=zones,GroundFormation=formation,BurstRadius=radius,
                Range=8,Damage=damage,DefenseDamage=6,Affliction=status,StatusDuration=1.55f,StatusStrength=.22f,Kind=DamageKind.Magic,
                Telegraph=tone,Windup=1.28f,ActiveSeconds=.22f,Recovery=1.1f,Cooldown=1.75f,SelectionWeight=.33f};
            EnemyAttackDefinition Volley(string label,float damage,int count,float speed,bool ring)=>new EnemyAttackDefinition{
                Label=label,Delivery=ring?EnemyDelivery.Radial:EnemyDelivery.Projectile,ProjectileCount=count,ProjectileSpeed=speed,
                Range=ring?6:10,ProjectileRange=ring?8:12,Damage=damage,DefenseDamage=5,Kind=DamageKind.Magic,RadialOriginHeight=.88f,
                Telegraph=tone,Windup=ring?1.15f:.86f,ActiveSeconds=.18f,Recovery=.95f,Cooldown=ring?1.55f:.95f,SelectionWeight=ring?.22f:.18f};
            d.Attacks=n switch {
                0=>new[]{Strike("Dentellada de carbón",12,2.3f,90,.58f),Volley("Soplo de brasas",9,3,7,false)},
                1=>new[]{Strike("Guadañas de zarza",15,2.65f,145,.77f),Trap("Cerco de espinos",12,3,0,.86f,EnemyAffliction.Slow)},
                2=>new[]{Strike("Martillo de resina",18,2.55f,115,.92f),Volley("Fractura de ámbar",13,10,5,true)},
                3=>new[]{Volley("Hilos del velo",13,5,6,false),Trap("Costura de niebla",15,2,1,1.21f,EnemyAffliction.Frailty)},
                _=>new[]{Strike("Pisotón del badajo",22,2.85f,175,1.05f),Trap("Repique fúnebre",17,3,2,1.16f,EnemyAffliction.Exhaustion),Volley("Eco de bronce",14,14,5.6f,true)}
            };
        }
        public static void Release(ActorDirectionalArt art){
            if(art==null||Seal(art.SourceId)==0)return;
            var texture=art.Frames[0].texture;
            foreach(var sprite in art.Frames)Object.Destroy(sprite);
            Object.Destroy(texture);Object.Destroy(art);
        }

        // Use the regional anatomy and the contact point of each authored pose.
        // Each cell is a single sprite; the extra margin belongs to the crown, never the collider.
        const int S=240;
        static ActorDirectionalArt Atlas(int n,ActorDirectionalArt source){
            var art=ScriptableObject.CreateInstance<ActorDirectionalArt>();
            var pixels=new Color32[64*S*S];
            var painter=new Woodcut(n,pixels);
            var sheet=new Texture2D(S*8,S*8,TextureFormat.RGBA32,false){
                name="Bosque Marchito / "+source.name,filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            var cache=new System.Collections.Generic.Dictionary<Texture2D,Color32[]>();
            for(int i=0;i<64;i++){
                var frame=source.Frames[i];
                if(!cache.TryGetValue(frame.texture,out var raw)){
                    raw=frame.texture.GetPixels32();cache.Add(frame.texture,raw);
                }
                painter.Stamp(frame,raw,i);
            }
            sheet.SetPixels32(pixels);sheet.Apply(false,false);
            for(int i=0;i<64;i++){
                var frame=source.Frames[i];
                int dx=(S-RoundToInt(frame.rect.width))/2;
                var pivot=(frame.pivot+new Vector2(dx,5))/S;
                var cell=new Rect(i%8*S,i/8*S,S,S);
                var sprite=Sprite.Create(sheet,cell,pivot,frame.pixelsPerUnit,0,SpriteMeshType.Tight);
                sprite.name="Caceria_"+n+"_pose"+i/8+"_dir"+i%8;
                art.Frames[i]=sprite;
            }
            if(!Application.isEditor)sheet.Apply(false,true);
            return art;
        }

        sealed class Woodcut
        {
            readonly int kind;
            readonly Color32[] page;

            readonly Color32 ink=new Color32(27,22,21,255),bark=new Color32(86,56,35,255),
                wood=new Color32(153,109,65,255),bone=new Color32(221,199,141,255),
                leaf=new Color32(112,124,55,255),dark=new Color32(47,60,36,255),
                moss=new Color32(148,151,77,255),light=new Color32(235,211,149,255);
            readonly Color32 sap;
            int offset;
            public Woodcut(int n,Color32[] pixels){
                kind=n;page=pixels;sap=GuardianHeraldry.Accent(n+5);
            }
            void Dot(int x,int y,Color32 color){
                if(x>0&&x<S-1&&y>0&&y<S-1)page[offset+y*S*8+x]=color;
            }
            void Stroke(int x,int y,int u,int v,Color32 tone,int r=0){
                int steps=Max(1,Max(Abs(u-x),Abs(v-y)));
                for(int j=0;j<=steps;j++){
                    int a=x+RoundToInt((u-x)*j/(float)steps),b=y+RoundToInt((v-y)*j/(float)steps);
                    for(int q=-r;q<=r;q++)for(int k=-r;k<=r;k++)if(q*q+k*k<=r*r+1)Dot(a+q,b+k,tone);
                }
            }
            void Twig(int x,int y,int u,int v,int r){
                Stroke(x,y,u,v,ink,r+1);Stroke(x,y,u,v,bark,r);
                Stroke(x,y+r,u,v+r,wood);if(r>1)Stroke(x,y+r,(x+u)/2,(y+v)/2+r,bone);
            }
            void Bell(int x,int y,int h,int tilt){
                Twig(x,y,x+tilt,y-h,0);x+=tilt;y-=h;
                Stroke(x,y-11,x,y-15,ink,1);Dot(x,y-15,bone);
                for(int j=0;j<13;j++){
                    int r=j<2?2+j:j<8?4:j<11?j-3:8;
                    Stroke(x-r-1,y-j,x+r+1,y-j,ink);
                    Stroke(x-r+1,y-j,x+r-1,y-j,j==2||j==10?bone:bark);
                    Stroke(x-r+1,y-j,x-1,y-j,j==10?light:wood);
                    Dot(x-r+2,y-j,bone);Dot(x+1+j%3,y-j,ink);
                }
            }
            // Select a dense patch on the animal, not the highest twig or its staff.
            int Shoulder(int x,int bottom,int h){
                int density=0;
                for(int y=bottom+h;y>bottom;y--){
                    int row=0;
                    for(int j=-4;j<=4;j++)if(page[offset+y*S*8+x+j].a>0)row++;
                    density=row>=6?density+1:0;
                    if(density>=10)return y;
                }
                return -1;
            }
            void Spray(int x,int y,int sign,int length,int lift,int width,int seed,bool pale){
                Color32 underside=kind==0?new Color32(48,43,37,255):dark;
                for(int j=0;j<length;j++){
                    int u=x+sign*j,v=y+(lift*j)/length+j*(length-j)/(length*2);
                    int r=Min(width,Min(j,length-j));
                    int uneven=(j*13+seed*5)%7;
                    if(uneven<2&&r>1)r--;
                    for(int k=-r;k<=r;k++){
                        int grain=(uneven*3+k*k+seed)%5;
                        Color32 tone=k<0?underside:k==r?(pale?bone:moss):pale?wood:leaf;
                        if(grain==0)tone=Color32.Lerp(tone,ink,.28f);
                        if(k==0)tone=Color32.Lerp(tone,pale?bone:moss,.48f);
                        Dot(u,v+k,Color32.Lerp(tone,kind==3?new Color32(82,99,76,255):bark,.33f));
                    }
                }
            }
            void Mantle(int x,int y,int sign,int seed,int lean){
                for(int j=0;j<9;j++){
                    int q=(j*7+seed)%11;
                    int a=x+sign*(q-4),b=y+10-j*2;
                    int length=8+q,fall=(kind==0?5:2)-j*2+lean;
                    Spray(a,b,sign,length,fall,2+q%3,j,kind==1||kind==0&&q%3==1);
                }
                for(int j=0;j<19;j++){
                    int a=x+sign*((j*7+seed)%13-3),b=y+(j*3)%17-7;
                    Dot(a,b,dark);Dot(a+1,b,leaf);Dot(a,b+1,moss);
                    if(j%7==0){Dot(a,b,sap);Dot(a,b+1,light);}
                }
            }
            void ResinSeam(int x,int y,int sign){
                for(int j=0;j<23;j++){
                    int a=x+sign*(j<9?j/2:4-(j-9)/3);
                    int w=j<10?Min(3,1+j/2):j==21?2:1;
                    Stroke(a-w,y-j,a+w,y-j,bark);
                    Stroke(a-w+1,y-j,a,y-j,sap);
                    if(j<9||j==20)Dot(a-w+1,y-j,light);
                }
            }
            // Isolated strips in the outer columns of a source cell belong to the adjacent view.
            void ClearStrips(int left,int right,int bottom,int top){
                int gap=0;
                for(int x=(left+right)/2;x>=left;x--){
                    bool used=false;
                    for(int y=bottom;y<=top;y++)if(page[offset+y*S*8+x].a!=0){used=true;break;}
                    if(!used)gap++;
                    else if(gap>=4&&x-left<7){
                        for(int j=left;j<=x;j++)for(int y=bottom;y<=top;y++)Dot(j,y,default);
                        break;
                    }else gap=0;
                }
                gap=0;
                for(int x=(left+right)/2;x<=right;x++){
                    bool used=false;
                    for(int y=bottom;y<=top;y++)if(page[offset+y*S*8+x].a!=0){used=true;break;}
                    if(!used)gap++;
                    else if(gap>=4&&right-x<7){
                        for(int j=x;j<=right;j++)for(int y=bottom;y<=top;y++)Dot(j,y,default);
                        break;
                    }else gap=0;
                }
            }
            public void Stamp(Sprite frame,Color32[] raw,int index){
                int pose=index/8,dir=index%8;
                offset=(pose*8*S+dir)*S;
                
                var rect=frame.rect;
                int dx=(S-(int)rect.width)/2,l=S,r=0,low=S,high=0;
                for(int y=0;y<(int)rect.height;y++)for(int x=0;x<(int)rect.width;x++){
                    var col=raw[((int)rect.y+y)*frame.texture.width+(int)rect.x+x];
                    if(col.a<100)continue;
                    int u=dx+x,v=5+y;
                    l=Min(l,u);r=Max(r,u);low=Min(low,v);high=Max(high,v);
                    
                    int lum=(col.r*3+col.g*6+col.b)/10;
                    bool green=col.g>col.b+9&&col.g>=col.r-8;
                    if(lum>31&&lum<200){
                        int red=kind switch{0=>-9,1=>4,2=>15,3=>-14,_=>3};
                        int g=kind switch{0=>-4,1=>8,2=>3,3=>10,_=>-2};
                        col.r=(byte)Clamp(col.r+red,0,255);
                        col.g=(byte)Clamp(col.g+g+(green?12:0),0,255);
                        col.b=(byte)Clamp(col.b+(kind==3?12:green?-8:-3),0,255);
                    }
                    Dot(u,v,col);
                }
                ClearStrips(l,r,low,high);
                int mid=(l+r)/2,w=r-l,h=high-low;
                int side=dir==0||dir==4?0:dir<4?1:-1;
                bool profile=dir==2||dir==6;
                int lean=pose==4?-2:pose==5?3:pose==2?1:pose==3?-1:0;
                // Broken bark bands follow the value pattern of the source fur or wood.
                for(int y=low;y<=high;y++)for(int x=l;x<=r;x++){
                    int at=offset+y*S*8+x;
                    Color32 col=page[at];if(col.a==0)continue;
                    int lum=(col.r*3+col.g*6+col.b)/10;
                    if(lum<26||lum>210)continue;
                    int height=(y-low)*100/Max(1,h);
                    int band=height+((x-mid)*side)/4+RoundToInt(5*Sin(x*.29f+y*.09f));
                    float value=Clamp01((lum-24)/155f);
                    Color32 shade=kind switch{
                        0=>band>53?new Color32(218,205,169,255):new Color32(102,82,68,255),
                        1=>new Color32(184,195,117,255),
                        2=>band>55?new Color32(211,154,64,255):new Color32(134,97,65,255),
                        3=>new Color32(167,201,170,255),
                        _=>new Color32(167,116,69,255)};
                    var pigment=Color32.Lerp(ink,shade,value);
                    if(kind==0&&band>53) pigment=Color32.Lerp(pigment,bone,value*.65f);
                    page[at]=Color32.Lerp(col,pigment,kind==3?.68f:.54f);
                }
                if(pose==7)return;
                int span=Clamp(w/(profile?8:5),8,24);
                for(int sign=-1;sign<=1;sign+=2){
                    int x=mid+sign*span;
                    if(side!=0&&sign==side&&(kind==0||kind==2||kind==4))x=mid;
                    int y=Shoulder(x,low,h);
                    if(y<low+h*.35f){x=mid+sign*span/2;y=Shoulder(x,low,h);}
                    if(y<low+h*.35f)continue;
                    int outwards=profile?-side:sign;
                    int seed=sign>0?8:3;
                    if(kind==0){
                        Mantle(x,y-7,outwards,seed,lean);
                        Spray(x,y+3,outwards,21,9+lean,4,3,true);
                        Spray(x,y+2,outwards,17,6+lean,3,7,false);
                    }else if(kind==1){
                        int u=x+outwards*12;
                        Twig(x,y-9,u,y+5,1);
                        Twig(u,y+5,u+outwards*6,y+14,0);
                        Twig(u,y+5,u+outwards*14,y+7,0);
                        Spray(x,y-4,outwards,13,-10,3,seed,false);
                        for(int j=0;j<3;j++)Spray(x+outwards*j*5,y+j*2,outwards,9,10-j*3,1,seed,true);
                    }else if(kind==2){
                        Mantle(x,y-5,outwards,seed,lean);
                        ResinSeam(x,y-3,sign);ResinSeam(x+sign*7,y+2,sign);
                        Spray(x-3*sign,y+1,sign,18,5,4,seed,false);
                    }else if(kind==3){
                        for(int j=0;j<5;j++){
                            int a=x+sign*j*2,b=y+j+2;
                            int length=19+j*4+lean*sign;
                            Stroke(a,b,a+lean+sign*3,b-length,dark);
                            for(int k=6;k<length;k+=6){
                                Spray(a+(lean+sign*3)*k/length,b-k,sign,5+j%2,-8,2,k,false);
                                Dot(a+sign*2,b-k+1,sap);
                            }
                        }
                        Spray(x,y+1,sign,11,-2,3,seed,false);
                        for(int j=0;j<4;j++){
                            int u=x+j*sign*3,v=y+(j*7)%9;
                            Stroke(u-1,v,u+1,v,sap);Dot(u,v+1,light);Dot(u,v-1,bone);
                        }
                    }else{
                        int u=x+sign*15;
                        Twig(x,y-8,u,y+4,2);Twig(u,y+4,u+sign*9,y+2,1);
                        Bell(u+sign*6,y+2,6+sign*2,lean);
                        Mantle(x,y-8,sign,seed,lean);
                        Spray(x,y+4,sign,23,1,4,seed,false);
                    }
                }
            }
        }
    }
}
