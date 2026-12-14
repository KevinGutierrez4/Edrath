const fs=require('fs'),{decode,pixel,blank,put,encode}=require('./BuildPixelMotionAssets.cjs');const out=process.argv[2];if(!out||fs.existsSync(out))throw Error('Fresh evidence path required');
const g=JSON.parse(fs.readFileSync('Docs/Verification/WeaponGrips/authoring-v8.json')),views=['Front','FrontLeft','Left','BackLeft','Back','BackRight','Right','FrontRight'],entries=[];
for(const b of g.bindings.filter(b=>b.kind==='Bow')){
 const f=g.frames.find(f=>f.name==='Idle_'+views[b.direction]+'_0'),body=decode(f.path),bow=decode(b.path),hand=b.hand==='Left'?f.left:f.right;
 if(b.scale!==1||b.angle!==0)throw Error('This audit requires the verified unit-scale, zero-angle idle carry binding.');
 function overlap(mirror){let count=0;for(let y=0;y<bow.h;y++)for(let x=0;x<bow.w;x++){if(!pixel(bow,x,y))continue;const px=Math.floor(hand[0]+(x+.5-b.grip[0])*(mirror?-1:1)),py=Math.floor(hand[1]+y+.5-b.grip[1]);if(Math.abs(px-hand[0])<=6&&Math.abs(py-hand[1])<=7)continue;if(pixel(body,px,py))count++;}return count;}
 const before=overlap(b.mirror),alternative=overlap(!b.mirror),next=alternative<before?!b.mirror:b.mirror;entries.push({direction:b.direction,view:views[b.direction],hand:b.hand,point:hand,oldMirror:b.mirror,newMirror:next,before,after:Math.min(before,alternative),alternative,grip:b.grip,source:b.path});
}
fs.mkdirSync(require('path').dirname(out),{recursive:true});
const sheet=blank(8*192,2*192);
for(const b of g.bindings.filter(b=>b.kind==='Bow')){const f=g.frames.find(f=>f.name==='Idle_'+views[b.direction]+'_0'),body=decode(f.path),bow=decode(b.path),hand=b.hand==='Left'?f.left:f.right;
 for(let row=0;row<2;row++){const mirror=row?!b.mirror:b.mirror,ox=b.direction*192+16,oy=(1-row)*192+16;
 for(let y=0;y<body.h;y++)for(let x=0;x<body.w;x++)put(sheet,ox+x,oy+y,pixel(body,x,y));
 for(let y=0;y<bow.h;y++)for(let x=0;x<bow.w;x++){const px=Math.floor(hand[0]+(x+.5-b.grip[0])*(mirror?-1:1)),py=Math.floor(hand[1]+y+.5-b.grip[1]);put(sheet,ox+px,oy+py,pixel(bow,x,y));}
 // Restore exactly the same 9x8 hand occluder used by production sockets.
 for(let y=Math.floor(hand[1])-3;y<Math.floor(hand[1])+5;y++)for(let x=Math.floor(hand[0])-4;x<Math.floor(hand[0])+5;x++)put(sheet,ox+x,oy+y,pixel(body,x,y));
 }}fs.writeFileSync(out.replace(/\.json$/,'.png'),encode(sheet),{flag:'wx'});
const result={utc:new Date().toISOString(),scope:'Actual opaque sprite overlap outside the grip/hand region in idle0; verified scale=1 and angle=0. Sheet top=current, bottom=alternate mirror; views Front through FrontRight. Candidate only, no gameplay or art change.',entries};fs.writeFileSync(out,JSON.stringify(result,null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({path:out,entries}));
