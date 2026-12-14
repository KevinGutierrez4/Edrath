'use strict';
// Explicit reviewed per-pose pixel changes, following the historical registrations.
const fs=require('fs'),crypto=require('crypto');
const {pixel,put}=require('./BuildPixelMotionAssets.cjs');
const files=['ArtDirection/candidates/Phase3Weapons_v001/cervical-registration-v001.json','ArtDirection/candidates/Phase3Weapons_v001/cervical-registration-v002.json','ArtDirection/candidates/Phase3Weapons_v001/cervical-registration-v003.json'];
const hash=b=>crypto.createHash('sha256').update(b).digest('hex');
function restoreCervicalPixels(image,name){
 let latest=null;
 for(const file of files){
 if(!fs.existsSync(file))throw Error('Cervical registration missing: '+file);
 const e=JSON.parse(fs.readFileSync(file)).entries.find(e=>e.name===name);if(!e)continue;
 if(hash(image.rgba)!==e.beforeRgba)throw Error('Pre-cervical pose changed: '+name);
 for(const p of e.changes){const old=pixel(image,p.x,p.y)||Buffer.alloc(4);if(old.toString('hex')!==p.before)throw Error('Cervical input pixel mismatch: '+name);put(image,p.x,p.y,Buffer.from(p.after,'hex'));}
 if(hash(image.rgba)!==e.afterRgba)throw Error('Cervical output diverged: '+name);
 latest={registration:file,changedPixels:e.changes.length,reference:e.reference,referenceSha256:e.referenceSha256};
 }return latest;
}
module.exports={restoreCervicalPixels};
