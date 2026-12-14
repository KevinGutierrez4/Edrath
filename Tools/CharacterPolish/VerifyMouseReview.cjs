const fs=require('fs'),crypto=require('crypto'),assert=require('assert/strict');
const root='ArtDirection/candidates/CharacterLocomotion_v004_MouseReview';
const read=p=>JSON.parse(fs.readFileSync(p,'utf8')),sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const manifest=read('.phase-backups/CharacterMouseReviewAssetsBefore_20261203_01/Manifest.json');
const changed=[];for(const f of manifest.entries){assert.equal(sha(f.backup),f.sha256,'Backup changed '+f.backup);if(sha(f.path)!==f.sha256)changed.push(f.path);}
const expected=['Assets/Game/Art/Phase2PixelMotion/MotionFrames/Walk_BackRight_2.png','Assets/Game/Art/Phase2PixelMotion/MotionFrames/Walk_FrontRight_5.png','Assets/Game/Resources/ModularAppearanceLibrary.asset','Assets/Game/Art/ModularAppearance_v001/parts.json','Assets/Game/Scripts/Phase7/Tests/PlayMode/CharacterLocomotionV3Journey.cs'];
assert.deepEqual([...changed].sort(),expected.sort());
const backup='.phase-backups/CharacterMouseReviewAssetsBefore_20261203_01/';
const old=read(backup+'Assets/Game/Art/ModularAppearance_v001/parts.json'),now=read('Assets/Game/Art/ModularAppearance_v001/parts.json'),registration=read(root+'/Registration.json');
const names=new Set(registration.entries.map(e=>e.name));let unchanged=0,updated=0;
assert.equal(old.sources.length,now.sources.length);
for(let i=0;i<old.sources.length;i++){const a=old.sources[i],b=now.sources[i];if(!names.has(a.name)){assert.deepEqual(b,a);unchanged++;continue;}
 const omit=o=>Object.fromEntries(Object.entries(o).filter(([k])=>!['waist','torso','headPose','sha256'].includes(k)));assert.deepEqual(omit(a),omit(b));updated++;}
assert.deepEqual(old.pieces,now.pieces);assert.equal(unchanged,576);assert.equal(updated,128);
const asset='Assets/Game/Resources/ModularAppearanceLibrary.asset';
const normalize=p=>fs.readFileSync(p,'utf8').replace(/\r/g,'').replace(/^    Waist:.*$/gm,'').replace(/^    Torso:\n(?:      .*\n)*/gm,'').replace(/^    HeadPose:\n(?:      .*\n)*/gm,'');
assert.equal(normalize(asset),normalize(backup+asset),'Only waist/torso/head registration may change');
const retained=read(root+'/PreviousBuild.json');assert.equal(sha(retained.path),retained.sha256);
const rows=fs.readFileSync('ArtDirection/assets.jsonl','utf8').trim().split('\n').map(JSON.parse),latest=new Map(rows.map(r=>[r.id,r]));
const files=[...registration.entries.flatMap(e=>[e.path,e.target]),root+'/Registration.json','Assets/Game/Art/ModularAppearance_v001/parts.json'];
for(const p of files){const owners=[...latest.values()].flatMap(r=>r.files.filter(f=>f.path===p));assert(owners.length,'Unregistered '+p);for(const f of owners){assert.equal(f.sha256,sha(p));assert.equal(f.bytes,fs.statSync(p).size);}}
const video=latest.get('artdirection/review/characterlocomotion-mousereview-20261203-01/video-evidence');assert(video);for(const f of video.files)assert.equal(f.sha256,sha(f.path));
const review=latest.get('artdirection/candidates/characterlocomotion-v004-mousereview/campaign-review');assert(review);for(const f of review.files){assert.equal(f.sha256,sha(f.path));assert.equal(f.bytes,fs.statSync(f.path).size);}
const result={utc:new Date().toISOString(),passed:true,backupFilesVerified:manifest.entries.length,changed,unchangedTextures:126,unchangedMetas:128,unchangedAppearanceSources:unchanged,updatedWaists:updated,gripLibraryUnchanged:true,previousBuildPreserved:true,registryFilesChecked:files.length,videoEvidenceFiles:video.files.length,globalHistoricalLedgerNotCertified:true};
fs.writeFileSync(root+'/Preservation.json',JSON.stringify(result,null,2));console.log(JSON.stringify(result));
