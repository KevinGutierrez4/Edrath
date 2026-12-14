"""Prepare source candidates only; promotion occurs after the current Unity test."""
from pathlib import Path
root=Path(__file__).resolve().parents[2]
p=root/'Assets/Game/Scripts/Phase8/Runtime/AtlasModuleBatch.cs'
s=p.read_text(encoding='utf8')
s=s.replace('static Rect[] Bounds(Texture2D texture)','public static Rect[] IllustrationBounds(Texture2D texture)')
s=s.replace('xmax=x0,ymax=y0,best=0;', 'xmax=x0,ymax=y0,best=0,bestSeed=-1;')
s=s.replace('if(count>best){best=count;', 'if(count>best){best=count;bestSeed=(y0+sy)*texture.width+x0+sx;')
old='''                if(xmax<=xmin||ymax<=ymin)throw new InvalidOperationException("Empty illustrated atlas module "+row+":"+col);'''
new='''                // A cell finds the intended connected prop; it must not crop that prop.
                // Continue its flood in the full source image, including overhanging towers.
                // Alpha-separated neighbours still cannot join this component.
                if(bestSeed>=0){
                    var visited=new HashSet<int>();queue.Clear();queue.Enqueue(bestSeed);visited.Add(bestSeed);
                    while(queue.Count>0){int at=queue.Dequeue(),x=at%texture.width,y=at/texture.width;xmin=Math.Min(xmin,x);xmax=Math.Max(xmax,x);ymin=Math.Min(ymin,y);ymax=Math.Max(ymax,y);
                        void VisitGlobal(int xx,int yy){if(xx<0||yy<0||xx>=texture.width||yy>=texture.height)return;int id=yy*texture.width+xx;if(pixels[id].a<=70||!visited.Add(id))return;queue.Enqueue(id);}
                        VisitGlobal(x-1,y);VisitGlobal(x+1,y);VisitGlobal(x,y-1);VisitGlobal(x,y+1);
                    }
                }
                if(xmax<=xmin||ymax<=ymin)throw new InvalidOperationException("Empty illustrated atlas module "+row+":"+col);'''
assert old in s;s=s.replace(old,new).replace('var bounds=Bounds(texture);','var bounds=IllustrationBounds(texture);')
s=s.replace('Add(i==4?0:1,s.uv,i==4?23:12);', 'Add(i==4?0:1,s.uv,region==0?(i==4?20.6f:16.36f):(i==4?23:12));')
(root/'Tools/Authoring/AtlasModuleBatch.cs.txt').write_text(s,encoding='utf8')
print('Atlas source candidate prepared; Assets untouched')
