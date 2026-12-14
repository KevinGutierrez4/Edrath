'use strict';
// Individual excess-jaw masks; preserve hands, all wood/metal and current canonical heads.
const fs=require('fs'),path=require('path'),crypto=require('crypto');
const {decode,encode,blank,pixel,put,names}=require('./BuildPixelMotionAssets.cjs');process.chdir(path.resolve(__dirname,'../..'));
const root='Docs/DevelopmentRoadmap/Phase2Review/AnatomyMotion',final=process.argv.includes('--final-candidate'),posed=process.argv.includes('--include-posed')||final,holes=process.argv.includes('--preserve-holes')||posed,caps=process.argv.includes('--limb-caps')||holes,components=process.argv.includes('--limb-components')||caps,strict=process.argv.includes('--strict-limbs'),out=root+(final?'/WeaponJawMasks07':posed?'/WeaponJawMasks06':holes?'/WeaponJawMasks05':caps?'/WeaponJawMasks04':components?'/WeaponJawMasks03':strict?'/WeaponJawMasks02':'/WeaponJawMasks01'),old=JSON.parse(fs.readFileSync(root+'/WeaponCervical01/registration.json')).entries,parts=JSON.parse(fs.readFileSync('Assets/Game/Art/ModularAppearance_v001/parts.json'));
const skin=new Set(['704b43','a8755f','cea184','edc8a0']),ink=new Set(['11151d','1e242b','303940','4b555b']);const hash=b=>crypto.createHash('sha256').update(b).digest('hex'),entries=[],rejected=[];
function save(p,b){fs.mkdirSync(path.dirname(p),{recursive:true});fs.writeFileSync(p,b,{flag:'wx'});}
for(const e of old){const s=parts.sources.find(s=>s.name===e.name);if(s.headPose?.enabled&&!posed||s.direction===4||e.handOverlap&&!caps){rejected.push({name:s.name,reason:s.headPose?.enabled?'Tilted head requires a separate mask':s.direction===4?'Nape is not a demonstrated duplicate face':'Hand proximity; preserve action'});continue;}
 const limbTop=Math.max(s.left[1],s.right[1],s.shoulderLeft[1],s.shoulderRight[1]);
 if(strict&&99+e.old.dy<limbTop+6){rejected.push({name:s.name,reason:'Raised/nearby arm requires a manually traced occlusion mask',bandBottom:99+e.old.dy,limbTop});continue;}
 const before=decode(e.path),ref=decode(e.reference),im={...before,rgba:Buffer.from(before.rgba)},proposal=decode(e.candidate),patch=e.changes,skinChanges=patch.filter(p=>skin.has(p.before.slice(0,6)));let oldMax=0,newMax=0;
 for(let y=99+e.old.dy;y<=107+e.old.dy;y++){let a=0,b=0;for(let x=Math.round(s.head[0])-17;x<=s.head[0]+17;x++){const c=pixel(before,x,y),d=pixel(proposal,x,y);if(c&&skin.has(c.subarray(0,3).toString('hex')))a++;if(d&&skin.has(d.subarray(0,3).toString('hex')))b++;}oldMax=Math.max(oldMax,a);newMax=Math.max(newMax,b);}
 if(skinChanges.length<8||oldMax<12||oldMax-newMax<5){rejected.push({name:s.name,reason:'No sufficiently broad duplicate-jaw witness',skinChanges:skinChanges.length,oldMax,newMax});continue;}
 const protectedSkin=new Set();
 if(components){const seen=new Set();for(let y=0;y<before.h;y++)for(let x=0;x<before.w;x++){
  const c=pixel(before,x,y),key=y*before.w+x;if(!c||seen.has(key)||!skin.has(c.subarray(0,3).toString('hex')))continue;const points=[[x,y]];seen.add(key);
  for(let i=0;i<points.length;i++){const [a,b]=points[i];for(let yy=b-1;yy<=b+1;yy++)for(let xx=a-1;xx<=a+1;xx++){if(xx<0||xx>=before.w||yy<0||yy>=before.h)continue;const k=yy*before.w+xx,q=pixel(before,xx,yy);if(q&&!seen.has(k)&&skin.has(q.subarray(0,3).toString('hex'))){seen.add(k);points.push([xx,yy]);}}}
  const minY=Math.min(...points.map(p=>p[1])),arm=points.some(([a,b])=>[s.left,s.right].some(h=>Math.abs(a-h[0])<=7&&Math.abs(b-h[1])<=7))||minY<99+e.old.dy-3&&points.some(([a,b])=>[s.shoulderLeft,s.shoulderRight].some(h=>Math.abs(a-h[0])<=6&&Math.abs(b-h[1])<=5))||minY<s.cut-16&&points.some(([a])=>Math.abs(a-s.neck[0])>=14);
  if(arm)for(const [a,b]of points)if(!caps||b<=limbTop+6||[s.left,s.right].some(h=>Math.abs(a-h[0])<=8&&Math.abs(b-h[1])<=8))protectedSkin.add(b*before.w+a);
 }}
 const allowedSkin=skinChanges.filter(p=>!protectedSkin.has(p.y*before.w+p.x));
 if(components&&allowedSkin.length<8){rejected.push({name:s.name,reason:'Candidate skin belongs to a hand/arm component',protectedSkin:protectedSkin.size});continue;}
 const mask=patch.filter(p=>skin.has(p.before.slice(0,6))&&!protectedSkin.has(p.y*before.w+p.x)||ink.has(p.before.slice(0,6))&&allowedSkin.some(q=>Math.abs(p.x-q.x)<=1&&Math.abs(p.y-q.y)<=1)&&![-1,0,1].some(dy=>[-1,0,1].some(dx=>protectedSkin.has((p.y+dy)*before.w+p.x+dx))));
 const changes=[];for(const p of mask){const c=pixel(before,p.x,p.y)||Buffer.alloc(4),d=Buffer.from(p.after,'hex');if(!c.equals(d)){put(im,p.x,p.y,d);changes.push(p);}}
 let finalChanges=changes;
 if(holes){
  const exterior=new Set(),queue=[];const add=(x,y)=>{const k=y*im.w+x;if(x>=0&&x<im.w&&y>=0&&y<im.h&&!pixel(im,x,y)&&!exterior.has(k)){exterior.add(k);queue.push([x,y]);}};
  for(let x=0;x<im.w;x++){add(x,0);add(x,im.h-1);}for(let y=0;y<im.h;y++){add(0,y);add(im.w-1,y);}
  for(let i=0;i<queue.length;i++){const[x,y]=queue[i];for(const[dx,dy]of [[-1,0],[1,0],[0,-1],[0,1]])add(x+dx,y+dy);}
  const earth=new Set(['2a2324','45352d','674b38','916c49',...(final?['66716f','8a958a','b1bba4','d9dfc4']:[])]),restore=new Set();
  for(const p of changes)if(p.after.endsWith('00')&&!exterior.has(p.y*im.w+p.x)||ink.has(p.before.slice(0,6))&&[-1,0,1].some(dy=>[-1,0,1].some(dx=>{const c=pixel(before,p.x+dx,p.y+dy);return c&&earth.has(c.subarray(0,3).toString('hex'));})))restore.add(p.y*im.w+p.x);
  for(const p of changes)if(restore.has(p.y*im.w+p.x))put(im,p.x,p.y,Buffer.from(p.before,'hex'));finalChanges=changes.filter(p=>!restore.has(p.y*im.w+p.x));
  if(final){
   // Restoring protected ink may close an exterior channel. Recompute after every
   // restoration round; a one-pass flood cannot guarantee the final topology.
   for(let pass=0;pass<=changes.length;pass++){
    exterior.clear();queue.length=0;for(let x=0;x<im.w;x++){add(x,0);add(x,im.h-1);}for(let y=0;y<im.h;y++){add(0,y);add(im.w-1,y);}for(let i=0;i<queue.length;i++){const[x,y]=queue[i];for(const[dx,dy]of [[-1,0],[1,0],[0,-1],[0,1]])add(x+dx,y+dy);}
    const newlyEnclosed=finalChanges.filter(p=>p.after.endsWith('00')&&!exterior.has(p.y*im.w+p.x));if(!newlyEnclosed.length)break;
    for(const p of newlyEnclosed){put(im,p.x,p.y,Buffer.from(p.before,'hex'));restore.add(p.y*im.w+p.x);}finalChanges=changes.filter(p=>!restore.has(p.y*im.w+p.x));
    if(pass===changes.length)throw Error('Topology restoration did not converge '+s.name);
   }
  }
 }
 const candidate=out+'/Frames/'+s.name+'.png';save(candidate,encode(im));entries.push({...e,candidate,after:hash(fs.readFileSync(candidate)),afterRgba:hash(im.rgba),changes:finalChanges,referenceSha256:hash(fs.readFileSync(e.reference)),evidence:{oldMaxSkinWidth:oldMax,referenceMaxSkinWidth:newMax,skinChanges:skinChanges.length},protectedMaterials:'Every non-skin pixel except adjacent ink contour is byte-identical. Wood and metal palette pixels retained.'});
}
for(const family of ['Staff','Axe','Rapier','Bow']){const sheet=blank(1280,1120);for(let d=0;d<8;d++)for(let f=0;f<8;f++){const s=parts.sources.find(s=>s.name===family+'_'+names[d]+'_'+f),e=entries.find(e=>e.name===s.name),im=decode(e?e.candidate:s.path),cx=Math.round(s.head[0]),cy=Math.round(s.neck[1]);for(let y=0;y<70;y++)for(let x=0;x<80;x++){const c=pixel(im,cx-40+x,cy-30+y);if(c)for(let yy=0;yy<2;yy++)for(let xx=0;xx<2;xx++)put(sheet,f*160+x*2+xx,(7-d)*140+y*2+yy,c);}}save(out+'/'+family+'-head-torso.png',encode(sheet));}
save(out+'/registration.json',JSON.stringify({utc:new Date().toISOString(),status:'candidate-not-promoted',entries,rejected},null,2)+'\n');console.log(JSON.stringify({out,selected:entries.length,byWeapon:Object.fromEntries(['Staff','Axe','Rapier','Bow'].map(w=>[w,entries.filter(e=>e.name.startsWith(w+'_')).length]))}));
