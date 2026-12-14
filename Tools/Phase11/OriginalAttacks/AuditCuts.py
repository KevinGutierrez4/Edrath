from pathlib import Path
import json
from PIL import Image
base=Path('.phase-evidence/XalkoraOriginalAttacks_20261208')
names=['Hunter','Insect','Priest','Mimic','Chimera','Herald','Devorarramas','Matriarch','Oracle','Mother02']
report=[]
for name in names:
 im=Image.open(f'Assets/Game/Resources/Phase11/Creatures/{name}.png').convert('RGBA');w,h=im.size
 alpha=im.getchannel('A');pix=alpha.load();before=json.loads(Path(f'Assets/Game/Resources/Phase11/Creatures/{name}-metrics.json').read_text())
 cuts=[];touch=[];newtouch=[]
 # A metadata cut may move only into a fully empty separating scan line. Never trim
 # a colored edge merely to make a test green; unresolved full silhouettes stay flagged.
 for col in range(8):
  x0=round(col*w/8);x1=round((col+1)*w/8)
  boundaries=[0]
  for r in range(1,8):
   expected=round(r*h/8);reach=int(h/8*.23)
   options=[]
   for y in range(expected-reach,expected+reach+1):
    count=sum(pix[x,y]>=128 for x in range(x0,x1))
    options.append((count,abs(y-expected),y))
   count,_,best=min(options);boundaries.append(best if count==0 else expected)
  boundaries.append(h)
  for row in range(8):
   i=row*8+col;old=before['cells'][i];oldtop=h-old['y']-old['h'];oldbottom=h-old['y']
   def hits(a,b):
    return sum(pix[x,a]>=128 for x in range(x0,x1))+sum(pix[x,b-1]>=128 for x in range(x0,x1))+sum(pix[x0,y]>=128 or pix[x1-1,y]>=128 for y in range(a,b))
   oldhits=hits(oldtop,oldbottom);a,b=boundaries[row],boundaries[row+1]
   xx=[]
   for expected in (x0,x1):
    options=[];reach=int(w/8*.23)
    for x in range(max(0,expected-reach),min(w,expected+reach+1)):
     options.append((sum(pix[x,y]>=128 for y in range(a,b)),abs(x-expected),x))
    count,_,best=min(options);xx.append(best if count==0 else expected)
   left,right=xx
   if right==w-1:right=w
   nh=sum(pix[x,a]>=128 or pix[x,b-1]>=128 for x in range(left,right))+sum(pix[left,y]>=128 or pix[right-1,y]>=128 for y in range(a,b))
   if oldhits:touch.append({'frame':i,'edgePixelsAllFour':oldhits})
   if nh:newtouch.append({'frame':i,'edgePixelsAllFour':nh})
   cuts.append({'frame':i,'x':left,'y':h-b,'w':right-left,'h':b-a,'beforeTop':oldtop,'top':a})
 report.append({'id':name,'dimensions':[w,h],'oldEdgeFrames':touch,'proposedEdgeFrames':newtouch,'cuts':sorted(cuts,key=lambda x:x['frame'])})
(base/'CutAudit.json').write_text(json.dumps(report,indent=2))
for r in report:print(r['id'],'old',len(r['oldEdgeFrames']),'proposed',len(r['proposedEdgeFrames']),'changed',sum(c['beforeTop']!=c['top'] for c in r['cuts']))
