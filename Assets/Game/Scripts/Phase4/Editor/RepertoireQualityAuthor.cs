using System;
using System.IO;
using UnityEditor;
using UnityEngine;
namespace Edrath.Enemies.Editor
{
    public static class RepertoireQualityAuthor
    {
        static float Hash(int x,int y,int z)
        {uint n=(uint)((x&7)*73856093^(y&7)*19349663^(z&7)*83492791);n=(n^(n>>13))*1274126177;return (n&65535)/65535f;}
        static float Noise(float x,float y,float z)
        {
            int ix=Mathf.FloorToInt(x),iy=Mathf.FloorToInt(y),iz=Mathf.FloorToInt(z);float S(float t)=>t*t*(3-2*t);
            float a=S(x-ix),b=S(y-iy),c=S(z-iz);
            float Plane(int k)=>Mathf.Lerp(Mathf.Lerp(Hash(ix,iy,k),Hash(ix+1,iy,k),a),Mathf.Lerp(Hash(ix,iy+1,k),Hash(ix+1,iy+1,k),a),b);
            return Mathf.Lerp(Plane(iz),Plane(iz+1),c);
        }
        public static void Create()
        {
            const string path="Assets/Game/Resources/RepertoireFinish_v002/Density.asset";if(File.Exists(path))throw new IOException("Preserve prior texture");
            const int size=64;var texture=new Texture3D(size,size,size,TextureFormat.RGBA32,true){name="Authored seamless spatial grain",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Bilinear};var pixels=new Color[size*size*size];
            for(int z=0;z<size;z++)for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                float a=x*8f/size,b=y*8f/size,c=z*8f/size;
                pixels[x+size*(y+size*z)]=new Color(Noise(a,b,c),Noise(a+2.1f,b+.9f,c+4.3f),Noise(a*2,b*2,c*2),Noise(a+.3f,b+4,c+2));
            }
            texture.SetPixels(pixels);texture.Apply(true,false);AssetDatabase.CreateAsset(texture,path);AssetDatabase.SaveAssets();
            var output="Docs/VFX/RepertoireQuality_20261207/TextureCreated.json";File.WriteAllText(output,"{\"success\":true,\"size\":64,\"voxels\":262144,\"channels\":4,\"source\":\"authored deterministic periodic 3D noise; no external image or package\"}");
        }
    }
}
