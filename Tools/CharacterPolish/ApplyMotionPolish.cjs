const fs=require('fs'),path=require('path'),assert=require('assert/strict'),crypto=require('crypto');
const root='ArtDirection/candidates/CharacterMotionPolish_v005',backup='.phase-backups/CharacterMotionPolishBefore_20261203_01';
const run=JSON.parse(fs.readFileSync(root+'/Evidence/'+process.argv[2]+'/NativeResult.json'));
assert(run.success&&run.fresh&&run.nativeExitCode===0&&+run.result.passed===1&&+run.result.failed===0);
const sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const entries=JSON.parse(fs.readFileSync(backup+'/Manifest.json','utf8').replace(/^\uFEFF/,''));
for(const e of entries){assert.equal(sha(e.path),e.sha256.toLowerCase(),'Concurrent change: '+e.path);assert.equal(sha(e.backup),e.sha256.toLowerCase());}
for(const e of entries)fs.copyFileSync('Tools/CharacterPolish/MotionPolishStaging/'+path.basename(e.path),e.path);
const helper='Assets/Game/Scripts/Runtime/ArtTests/PixelPoseContinuity.cs';assert(!fs.existsSync(helper));fs.copyFileSync('Tools/CharacterPolish/MotionPolishStaging/PixelPoseContinuity.cs',helper);
fs.writeFileSync(root+'/Applied.json',JSON.stringify({utc:new Date().toISOString(),baseline:run.id,files:entries.map(e=>e.path).concat(helper),backup},null,2),{flag:'wx'});console.log({applied:6});
