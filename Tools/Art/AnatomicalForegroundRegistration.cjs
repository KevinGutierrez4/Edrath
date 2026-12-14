'use strict';
const fs=require('fs'),crypto=require('crypto');
const {pixel,put}=require('./BuildPixelMotionAssets.cjs');
const file='ArtDirection/candidates/Phase2Motion_v002/anatomical-foreground-v001.json';
const hash=b=>crypto.createHash('sha256').update(b).digest('hex');
function restoreAnatomicalForeground(image,name,registration){
 if(!fs.existsSync(file))throw Error('Anatomical foreground registration missing.');
 const e=JSON.parse(fs.readFileSync(file)).entries.find(e=>e.name===name);if(!e)return null;
 if(hash(image.rgba)!==e.beforeRgba)throw Error('Pre-anatomical foreground input changed '+name);
 for(const p of e.changes){const old=pixel(image,p.x,p.y);if(!old||old.toString('hex')!==p.before)throw Error('Anatomical foreground input pixel changed '+name);put(image,p.x,p.y,Buffer.from(p.after,'hex'));}
 if(hash(image.rgba)!==e.afterRgba)throw Error('Anatomical foreground output changed '+name);
 const keys=new Set(e.mask.map(p=>p.x+','+p.y));
 if(registration)registration.foreground=registration.foreground.filter(p=>!keys.has(p.x+','+p.y));
 return{registration:file,changedPixels:e.changes.length,removedFalseForeground:e.mask.length};
}
module.exports={restoreAnatomicalForeground};
