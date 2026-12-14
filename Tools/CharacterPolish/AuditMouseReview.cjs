const fs=require('fs'),assert=require('assert/strict');
const {decode,pixel}=require('../Art/BuildPixelMotionAssets.cjs');
const root='ArtDirection/candidates/CharacterLocomotion_v004_MouseReview',old=require('../../ArtDirection/candidates/CharacterLocomotion_v003/Registration.json'),next=JSON.parse(fs.readFileSync(root+'/Registration.json'));
function overlays(e){let n=0;const im=decode(e.path),ref=decode(e.headPose.reference),h=e.headPose;for(const p of h.foreground){const sx=p.x-h.pivot[0]+h.referencePivot[0],sy=p.y-h.pivot[1]+h.referencePivot[1],c=pixel(im,p.x,p.y);if(sy>=h.referenceCut+3&&pixel(ref,sx,sy)&&c&&['704b43','a8755f','cea184','edc8a0'].includes(c.subarray(0,3).toString('hex')))n++;}return n;}
const changed=[];for(let i=0;i<128;i++){
 const a=old.entries[i],b=next.entries[i];assert.equal(a.name,b.name);for(const key of ['target','head','neck','left','right','cut','shoulderLeft','shoulderRight'])assert.deepEqual(a[key],b[key],a.name+' '+key);
 assert.equal(overlays(b),0,b.name);assert(b.waistRegistration.confident);assert(b.waistRegistration.brown>=3&&b.waistRegistration.above>=5&&b.waistRegistration.below>=5);
 if(a.sha256!==b.sha256){const before=decode(a.path),after=decode(b.path);let n=0,minY=160;
  for(let y=0;y<160;y++)for(let x=0;x<160;x++){const p=pixel(before,x,y),q=pixel(after,x,y);if((p?.toString('hex')||'')===(q?.toString('hex')||''))continue;assert(y>=a.cut,'Unrelated body pixels changed: '+a.name);n++;minY=Math.min(minY,y);}
  changed.push({name:a.name,pixels:n,minY,beforeOverlays:overlays(a),afterOverlays:overlays(b)});
 }
}
assert.equal(changed.length,2);assert.deepEqual(changed.map(e=>e.name).sort(),['Walk_BackRight_2','Walk_FrontRight_5']);
for(const row of changed)assert(row.beforeOverlays>10&&row.afterOverlays===0);
const result={utc:new Date().toISOString(),scope:'Candidate pixel and metadata checks only; Unity import/runtime validation pending',passed:true,changedHeadTextures:changed,unchangedBodyTextures:126,measuredWaists:128,preservedHandAndHeadLandmarks:true,poseChanges:false};
fs.writeFileSync(root+'/CandidateAudit.json',JSON.stringify(result,null,2));console.log(JSON.stringify(result));
