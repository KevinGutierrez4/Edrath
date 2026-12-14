const fs=require('fs'),path=require('path'),crypto=require('crypto');
const base='ArtDirection/candidates/Phase3Weapons_v001',poses=JSON.parse(fs.readFileSync(base+'/registered/v007/frames.json','utf8')),equipment=JSON.parse(fs.readFileSync(base+'/registered/equipment_v001/equipment.json','utf8'));
const target='Assets/Game/Art/Phase3Weapons_v001';
if(poses.sourceEdgeFlags.length||poses.frames.length!==256||equipment.frames.length!==32)throw Error('Art registration gates incomplete');
function write(dest,bytes){fs.mkdirSync(path.dirname(dest),{recursive:true});if(fs.existsSync(dest)&&!fs.readFileSync(dest).equals(bytes)){const backup='.phase-backups/Phase3BeforeIntegration_20261104_01/'+dest;if(process.argv[2]!=='--replace-after-backup'||!fs.existsSync(backup)||!fs.readFileSync(backup).equals(fs.readFileSync(dest)))throw Error('Refusing unbacked overwrite '+dest);}fs.writeFileSync(dest,bytes);}
function copy(source,dest){const bytes=fs.readFileSync(source);write(dest,bytes);return crypto.createHash('sha256').update(bytes).digest('hex');}
for(const frame of poses.frames){const file=target+'/Poses/'+path.basename(frame.path);if(copy(frame.path,file)!==frame.sha256)throw Error('Pose hash mismatch');frame.path=file;}
for(const clip of poses.clips)clip.frames=clip.frames.map(p=>target+'/Poses/'+path.basename(p));
for(const frame of equipment.frames){const file=target+'/Equipment/'+path.basename(frame.path);if(copy(frame.path,file)!==frame.sha256)throw Error('Equipment hash mismatch');frame.path=file;}
for(const [file,data] of [[target+'/poses.json',poses],[target+'/equipment.json',equipment]])write(file,Buffer.from(JSON.stringify(data,null,2)+'\n'));
console.log(JSON.stringify({poses:256,equipment:32,clips:96,target}));
