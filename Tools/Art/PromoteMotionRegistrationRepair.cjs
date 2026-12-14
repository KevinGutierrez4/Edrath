const fs=require('fs'),path=require('path'),crypto=require('crypto');
const sha=b=>crypto.createHash('sha256').update(b).digest('hex'),read=p=>JSON.parse(fs.readFileSync(p,'utf8'));
const source='Docs/Verification/MotionArtifacts/registration-candidate-01/registration.json',candidate=read(source),metaPath='ArtDirection/candidates/Phase2Motion_v002/motion_frames.json',meta=read(metaPath),backup='.phase-backups/MotionArtifactsRegistration_20261104_01';
if(fs.existsSync(backup))throw Error('Preserve prior promotion.');
const changes=[];
function replace(p,bytes){const before=fs.readFileSync(p),target=backup+'/'+p;fs.mkdirSync(path.dirname(target),{recursive:true});fs.writeFileSync(target,before,{flag:'wx'});fs.writeFileSync(p,bytes);changes.push({path:p,before:sha(before),after:sha(bytes),backup:target});}
for(const e of candidate.entries){if(sha(fs.readFileSync(e.path))!==e.before||sha(fs.readFileSync(e.candidate))!==e.after)throw Error('Registration source/candidate changed.');}
for(const e of candidate.entries){replace(e.path,fs.readFileSync(e.candidate));const frame=meta.frames.find(f=>f.path===e.path);frame.headShiftY=e.newHeadShiftY;frame.sha256=e.after;frame.registrationCorrection=source;}
meta.registrationCorrection={utc:new Date().toISOString(),source,scope:'Eight Run_Right frames only; approved head/collar pixels attached to source neck, no palette/pivot/clip changes.'};replace(metaPath,Buffer.from(JSON.stringify(meta,null,2)+'\n'));
fs.writeFileSync(backup+'/Manifest.json',JSON.stringify({utc:new Date().toISOString(),changes},null,2)+'\n');console.log(JSON.stringify({backup,files:changes.length}));
