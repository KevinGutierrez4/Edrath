const fs=require('fs'),crypto=require('crypto'),path=require('path');
const sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex').toUpperCase();
const baseline='.phase-backups/MotionArtifactsBefore_20261104_01',before=JSON.parse(fs.readFileSync(baseline+'/Manifest.json','utf8')).manifest;
const repaired=JSON.parse(fs.readFileSync('Docs/Verification/MotionArtifacts/registration-candidate-01/registration.json')).entries,allowed=new Set(repaired.map(e=>e.path).concat('Assets/Game/Scripts/Runtime/Input/GameplayInputReader.cs'));
const failures=[],modified=[],missing=[],backupFailures=[];let protectedFiles=0;
for(const e of before){const p=e.path.replaceAll('\\','/');if(!fs.existsSync(baseline+'/'+p)||sha(baseline+'/'+p)!==e.sha256)backupFailures.push(p);if(!fs.existsSync(p)){missing.push(p);continue;}const after=sha(p);if(after!==e.sha256)modified.push({path:p,before:e.sha256,after,backup:baseline+'/'+p});
 const locked=(p.startsWith('Assets/')&&(/\.(png|anim|controller|mat|shader|meta)$/.test(p)||p.startsWith('Assets/Game/Data/')||p.startsWith('Assets/Game/Resources/')||p.startsWith('Assets/Scenes/')||/\/(Player|Camera|Input|Character)\//.test(p)||/\/(WeaponCombat|WeaponWorld|WeaponProgression|WeaponCatalogue)\.cs$/.test(p)))||p.startsWith('Packages/')||p.startsWith('ProjectSettings/');
 if(locked&&!allowed.has(p)){protectedFiles++;if(after!==e.sha256)failures.push(p);}
}
for(const e of repaired)if(sha(e.path)!==e.after.toUpperCase())failures.push(e.path+' repair hash');
const promotion=JSON.parse(fs.readFileSync('.phase-backups/MotionArtifactsRegistration_20261104_01/Manifest.json'));
for(const e of promotion.changes)if(sha(e.path)!==e.after.toUpperCase()||sha(e.backup)!==e.before.toUpperCase())failures.push(e.path+' promotion backup');
const result={utc:new Date().toISOString(),protectedFiles,protectedFailures:failures,missing,backupFailures,modified,repaired:repaired.map(e=>({path:e.path,before:e.before,after:e.after,headShiftY:[e.oldHeadShiftY,e.newHeadShiftY],approvedHeadPixels:e.approvedHeadPixels})),success:!failures.length&&!missing.length&&!backupFailures.length};
const out=process.argv[2];if(!out||fs.existsSync(out))throw Error('Fresh evidence required.');fs.mkdirSync(path.dirname(out),{recursive:true});fs.writeFileSync(out,JSON.stringify(result,null,2)+'\n');console.log(JSON.stringify({...result,modified:modified.length,repaired:repaired.length}));process.exitCode=result.success?0:1;
