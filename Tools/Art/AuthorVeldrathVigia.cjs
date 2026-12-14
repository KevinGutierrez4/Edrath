'use strict';
// Locally authored pixel geometry; no image model, API, downloaded image or alteration of prior sprites.
const fs=require('node:fs'),path=require('node:path'),cp=require('node:child_process');
const {blank,encode,hash}=require('./BuildPixelMotionAssets.cjs');
const root=path.resolve(__dirname,'../..');
const relative='ArtDirection/candidates/Phase9Veldrath/vigia-v002';
const out=path.join(root,relative);
if(fs.existsSync(out))throw Error('Fresh candidate folder required; preserve earlier art.');
fs.mkdirSync(out,{recursive:true});
const C={edge:[23,29,25,255],bark:[74,65,43,255],lit:[111,101,67,255],shade:[46,46,34,255],moss:[65,82,49,255],mossLit:[102,119,67,255],sap:[159,170,96,255],eye:[214,214,144,255],hollow:[21,25,22,255]};
const W=128,H=144,S=33;
let faces=[],yaw=0,pose=0;
const rgba=v=>Buffer.from(v);
function project(p){const [x,y,z]=p,c=Math.cos(yaw),s=Math.sin(yaw);const x1=c*x+s*z,z1=-s*x+c*z;return[W/2+x1*S,12+y*S-z1*S*.12,z1];}
function face(points,colour){faces.push({points:points.map(project),colour,depth:points.map(project).reduce((a,p)=>a+p[2],0)/points.length});}
function limb(a,b,r,colour=C.bark){
  const d=b.map((v,i)=>v-a[i]),length=Math.hypot(...d),u=Math.abs(d[1]/length)>.85?[1,0,0]:[0,1,0];
  let t=[d[1]*u[2]-d[2]*u[1],d[2]*u[0]-d[0]*u[2],d[0]*u[1]-d[1]*u[0]];let n=Math.hypot(...t);t=t.map(v=>v/n);
  const v=[d[1]*t[2]-d[2]*t[1],d[2]*t[0]-d[0]*t[2],d[0]*t[1]-d[1]*t[0]].map(q=>q/length);
  const rings=[a,b].map((p,j)=>Array.from({length:7},(_,i)=>p.map((q,k)=>q+r*(j?.78:1)*(Math.cos(i*Math.PI*2/7)*t[k]+Math.sin(i*Math.PI*2/7)*v[k]))));
  for(let i=0;i<7;i++)face([rings[0][i],rings[0][(i+1)%7],rings[1][(i+1)%7],rings[1][i]],i<2?C.lit:i>4?C.shade:colour);
  face(rings[1],C.lit);
}
function chunk(center,r,colour=C.bark){
  const rings=[-.75,0,.78].map((h,j)=>Array.from({length:9},(_,i)=>[center[0]+Math.cos(i*Math.PI*2/9)*r[0]*(j===1?1:.7),center[1]+h*r[1],center[2]+Math.sin(i*Math.PI*2/9)*r[2]*(j===1?1:.7)]));
  for(let j=0;j<2;j++)for(let i=0;i<9;i++)face([rings[j][i],rings[j][(i+1)%9],rings[j+1][(i+1)%9],rings[j+1][i]],i<3?C.lit:i>6?C.shade:colour);
  face(rings[2],colour===C.moss?C.mossLit:C.lit);
}
function vigia(){
  const walk=pose===2?1:pose===3?-1:0,breath=pose===1?.018:0;
  const dead=pose===7,hit=pose===6,wind=pose===4,attack=pose===5;
  const hip=dead?.58:1.12,lean=dead?.65:attack?.29:hit?-.23:0;
  for(const side of [-1,1]){
    const knee=[side*.36,.58,walk*side*.18],foot=[side*.45,.13,-.06-walk*side*.3];
    limb([side*.27,hip,lean*.1],knee,.21);limb(knee,foot,.16);
    for(let t=0;t<3;t++)limb(foot,[side*.45+(t-1)*.16,.04,.28-t*.1-walk*side*.3],.07);
  }
  chunk([0,hip+.45+breath,lean], [.57,.67,.34]);
  // Visible layered bark plates and moss are volume, so back and side silhouettes are authored too.
  for(const side of [-1,1]){
    chunk([side*.44,hip+.88+breath,lean],[.31,.34,.35],C.moss);
    const shoulder=[side*.59,hip+.81+breath,lean];
    const elbow=[side*(wind?.86:attack?.48:.69),hip+(wind?1.25:attack?.4:.18),lean+(wind?-.25:attack?.6:walk*side*.12)];
    const wrist=[side*(wind?.86:attack?.34:.76),hip+(wind?1.68:attack?.1:-.37),lean+(wind?-.36:attack?.96:-walk*side*.23)];
    limb(shoulder,elbow,.21);limb(elbow,wrist,.17);
    chunk(wrist,[.21,.19,.19]);
    for(let t=0;t<3;t++)limb(wrist,[wrist[0]+(t-1)*.12,wrist[1]-.26,wrist[2]+.18],.05);
    for(let t=0;t<3;t++)limb([side*.43,hip+.86,lean-.05],[side*(.5+t*.13),hip+1.17+t*.15,lean-.18-t*.06],.075);
  }
  limb([0,hip+.93,lean],[0,hip+1.26,lean+.02],.2);
  chunk([0,hip+1.45+breath,lean+.04],[.31,.39,.26]);
  for(const side of [-1,1]){
    limb([side*.14,hip+1.66,lean-.03],[side*.38,hip+2.03,lean-.13],.085);
    limb([side*.32,hip+1.94,lean-.10],[side*.52,hip+2.08,lean+.05],.055);
    limb([side*.25,hip+1.86,lean-.10],[side*.17,hip+2.14,lean-.12],.048);
  }
  // Hollow face is recessed on +Z, absent from rear views; no face painted onto the back.
  face([[-.23,hip+1.48,lean+.277],[.23,hip+1.48,lean+.277],[.17,hip+1.23,lean+.277],[-.17,hip+1.23,lean+.277]],C.hollow);
  for(const side of [-1,1])face([[side*.07,hip+1.48,lean+.285],[side*.2,hip+1.45,lean+.285],[side*.16,hip+1.40,lean+.285],[side*.07,hip+1.42,lean+.285]],C.eye);
  limb([-.13,hip+.72,lean+.35],[.02,hip+.36,lean+.36],.025,C.sap);
  limb([.02,hip+.36,lean+.36],[-.04,hip+.14,lean+.32],.022,C.sap);
}
function pixel(im,x,y,c){x=Math.round(x);y=Math.round(y);if(x>=0&&x<im.w&&y>=0&&y<im.h)rgba(c).copy(im.rgba,((im.h-1-y)*im.w+x)*4);}
function line(im,a,b,c){const steps=Math.ceil(Math.max(Math.abs(a[0]-b[0]),Math.abs(a[1]-b[1])));for(let n=0;n<=steps;n++){const k=steps?n/steps:0;pixel(im,a[0]+(b[0]-a[0])*k,a[1]+(b[1]-a[1])*k,c);}}
function polygon(im,pts,c){
 const min=Math.max(0,Math.floor(Math.min(...pts.map(p=>p[1])))),max=Math.min(im.h-1,Math.ceil(Math.max(...pts.map(p=>p[1]))));
 for(let y=min;y<=max;y++){let cuts=[];for(let i=0;i<pts.length;i++){const a=pts[i],b=pts[(i+1)%pts.length];if((a[1]<=y&&b[1]>y)||(b[1]<=y&&a[1]>y))cuts.push(a[0]+(y-a[1])*(b[0]-a[0])/(b[1]-a[1]));}cuts.sort((a,b)=>a-b);for(let i=0;i+1<cuts.length;i+=2)for(let x=Math.ceil(cuts[i]);x<=Math.floor(cuts[i+1]);x++)pixel(im,x,y,c);}
 for(let i=0;i<pts.length;i++)line(im,pts[i],pts[(i+1)%pts.length],c);
}
const sheet=blank(W*8,H*8),entries=[];
for(pose=0;pose<8;pose++)for(let direction=0;direction<8;direction++){
 yaw=-direction*Math.PI/4;faces=[];vigia();const im=blank(W,H);
 faces.sort((a,b)=>a.depth-b.depth);for(const f of faces)polygon(im,f.points,f.colour);
 // One-pixel external silhouette, no smoothing, no alpha gradients.
 const original=Buffer.from(im.rgba);for(let y=1;y<H-1;y++)for(let x=1;x<W-1;x++)if(!original[(y*W+x)*4+3]){
   if([[-1,0],[1,0],[0,-1],[0,1]].some(([dx,dy])=>original[((y+dy)*W+x+dx)*4+3]))C.edge.forEach((v,k)=>im.rgba[(y*W+x)*4+k]=v);
 }
 for(let y=0;y<H;y++)im.rgba.copy(sheet.rgba,((pose*H+y)*sheet.w+direction*W)*4,y*W*4,(y+1)*W*4);
 let count=0,minX=W,maxX=-1,minY=H,maxY=-1;for(let y=0;y<H;y++)for(let x=0;x<W;x++)if(im.rgba[(y*W+x)*4+3]){count++;minX=Math.min(minX,x);maxX=Math.max(maxX,x);minY=Math.min(minY,y);maxY=Math.max(maxY,y);}
 if(count<400||minX<2||maxX>W-3||minY<2||maxY>H-3)throw Error('Clipped/empty candidate '+pose+'/'+direction);
 entries.push({pose,direction,pixels:count,bounds:[minX,minY,maxX,maxY],pivot:[64,12],pixelsPerUnit:33});
}
const png=relative+'/vigia.png',meta=relative+'/frames.json';fs.writeFileSync(path.join(root,png),encode(sheet));
fs.writeFileSync(path.join(root,meta),JSON.stringify({status:'candidate',source:'Locally authored parametric pixel geometry, no external services or prior character editing',reference:'GDDv3 §8.1 Vigía de Corteza; root-wall guardian',poses:['idleA','idleB','walkA','walkB','windup','strike','hurt','death'],directions:['Front','FrontLeft','Left','BackLeft','Back','BackRight','Right','FrontRight'],width:W,height:H,pixelsPerUnit:33,entries},null,2));
const record={id:'phase9/canonical/vigia-v002',kind:'sheet',status:'candidate',source:'authored',files:[{path:png,role:'preview'},{path:meta,role:'source'}],inputs:[{path:'Tools/Art/AuthorVeldrathVigia.cjs'}],tool:{skill:'art-asset-registry',script:'Tools/Art/AuthorVeldrathVigia.cjs'},links:[{rel:'made-under',to:'art:direction',rev:2}],gates:[{name:'complete-eight-poses-eight-views',value:entries.length,limit:64,pass:true},{name:'binary-alpha-and-clear-frame-margin',pass:true}],verdict:'green',note:'Candidate only. Requires source visual review and Unity/build review; no human approval inferred.'};
const manifest=path.join(out,'ledger-input.json');fs.writeFileSync(manifest,JSON.stringify(record,null,2));
const backup=path.join(root,'.phase-backups/Phase9ArtBefore_20261119_01');if(!fs.existsSync(backup)){fs.mkdirSync(backup,{recursive:true});fs.copyFileSync(path.join(root,'ArtDirection/assets.jsonl'),path.join(backup,'assets.jsonl'));}
const registry='C:/Users/Kevin/.agents/skills/art-asset-registry/scripts/registry.py';
cp.execFileSync('python',[registry,'record','--root',root,'--json',manifest],{stdio:'pipe'});
console.log(JSON.stringify({candidate:png,sha256:hash(path.join(root,png)),frames:64,approved:false}));
