using System.Collections.Generic;
using UnityEngine;
namespace Edrath.Veldrath
{
    // Verification-only pixel topology check; never runs in the normal frame loop.
    public static class NpcHeadContact
    {
        public static bool Connected(Sprite sprite)
        {
            var pixels=sprite.texture.GetPixels32();int w=sprite.texture.width,h=sprite.texture.height,seed=-1,top=-1;for(int y=h-1;y>=0&&seed<0;y--)for(int x=0;x<w;x++)if(pixels[y*w+x].a>=128){seed=y*w+x;top=y;break;}if(seed<0)return false;
            var seen=new bool[w*h];var queue=new Queue<int>();queue.Enqueue(seed);seen[seed]=true;while(queue.Count>0){int i=queue.Dequeue(),x=i%w,y=i/w;if(y<=top-40)return true;for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++){int xx=x+dx,yy=y+dy,n=yy*w+xx;if(xx>=0&&xx<w&&yy>=0&&yy<h&&!seen[n]&&pixels[n].a>=128){seen[n]=true;queue.Enqueue(n);}}}return false;
        }
        public static void VerifyBanks(System.Action<bool,string> check)
        {foreach(var role in Resources.Load<RegionalUrbanNpcCatalogue>("F9UrbanNpcCatalogue").Entries)for(int p=0;p<2;p++)for(int d=0;d<8;d++)check(Connected(role.Art.Frame(p,d)),"Opaque head/torso connection: "+role.Label+" pose"+p+" view"+d);}
    }
}
