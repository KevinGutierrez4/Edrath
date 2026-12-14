const fs=require('fs'),path=require('path'),crypto=require('crypto');
const {decode,encode}=require('../Art/BuildPixelMotionAssets.cjs'),{removeDistantMotionIslands}=require('../Art/MotionIslandRegistration.cjs');
const out=process.argv[2];if(!out||fs.existsSync(out))throw Error('Fresh candidate directory required.');fs.mkdirSync(out,{recursive:true});
const meta=JSON.parse(fs.readFileSync('ArtDirection/candidates/Phase2Motion_v002/motion_frames.json')),entries=[];
const sha=b=>crypto.createHash('sha256').update(b).digest('hex');
for(const f of meta.frames){const before=fs.readFileSync(f.path),im=decode(f.path),removed=removeDistantMotionIslands(im);if(!removed.length)continue;const bytes=encode(im),candidate=out+'/'+path.basename(f.path);fs.writeFileSync(candidate,bytes,{flag:'wx'});entries.push({path:f.path,before:sha(before),after:sha(bytes),candidate,removed});}
const report={utc:new Date().toISOString(),inspected:meta.frames.length,entries,scope:'Locomotion source registration, candidate only. No changes to Assets.'};fs.writeFileSync(out+'/registration.json',JSON.stringify(report,null,2)+'\n',{flag:'wx'});console.log(JSON.stringify(report));
