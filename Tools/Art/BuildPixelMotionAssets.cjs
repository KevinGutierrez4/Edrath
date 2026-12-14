'use strict';
const fs = require('node:fs'), path = require('node:path'), zlib = require('node:zlib'), crypto = require('node:crypto');
const root = path.resolve(__dirname, '../..');
const names = ['Front','FrontLeft','Left','BackLeft','Back','BackRight','Right','FrontRight'];
const output = 'Assets/Game/Art/Phase2PixelMotion/Frames';
const review = 'ArtDirection/review/Phase2Motion_v002';
const hash = p => crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const crcTable = Array.from({length:256}, (_, n) => {let c=n; for(let k=0;k<8;k++)c=c&1?0xEDB88320^(c>>>1):c>>>1;return c>>>0;});
function crc(bytes){let c=0xFFFFFFFF;for(const b of bytes)c=crcTable[(c^b)&255]^(c>>>8);return(c^0xFFFFFFFF)>>>0;}
function chunk(type, data){const tag=Buffer.from(type), length=Buffer.alloc(4), checksum=Buffer.alloc(4);length.writeUInt32BE(data.length);checksum.writeUInt32BE(crc(Buffer.concat([tag,data])));return Buffer.concat([length,tag,data,checksum]);}
function decode(file){
  const b=fs.readFileSync(file), idat=[];let w,h,channels;
  if(b.subarray(0,8).toString('hex')!=='89504e470d0a1a0a')throw Error('Not a PNG');
  for(let p=8;p<b.length;){const n=b.readUInt32BE(p), t=b.toString('ascii',p+4,p+8), d=b.subarray(p+8,p+8+n);
    if(t==='IHDR'){w=d.readUInt32BE(0);h=d.readUInt32BE(4);if(d[8]!==8||d[9]!==6||d[12]!==0)throw Error('Expected RGBA8 non-interlaced');channels=4;}
    if(t==='IDAT')idat.push(d);p+=n+12;
  }
  const bytes=zlib.inflateSync(Buffer.concat(idat)), rgba=Buffer.alloc(w*h*4);let p=0;
  const paeth=(a,b,c)=>{const n=a+b-c,x=Math.abs(n-a),y=Math.abs(n-b),z=Math.abs(n-c);return x<=y&&x<=z?a:y<=z?b:c;};
  for(let y=0;y<h;y++){const f=bytes[p++];for(let x=0;x<w*channels;x++){
    const a=x>=4?rgba[y*w*4+x-4]:0,b=y?rgba[(y-1)*w*4+x]:0,c=y&&x>=4?rgba[(y-1)*w*4+x-4]:0;
    rgba[y*w*4+x]=(bytes[p++]+[0,a,b,(a+b)>>1,paeth(a,b,c)][f])&255;
  }}return{w,h,rgba};
}
function raw(image){const b=Buffer.alloc((image.w*4+1)*image.h);for(let y=0;y<image.h;y++)image.rgba.copy(b,y*(image.w*4+1)+1,y*image.w*4,(y+1)*image.w*4);return zlib.deflateSync(b,{level:9});}
function header(w,h){const b=Buffer.alloc(13);b.writeUInt32BE(w);b.writeUInt32BE(h,4);b[8]=8;b[9]=6;return b;}
function encode(image){return Buffer.concat([Buffer.from('89504e470d0a1a0a','hex'),chunk('IHDR',header(image.w,image.h)),chunk('IDAT',raw(image)),chunk('IEND',Buffer.alloc(0))]);}
function save(relative,bytes){const p=path.join(root,relative);if(fs.existsSync(p)){
    if(!fs.readFileSync(p).equals(bytes)){
      const owned=relative.startsWith(output+'/')||relative.startsWith(review+'/')||relative==='ArtDirection/candidates/Phase2Motion_v002/frames.json';
      if(!process.argv.includes('--revise')||!owned)throw Error('Refusing to replace existing asset: '+relative);
      const archive=path.join(root,'ArtDirection/candidates/Phase2Motion_v002/rig_pass01',relative.replaceAll('/','__'));
      fs.mkdirSync(path.dirname(archive),{recursive:true});if(!fs.existsSync(archive))fs.copyFileSync(p,archive);
      fs.writeFileSync(p,bytes);
    }
    return;
  }fs.mkdirSync(path.dirname(p),{recursive:true});fs.writeFileSync(p,bytes);
}
function pixel(image,x,y){if(x<0||x>=image.w||y<0||y>=image.h)return null;const i=((image.h-1-y)*image.w+x)*4;return image.rgba[i+3]?image.rgba.subarray(i,i+4):null;}
function put(image,x,y,p){if(p&&x>=0&&x<image.w&&y>=0&&y<image.h)p.copy(image.rgba,((image.h-1-y)*image.w+x)*4);}
function blank(w=96,h=128){return{w,h,rgba:Buffer.alloc(w*h*4)};}
function maskParts(direction){
  const profile=direction===2||direction===6;
  const arm=(x,y)=>{
    if(y<49||y>85)return false;
    if(!profile)return x<37||x>58;
    const sx=direction===6?95-x:x;
    return sx>=(y<63?44:47)&&sx<=(y<63?56:61);
  };
  return{
    head:(x,y)=>y>=92,
    body:(x,y)=>y>=48&&y<92&&!arm(x,y),
    leftArm:(x,y)=>arm(x,y)&&(profile?direction===6:x<48),
    rightArm:(x,y)=>arm(x,y)&&(profile?direction===2:x>=48),
    leftLeg:(x,y)=>y<54&&x<48&&!arm(x,y),
    rightLeg:(x,y)=>y<54&&x>=48&&!arm(x,y),
    arm,profile
  };
}
function transform(source, target, mask, angle=0, px=48,py=50, dx=0,dy=0){
  const c=Math.cos(angle),s=Math.sin(angle);
  for(let y=0;y<128;y++)for(let x=0;x<96;x++){
    const ax=x-px-dx,ay=y-py-dy;
    const sx=Math.round(c*ax+s*ay+px),sy=Math.round(-s*ax+c*ay+py);
    if(mask(sx,sy)){const p=pixel(source,sx,sy);if(p)put(target,x,y,p);}
  }
}
function minimumY(source,mask,angle,px,py){let result=128;const c=Math.cos(angle),s=Math.sin(angle);
  for(let y=0;y<54;y++)for(let x=0;x<96;x++)if(mask(x,y)&&pixel(source,x,y))result=Math.min(result,Math.round(s*(x-px)+c*(y-py)+py));
  return result;
}
function frame(source,direction,gait,index){
  if(gait==='Idle'&&index===0)return{image:{w:96,h:128,rgba:Buffer.from(source.rgba)},bodyOffset:0,bodyOffsetX:0,flight:0};
  const out=blank(), masks=maskParts(direction), phase=index/8, side=Math.abs(Math.sin(direction*Math.PI/4));
  const front=Math.cos(direction*Math.PI/4)>=0;
  const actorPhase=front?Math.PI:0, leftPhase=phase*2*Math.PI+actorPhase;
  const idle=gait==='Idle', run=gait==='Run', facing=direction>=1&&direction<=3?-1:1;
  const amplitude=(run?24:16)*Math.PI/180*(.2+.8*side);
  const leftAngle=idle?0:Math.cos(leftPhase)*amplitude*facing, rightAngle=-leftAngle;
  const leftSwing=idle?0:Math.max(0,-Math.sin(leftPhase)), rightSwing=idle?0:Math.max(0,Math.sin(leftPhase));
  const stanceLeft=leftSwing<=rightSwing;
  let offset=idle?0:4-minimumY(source,stanceLeft?masks.leftLeg:masks.rightLeg,stanceLeft?leftAngle:rightAngle,stanceLeft?42:54,50);
  const flight=run&&(index===3||index===7)?1:0;
  offset+=flight;
  const breathing=idle?[0,0,1,1,2,1,1,0][index]:0;
  const lean=run?Math.round(facing*2*side):0;
  const lift=run?7:4;
  transform(source,out,masks.leftLeg,leftAngle,42,50,0,offset+Math.round(leftSwing*lift));
  transform(source,out,masks.rightLeg,rightAngle,54,50,0,offset+Math.round(rightSwing*lift));
  const armAngle=idle?0:Math.sin(leftPhase)*(run?23:12)*Math.PI/180*(.35+.65*side)*facing;
  // Far arm precedes torso. Head/torso pixels always come from the approved source without redraw.
  const drawArm=(mask,angle,shoulderX)=>{
    transform(source,out,(x,y)=>mask(x,y)&&y>=66,angle,shoulderX,84,lean,offset+breathing);
    const bend=run?facing*side*35*Math.PI/180:0,total=angle+bend;
    const dx=18*(Math.sin(angle)-Math.sin(total)),dy=-18*(Math.cos(angle)-Math.cos(total));
    transform(source,out,(x,y)=>mask(x,y)&&y<68,total,shoulderX,84,lean+dx,offset+breathing+dy);
  };
  drawArm(masks.leftArm,armAngle,masks.profile?41:33);
  transform(source,out,masks.body,0,48,50,lean,offset+breathing);
  if(masks.profile){
    // Reconstruct only the formerly occluded tunic using the same row's approved cloth pixels.
    const lo=direction===2?37:42,hi=direction===2?53:58,sampleX=direction===2?40:55;
    for(let y=50;y<=85;y++)for(let x=lo;x<=hi;x++)if(masks.arm(x,y))put(out,x+lean,y+offset+breathing,pixel(source,sampleX,y));
  }
  drawArm(masks.rightArm,-armAngle,masks.profile?54:63);
  transform(source,out,masks.head,0,48,92,lean,offset+breathing);
  return{image:out,bodyOffset:offset+breathing,bodyOffsetX:lean,flight};
}
function apng(images,fps){
  const control=Buffer.alloc(8);control.writeUInt32BE(images.length);let sequence=0;
  const parts=[Buffer.from('89504e470d0a1a0a','hex'),chunk('IHDR',header(images[0].w,images[0].h)),chunk('acTL',control)];
  images.forEach((image,i)=>{const fc=Buffer.alloc(26);fc.writeUInt32BE(sequence++);fc.writeUInt32BE(image.w,4);fc.writeUInt32BE(image.h,8);fc.writeUInt16BE(1,20);fc.writeUInt16BE(fps,22);fc[24]=0;fc[25]=0;parts.push(chunk('fcTL',fc));
    if(!i)parts.push(chunk('IDAT',raw(image)));else{const seq=Buffer.alloc(4);seq.writeUInt32BE(sequence++);parts.push(chunk('fdAT',Buffer.concat([seq,raw(image)])));}
  });parts.push(chunk('IEND',Buffer.alloc(0)));return Buffer.concat(parts);
}
module.exports={decode,encode,blank,pixel,put,apng,hash,names};
if(require.main!==module)return;
const sources=names.map(name=>{const p='Assets/Game/Art/Phase2PixelProbe/Sprites/Probe_'+name+'.png';return{name,path:p,sha256:hash(path.join(root,p)),image:decode(path.join(root,p))};});
if(process.argv.includes('--inspect')){
  for(const source of sources){const rows=[];for(const y of [52,56,60,64,68,72,76,80,84]){
    const xs=[];for(let x=0;x<96;x++){const p=pixel(source.image,x,y);if(p&&['704b43','a8755f','cea184','edc8a0'].includes(p.subarray(0,3).toString('hex')))xs.push(x);}
    rows.push({y,skinX:xs});
  }console.log(JSON.stringify({view:source.name,rows}));}process.exit(0);
}
const anchor=blank(864,1152);
sources.forEach((source,index)=>{const col=index%3,row=Math.floor(index/3);for(let y=0;y<128;y++)for(let x=0;x<96;x++){
  const p=pixel(source.image,x,y);if(p)for(let yy=0;yy<3;yy++)for(let xx=0;xx<3;xx++)put(anchor,col*288+x*3+xx,(2-row)*384+y*3+yy,p);
}});
save('ArtDirection/anchors/Protagonist_v001_pixel_anchor.png',encode(anchor));
if(process.argv.includes('--anchor')){console.log('Approved-pixel anchor created; no animation assets written.');process.exit(0);}
if(!process.argv.includes('--legacy-cutout'))throw Error('Cutout experiment is not the integration source. Use BuildPixelMotionSheets.cjs.');
const frames=[];
for(let direction=0;direction<8;direction++)for(const gait of ['Idle','Walk','Run']){
  const images=[];
  for(let i=0;i<8;i++){
    const pose=frame(sources[direction].image,direction,gait,i), p=output+'/'+gait+'_'+names[direction]+'_'+i+'.png';
    save(p,encode(pose.image));images.push(pose.image);
    frames.push({gait,direction,name:names[direction],frame:i,path:p,bodyOffset:pose.bodyOffset,bodyOffsetX:pose.bodyOffsetX,flight:pose.flight,sha256:hash(path.join(root,p))});
  }
  save(review+'/'+gait+'_'+names[direction]+'.png',apng(images,gait==='Idle'?5:gait==='Walk'?14:19));
  const contact=blank(768,512);
  images.forEach((image,index)=>{for(let y=0;y<128;y++)for(let x=0;x<96;x++){
    const p=pixel(image,x,y);if(p)for(let dy=0;dy<2;dy++)for(let dx=0;dx<2;dx++)
      put(contact,(index%4)*192+x*2+dx,(1-Math.floor(index/4))*256+y*2+dy,p);
  }});
  save(review+'/'+gait+'_'+names[direction]+'_contact.png',encode(contact));
}
const meta={version:2,source:'approved-v001-pixels',method:'authored cutout animation, nearest sampling; no regenerated identity pixels',width:96,height:128,pivot:[48,4],framesPerClip:8,directions:names,
  headIdentityRule:'Source pixels y>=92 are copied with an integer translation, never repainted or recoloured.',sources:sources.map(({image,...s})=>s),frames};
save('ArtDirection/candidates/Phase2Motion_v002/frames.json',Buffer.from(JSON.stringify(meta,null,2)+'\n'));
console.log(JSON.stringify({frames:frames.length,clips:24,sourceHashesUnchanged:sources.every(s=>hash(path.join(root,s.path))===s.sha256),previewFolder:review}));
