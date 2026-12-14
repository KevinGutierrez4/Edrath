using System.Collections.Generic;
using UnityEngine;

namespace Edrath.Nivoria
{
    // Runtime label map, not a replacement image: original colour/UV data stays untouched.
    public static class NivoriaSilhouetteMask
    {
        sealed class Binding { public Texture2D Mask;public int[] Labels;public int Own,Width; }
        static readonly Dictionary<Sprite,Binding> frames=new Dictionary<Sprite,Binding>();
        public static Texture2D Build(int[] labels,int width)
        {
            var pixels=new Color32[labels.Length];
            for(int i=0;i<labels.Length;i++)
            {
                if(labels[i]>65535)throw new System.InvalidOperationException("Silhouette label limit exceeded");
                pixels[i]=new Color32((byte)(labels[i]&255),(byte)(labels[i]>>8),0,255);
            }
            var mask=new Texture2D(width,labels.Length/width,TextureFormat.RGBA32,false,true);
            mask.name="Nivoria silhouette IDs";mask.filterMode=FilterMode.Point;mask.wrapMode=TextureWrapMode.Clamp;
            mask.SetPixels32(pixels);mask.Apply(false,true);return mask;
        }
        public static void Register(Sprite sprite,Texture2D mask,int[] labels,int width,int own)
            =>frames.Add(sprite,new Binding{Mask=mask,Labels=labels,Width=width,Own=own});
        public static bool Keeps(Sprite sprite,int x,int y)=>frames.TryGetValue(sprite,out var b)&&b.Labels[y*b.Width+x]==b.Own;
        public static void Bind(SpriteRenderer renderer,MaterialPropertyBlock block)
        {
            renderer.GetPropertyBlock(block);
            if(renderer.sprite!=null&&frames.TryGetValue(renderer.sprite,out var b))
            {block.SetTexture("_SilhouetteMask",b.Mask);block.SetFloat("_SilhouetteId",b.Own);}
            else block.SetFloat("_SilhouetteId",0);
            renderer.SetPropertyBlock(block);
        }
    }
    [DefaultExecutionOrder(340)]public sealed class NivoriaSilhouetteBinding:MonoBehaviour
    {
        SpriteRenderer renderer;Sprite previous;MaterialPropertyBlock block;
        void Awake(){renderer=GetComponent<SpriteRenderer>();block=new MaterialPropertyBlock();}
        void LateUpdate(){if(renderer!=null&&renderer.sprite!=previous){previous=renderer.sprite;NivoriaSilhouetteMask.Bind(renderer,block);}}
    }
}
