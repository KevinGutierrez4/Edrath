using System;
using Edrath.Nivoria;
using NUnit.Framework;
using UnityEngine;

namespace Edrath.Veldrath.Tests
{
    public sealed class NivoriaSilhouetteTests
    {
        [TestCase("FinishFamilies",6)] [TestCase("FinishFamilyWalk",12)]
        [TestCase("FinishBossPoses",9)] [TestCase("Captain",4)]
        public void EveryOpaqueSilhouetteIsCompleteAndGrounded(string atlas,int rows)
        {
            var texture=Resources.Load<Texture2D>("Nivoria/"+atlas);
            var boxes=NivoriaSpriteSlices.Measure(texture.GetPixels32(),texture.width,texture.height,rows);
            Assert.AreEqual(rows*8,boxes.Length);
            for(int r=0;r<rows;r++)for(int d=0;d<8;d++)
            {
                var box=boxes[r*8+d];var frame=NivoriaSpriteSlices.Frame(atlas,rows,r,d,2);
                Assert.LessOrEqual(frame.rect.xMin,box.xMin);Assert.GreaterOrEqual(frame.rect.xMax,box.xMax);
                Assert.LessOrEqual(frame.rect.yMin,box.yMin);Assert.GreaterOrEqual(frame.rect.yMax,box.yMax);
                Assert.AreEqual(box.yMin,frame.rect.yMin+frame.pivot.y,.01f,"Feet on silhouette floor");
                Assert.That(frame.pivot.x,Is.InRange(0,frame.rect.width));
                if(d>0)Assert.Greater(box.center.x,boxes[r*8+d-1].center.x,"Direction order");
                if(r>0)Assert.Less(box.center.y,boxes[(r-1)*8+d].center.y,"Row order");
            }
        }
        [Test]public void UnevenRowsActuallyCrossTheOldGrid()
        {
            var t=Resources.Load<Texture2D>("Nivoria/FinishFamilyWalk");
            var boxes=NivoriaSpriteSlices.Measure(t.GetPixels32(),t.width,t.height,12);
            Assert.Greater(boxes[0].yMax-boxes[0].yMin,100);
            Assert.Less(boxes[0].yMin,t.height-t.height/12,"Old fixed row clipped the boots");
        }
        [TestCase(0)][TestCase(1)][TestCase(2)][TestCase(3)][TestCase(4)][TestCase(5)]
        public void VisibleFamilyHeightStaysStableAcrossWalkFrames(int kind)
        {
            var art=NivoriaFamilies.Art(kind);
            try{for(int pose=0;pose<4;pose++){
                string atlas=pose>=2?"FinishFamilyWalk":"FinishFamilies";int rows=pose>=2?12:6,row=pose>=2?kind*2+pose-2:kind;
                var texture=Resources.Load<Texture2D>("Nivoria/"+atlas);var ink=NivoriaSpriteSlices.Measure(texture.GetPixels32(),texture.width,texture.height,rows);
                // Measure opaque silhouette, not the transparent one-pixel safety border.
                float[] heights=new float[8];for(int d=0;d<8;d++)heights[d]=ink[row*8+d].height/art.Frames[pose*8+d].pixelsPerUnit;
                Array.Sort(heights);Assert.AreEqual(NivoriaFamilies.FamilyHeight(kind),(heights[3]+heights[4])*.5f,.055f);
            }}
            finally{UnityEngine.Object.DestroyImmediate(art);}
        }
        [TestCase(1)][TestCase(2)][TestCase(3)]public void BossPosesSharePixelsPerUnit(int kind)
        {
            var art=NivoriaFamilies.BossArt(kind);
            try{for(int d=0;d<8;d++){Assert.AreEqual(art.Frames[d].pixelsPerUnit,art.Frames[32+d].pixelsPerUnit);Assert.AreEqual(art.Frames[d].pixelsPerUnit,art.Frames[40+d].pixelsPerUnit);}}
            finally{UnityEngine.Object.DestroyImmediate(art);}
        }
        [Test]public void PartialSheetCannotSilentlyShiftAllDirections()
        {Assert.Throws<InvalidOperationException>(()=>NivoriaSpriteSlices.Measure(new Color32[1024],32,32,1));}
        [Test]public void OverlappingRectanglesCannotRenderTheNeighboursPixels()
        {
            var texture=new Texture2D(32,32);var labels=new int[1024];
            for(int y=2;y<29;y++)for(int x=2;x<13;x++)labels[y*32+x]=1;
            for(int y=12;y<17;y++)for(int x=21;x<26;x++)labels[y*32+x]=2;
            var sprite=UnityEngine.Sprite.Create(texture,new Rect(0,0,32,32),Vector2.zero,1);var mask=NivoriaSilhouetteMask.Build(labels,32);
            try{NivoriaSilhouetteMask.Register(sprite,mask,labels,32,1);for(int y=0;y<32;y++)for(int x=0;x<32;x++)Assert.AreEqual(labels[y*32+x]==1,NivoriaSilhouetteMask.Keeps(sprite,x,y));}
            finally{UnityEngine.Object.DestroyImmediate(sprite);UnityEngine.Object.DestroyImmediate(mask);UnityEngine.Object.DestroyImmediate(texture);}
        }
    }
}
