// The existing anatomical pose compositor is shared with locomotion: only the
// approved head follows the source neck, while the source torso stays in place.
const {registerActionHead}=require('./ActionHeadPixels.cjs');
const {removeDistantMotionIslands}=require('./MotionIslandRegistration.cjs');
const {restoreAnatomicalForeground}=require('./AnatomicalForegroundRegistration.cjs');
function registerRunningHead(image,source,approved,donor){
 const original=source.motionHeadRegistrationOriginal||source;
 // Head-center fitting inherited the historical median scalp location, which
 // produces alternating lateral roll in a frontal run. Use the actual projected
 // torso axis; front/back have no projected forward lean. No per-frame mirroring.
 const dx=original.neck[0]-original.waist[0],dy=original.neck[1]-original.waist[1];
 const angleDegrees=source.direction===0||source.direction===4?0:Math.max(-30,Math.min(30,-Math.atan2(dx,Math.max(1,dy))*180/Math.PI*.65));
 const registration=registerActionHead(image,original,approved,donor,true,{angleDegrees,pivot:original.neck});
 const removedDistantIslands=removeDistantMotionIslands(image);
 const anatomicalForeground=restoreAnatomicalForeground(image,source.name,registration);
 return{...registration,removedDistantIslands,...(anatomicalForeground?{anatomicalForeground}:{})};
}
module.exports={registerRunningHead};
