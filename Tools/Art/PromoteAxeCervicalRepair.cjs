'use strict';
const fs=require('fs'),path=require('path'),crypto=require('crypto');process.chdir(path.resolve(__dirname,'../..'));
const source='Docs/DevelopmentRoadmap/Phase2Review/AnatomyMotion/AxeCervical01/registration.json',r=JSON.parse(fs.readFileSync(source)),permanent='ArtDirection/candidates/Phase3Weapons_v001/cervical-registration-v001.json';
const partsFile='Assets/Game/Art/ModularAppearance_v001/parts.json',posesFile='Assets/Game/Art/Phase3Weapons_v001/poses.json',parts=JSON.parse(fs.readFileSync(partsFile)),poses=JSON.parse(fs.readFileSync(posesFile)),hash=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
if(r.entries.length!==9||fs.existsSync(permanent))throw Error('Fresh nine-pose registration required.');
for(const e of r.entries){if(hash(e.path)!==e.before||hash(e.candidate)!==e.after||hash('.phase-backups/AnatomyMotionBefore_20261108_01/'+e.path)!==e.before)throw Error('Source/candidate/backup diverged: '+e.name);}
fs.writeFileSync(permanent,JSON.stringify({...r,status:'integrated-candidate-human-review-pending',source},null,2)+'\n',{flag:'wx'});
for(const e of r.entries){const p=parts.sources.find(s=>s.path===e.path),v=poses.frames.find(s=>s.path===e.path);if(!p||!v)throw Error('Missing source row');fs.writeFileSync(e.path,fs.readFileSync(e.candidate));p.sha256=v.sha256=e.after;p.cervicalRegistration=v.cervicalRegistration={registration:permanent,changedPixels:e.changes.length,reference:e.reference};}
fs.writeFileSync(partsFile,JSON.stringify(parts,null,2)+'\n');fs.writeFileSync(posesFile,JSON.stringify(poses,null,2)+'\n');console.log('Integrated nine exact cervical repairs. No head, hand or import coordinates changed.');
