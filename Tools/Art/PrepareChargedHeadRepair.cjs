// Candidate only. Restore the pre-composition weapon/body, then register the
// existing approved head on the actual generated neck, not on the raised staff.
const fs=require('fs'),crypto=require('crypto'),{decode,encode,pixel,put,blank}=require('./BuildPixelMotionAssets.cjs');
const out=process.argv[2];if(!out||fs.existsSync(out))throw Error('Fresh candidate required');fs.mkdirSync(out,{recursive:true});
const parts=JSON.parse(fs.readFileSync('Assets/Game/Art/ModularAppearance_v001/parts.json')),sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex'),entries=[];
for(const [view,direction,targetX,targetCut,box] of [['Front',0,134,98,[117,98,36,26]],['Back',4,118,98,[100,98,36,26]]]){
 const name='Staff_'+view+'_3',path='Assets/Game/Art/Phase3Weapons_v001/Poses/'+name+'.png',rawPath='Docs/Verification/ChargedSpecial/prehead-20261107-01/'+name+'.png',reference='Assets/Game/Art/Phase2PixelMotion/MotionFrames/Idle_'+view+'_0.png',source=parts.sources.find(e=>e.path===path),neutral=parts.sources.find(e=>e.name==='Idle_'+view+'_0'),raw=decode(rawPath),approved=decode(reference),before=decode(path),image=decode(rawPath),cut=direction===4?109:110,dx=targetX-neutral.head[0],dy=targetCut-cut;
 const integerDx=Math.round(dx),integerDy=Math.round(dy);
 const cleared=[];for(let y=box[1];y<box[1]+box[3];y++)for(let x=box[0];x<box[0]+box[2];x++){if(pixel(image,x,y))cleared.push([x,y]);put(image,x,y,Buffer.from([0,0,0,0]));}
 const copied=[];for(let y=cut;y<approved.h;y++)for(let x=0;x<approved.w;x++){const p=pixel(approved,x,y);if(p){put(image,x+integerDx,y+integerDy,p);copied.push({x:x+integerDx,y:y+integerDy,sx:x,sy:y});}}
 const changed=[];let protectedChanges=0;for(let y=0;y<image.h;y++)for(let x=0;x<image.w;x++){const i=((image.h-1-y)*image.w+x)*4;if(!image.rgba.subarray(i,i+4).equals(before.rgba.subarray(i,i+4))){changed.push([x,y]);if(y<98)protectedChanges++;}}
 const candidate=out+'/'+name+'.png';fs.writeFileSync(candidate,encode(image),{flag:'wx'});
 entries.push({name,path,rawPath,reference,before:sha(path),after:sha(candidate),candidate,direction,old:source,next:{...source,head:[neutral.head[0]+integerDx,neutral.head[1]+integerDy],cut:targetCut,neck:[targetX,targetCut]},registration:{dx:integerDx,dy:integerDy,referenceCut:cut,rawHeadBox:box,copied,cleared,changed,protectedChanges},approvedPixels:copied.length});
}
const report={utc:new Date().toISOString(),status:'candidate',scope:'Two staff raised charge poses; exact existing head texels, source body/staff restored. No promotion or automatic acceptance.',entries,pass:entries.every(e=>!e.registration.protectedChanges)};fs.writeFileSync(out+'/registration.json',JSON.stringify(report,null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({out,pass:report.pass,entries:entries.map(e=>({name:e.name,head:e.next.head,changed:e.registration.changed.length,approved:e.approvedPixels,protectedChanges:e.registration.protectedChanges}))}));
