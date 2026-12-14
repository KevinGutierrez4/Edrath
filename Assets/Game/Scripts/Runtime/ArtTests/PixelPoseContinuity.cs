using System.Collections.Generic;
using Edrath.Character;
using UnityEngine;

namespace Edrath.ArtTests
{
    // Matches drawn body silhouettes at a gait boundary. Does not interpolate
    // pixel art or move the actor. Contact phase remains owned by the distance clock.
    public sealed class PixelPoseContinuity
    {
        private readonly Dictionary<Sprite,float[]> signatures=new Dictionary<Sprite,float[]>();
        private ModularAppearanceLibrary appearance;
        public float Score(Sprite from,Sprite to)
        {
            if(from==null||to==null)return float.PositiveInfinity;
            var a=Signature(from);var b=Signature(to);float score=0;
            for(int i=0;i<a.Length;i++){float difference=a[i]-b[i];score+=difference*difference;}
            return score;
        }
        public float ClosestPhase(PixelMotionSet set,Sprite from,PixelGait gait,int direction,float physicalPhase)
        {
            if(set==null||from==null)return physicalPhase;
            int expected=Mathf.FloorToInt(Mathf.Repeat(physicalPhase,1)*8)%8,best=expected;
            float bestScore=Score(from,set.Frame(gait,direction,expected));
            for(int f=0;f<8;f++){
                int distance=Mathf.Min(Mathf.Abs(f-expected),8-Mathf.Abs(f-expected));
                // Limit the correction to a quarter-cycle when switching gait.
                if(gait!=PixelGait.Idle&&distance>2)continue;
                float score=Score(from,set.Frame(gait,direction,f));
                if(score<bestScore-.00001f){bestScore=score;best=f;}
            }
            return best==expected?Mathf.Repeat(physicalPhase,1):best/8f;
        }
        private float[] Signature(Sprite sprite)
        {
            if(signatures.TryGetValue(sprite,out var found))return found;
            const int columns=12,rows=10;var result=new float[columns*rows];
            var pixels=sprite.texture.GetPixels32();int width=sprite.texture.width;
            if(appearance==null)appearance=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary");
            int cut=appearance!=null&&appearance.TrySource(sprite,out var registered)?registered.Cut:100;
            // Head/hair are deliberately excluded. Weight legs more than the
            // common chest so a similar torso cannot exchange the supporting leg.
            for(int row=0;row<rows;row++)for(int col=0;col<columns;col++){
                int occupied=0;
                for(int yy=0;yy<8;yy++)for(int xx=0;xx<8;xx++){
                    int x=Mathf.RoundToInt(sprite.rect.x)+32+col*8+xx,y=Mathf.RoundToInt(sprite.rect.y)+20+row*8+yy;
                    if(x>=0&&x<width&&y>=0&&y<sprite.texture.height&&y<cut+sprite.rect.y&&pixels[y*width+x].a>=128)occupied++;
                }
                result[row*columns+col]=occupied/64f*(row<5?1.5f:1);
            }
            signatures.Add(sprite,result);return result;
        }
    }
}
