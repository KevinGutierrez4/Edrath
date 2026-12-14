const fs=require('fs'),path=require('path'),crypto=require('crypto');
const root=path.resolve(__dirname,'../..'),base='ArtDirection/candidates/Phase2Actions_v003',pass=base+'/registration_pass2';
const backup='.phase-backups/Phase2ActionRegistration_20261104_Pass1';
if(fs.existsSync(path.join(root,backup,'manifest.json')))throw Error('Registration promotion already performed.');
const entries=[];
function sha(b){return crypto.createHash('sha256').update(b).digest('hex');}
function replace(from,to){const src=path.join(root,from),dest=path.join(root,to),bytes=fs.readFileSync(src);if(fs.existsSync(dest)){const old=fs.readFileSync(dest),archive=path.join(root,backup,to);fs.mkdirSync(path.dirname(archive),{recursive:true});fs.writeFileSync(archive,old);entries.push({path:to,before:sha(old),after:sha(bytes),backup:backup+'/'+to});}fs.mkdirSync(path.dirname(dest),{recursive:true});fs.writeFileSync(dest,bytes);}
const data=JSON.parse(fs.readFileSync(path.join(root,pass,'action_frames.json'),'utf8'));
for(const f of data.frames){const target='Assets/Game/Art/Phase2Actions_v003/Frames/'+path.basename(f.path);replace(f.path,target);f.path=target;}
for(const clip of data.clips)clip.frames=clip.frames.map(p=>'Assets/Game/Art/Phase2Actions_v003/Frames/'+path.basename(p));
for(const file of fs.readdirSync(path.join(root,pass,'review')))replace(pass+'/review/'+file,'ArtDirection/review/Phase2Actions_v003/'+file);
const meta=base+'/action_frames.json',previous=fs.readFileSync(path.join(root,meta)),metaBackup=path.join(root,backup,meta);fs.mkdirSync(path.dirname(metaBackup),{recursive:true});fs.writeFileSync(metaBackup,previous);
const next=Buffer.from(JSON.stringify(data,null,2)+'\n');entries.push({path:meta,before:sha(previous),after:sha(next),backup:backup+'/'+meta});fs.writeFileSync(path.join(root,meta),next);
fs.writeFileSync(path.join(root,backup,'manifest.json'),JSON.stringify({utc:new Date().toISOString(),reason:'Visual inspection found fixed-grid cropping in several final death poses. Adaptive component extraction retains complete silhouettes.',files:entries},null,2)+'\n');
console.log(JSON.stringify({backup,files:entries.length,frames:data.frames.length}));
