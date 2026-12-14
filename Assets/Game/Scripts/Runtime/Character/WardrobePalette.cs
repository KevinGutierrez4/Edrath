using System;
using System.Collections.Generic;
using UnityEngine;
namespace Edrath.Character
{
    public static class WardrobePalette
    {
        public static readonly string[] Ids={"original","forest","slate","earth","stone"};
        public static readonly string[] Names={"Original","Bosque","Pizarra","Cuero","Ceniza"};
        private static readonly string[][] ramps={new[]{"172A25","284235","3F5B42","64805A"},new[]{"273743","3C5362","607A85","93AAAC"},new[]{"2A2324","45352D","674B38","916C49"},new[]{"66716F","8A958A","B1BBA4","D9DFC4"}};
        private static readonly Color32[][] colors=Array.ConvertAll(ramps,r=>Array.ConvertAll(r,s=>{ColorUtility.TryParseHtmlString("#"+s,out var c);return(Color32)c;}));
        public static bool Valid(string id)=>Array.IndexOf(Ids,id)>=0;
        public static byte Region(Color32 color){if(color.a==0)return 0;for(int ramp=0;ramp<colors.Length;ramp++)for(int shade=0;shade<4;shade++)if(Equal(color,colors[ramp][shade]))return(byte)(((ramp<2?1:ramp==2?2:3)<<4)|(shade+1));return 0;}
        private static bool Equal(Color32 a,Color32 b)=>a.r==b.r&&a.g==b.g&&a.b==b.b;
        public static Color32 Tint(Color32 original,byte region,GarmentSelection selection){int group=region>>4,shade=(region&15)-1;string dye=group==1?selection.cloth:group==2?selection.leather:group==3?selection.trim:"original";int index=Array.IndexOf(Ids,dye)-1;return index>=0&&shade>=0&&shade<4?colors[index][shade]:original;}
        public static string Pack(byte[] bytes){var result=new List<byte>();for(int i=0;i<bytes.Length;){byte value=bytes[i];int count=1;while(i+count<bytes.Length&&bytes[i+count]==value&&count<255)count++;result.Add((byte)count);result.Add(value);i+=count;}return Convert.ToBase64String(result.ToArray());}
        public static byte[] Unpack(string packed,int length){var result=new byte[length];if(string.IsNullOrEmpty(packed))return result;var bytes=Convert.FromBase64String(packed);if(bytes.Length%2!=0)throw new ArgumentException("Invalid mask encoding");int i=0;for(int p=0;p<bytes.Length;p+=2){int count=bytes[p];if(count==0||i+count>length)throw new ArgumentException("Invalid mask size");for(int n=0;n<count;n++)result[i++]=bytes[p+1];}if(i!=length)throw new ArgumentException("Incomplete mask");return result;}
    }
}
