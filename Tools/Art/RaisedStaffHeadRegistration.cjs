// Registered anatomical exception: the old topmost-dark-run detector selected
// the raised wooden staff instead of the real head in these two source poses.
const crypto=require('crypto'),{pixel,put}=require('./BuildPixelMotionAssets.cjs');
const registrations={Staff_Front_3:{dx:55,dy:-12,cut:110,box:[117,98,36,26],head:[134.5,123]},Staff_Back_3:{dx:39,dy:-11,cut:109,box:[100,98,36,26],head:[118.5,124]}};
function restoreRaisedStaffHead(image,raw,name,approved){
 const r=registrations[name];if(!r)return null;if(!raw)throw Error('Raised staff pre-composition pixels required');
 raw.rgba.copy(image.rgba);const[x,y,w,h]=r.box;for(let yy=y;yy<y+h;yy++)for(let xx=x;xx<x+w;xx++)put(image,xx,yy,Buffer.from([0,0,0,0]));
 for(let yy=r.cut;yy<approved.h;yy++)for(let xx=0;xx<approved.w;xx++){const p=pixel(approved,xx,yy);if(p)put(image,xx+r.dx,yy+r.dy,p);}
 return{...r,rawRgbaSha256:crypto.createHash('sha256').update(raw.rgba).digest('hex')};
}
module.exports={restoreRaisedStaffHead,registrations};
