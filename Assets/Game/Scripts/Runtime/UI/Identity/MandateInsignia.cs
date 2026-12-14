using UnityEngine;
using UnityEngine.UI;

namespace Edrath.UI
{
    // Mirrored hand-authored crests in panel coordinates. No textures or material instances.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class MandateInsignia : MaskableGraphic
    {
        int motif;
        public void SetMotif(int value){if(value==motif)return;motif=value;SetVerticesDirty();}
        public static MandateInsignia Attach(Transform panel,int value)
        {
            var mark=EdrathUiTheme.Fill(panel,"Seal").gameObject.AddComponent<MandateInsignia>();
            mark.raycastTarget=false;mark.SetMotif(value);return mark;
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r=rectTransform.rect;
            var gold=EdrathUiTheme.Hex(0xACBDBC);
            var shine=EdrathUiTheme.Ivory;
            var bronze=EdrathUiTheme.Hex(0x627E80);
            for(int side=-1;side<=1;side+=2)
            {
                Vector2 P(float x,float y)=>new Vector2(side<0?r.xMin+x:r.xMax-x,r.center.y+y);
                void L(float x,float y,float u,float v,float w,Color c)=>EdrathFrame.Line(vh,P(x,y),P(u,v),w,c);
                if(motif==0){
                    for(int k=-1;k<=1;k++){
                        float y=40*k-10;
                        L(9,y,14,y+5,1,gold);L(14,y+5,19,y,1,gold);
                        L(9,y,14,y-5,1,gold);L(14,y-5,19,y,1,gold);
                        L(14,y-2,14,y+2,2,shine);
                    }
                    continue;
                }
                float top=r.height*.5f-6;
                if(motif==5){
                    L(10,-top+12,10,top-12,1,bronze);
                    for(int k=-1;k<=1;k+=2){
                        L(19,k*(top-10),38,k*(top-4),2,gold);
                        L(19,k*(top-10),24,k*(top-24),1,bronze);
                        L(24,k*(top-24),32,k*(top-14),1,shine);
                    }
                    continue;
                }
                if(motif==2){
                    for(int k=-2;k<=2;k++){
                        L(16,0,34,14*k,1,bronze);
                        if(k<2)for(int j=1;j<=3;j++){
                            float x=16+j*6,y=k*j*4;
                            L(x,y,x-2,y+j*2,1,gold);L(x-2,y+j*2,x,y+j*4,1,gold);
                        }
                    }
                }else if(motif==3){
                    for(int j=-1;j<=1;j++){
                        float x=24+10*j,y=j==0?15:5;
                        L(23,-16,x,y,2,bronze);L(x-7,y,x,y+5,2,gold);L(x,y+5,x+7,y,2,gold);L(x-7,y,x+7,y,1,shine);
                        L(x-2,y+10,x-2,y+12,2,shine);
                    }
                }else{
                    L(34,-15,18,-6,3,bronze);L(18,-6,13,10,2,gold);L(13,10,19,24,1,shine);
                    L(16,2,30,10,2,gold);L(30,10,35,21,1,shine);
                    L(25,7,23,18,1,gold);
                    if(motif==4){
                        L(26,-10,35,0,2,gold);L(35,0,38,10,1,shine);
                        L(15,8,9,16,1,gold);L(9,16,11,25,1,shine);
                        L(24,-4,24,3,3,EdrathUiTheme.Curse);
                    }else{
                        L(20,-7,14,-19,2,gold);L(14,-19,20,-26,1,shine);
                        L(20,-7,28,-2,2,bronze);
                    }
                }
            }
        }
    }
}
