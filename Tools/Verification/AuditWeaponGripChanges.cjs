const fs=require('fs'),path=require('path'),crypto=require('crypto');
const root=path.resolve(__dirname,'../..'),out=process.argv[2];if(!out||fs.existsSync(out))throw Error('Fresh evidence path required.');
const before=JSON.parse(fs.readFileSync('.phase-backups/WeaponGripsBefore_20261104_01/Manifest.json','utf8')).manifest;
const sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex').toUpperCase(),modified=[],missing=[],backupFailures=[],protectedFailures=[];
let protectedFiles=0;
for(const e of before){const p=e.path.replaceAll('\\','/');if(!fs.existsSync('.phase-backups/WeaponGripsBefore_20261104_01/'+p)||sha('.phase-backups/WeaponGripsBefore_20261104_01/'+p)!==e.sha256)backupFailures.push(p);if(!fs.existsSync(p)){missing.push(p);continue;}const after=sha(p);if(after!==e.sha256)modified.push({path:p,before:e.sha256,after,backup:'.phase-backups/WeaponGripsBefore_20261104_01/'+p});
 const locked=p.startsWith('Assets/')&&(/\.(png|anim|controller|mat)(\.meta)?$/.test(p)||p.startsWith('Assets/Game/Data/')||p.startsWith('Assets/Game/Resources/')||/\/(WeaponCombat|WeaponWorld|WeaponProgression|CharacterActions|ProtagonistController|GameplayInputReader|ThirdPersonCameraRig)\.cs$/.test(p))||p.startsWith('Packages/');
 if(locked){protectedFiles++;if(after!==e.sha256)protectedFailures.push(p);}
}
const result={utc:new Date().toISOString(),protectedFiles,protectedFailures,missing,backupFailures,modified,success:!protectedFailures.length&&!missing.length&&!backupFailures.length};fs.mkdirSync(path.dirname(out),{recursive:true});fs.writeFileSync(out,JSON.stringify(result,null,2)+'\n');console.log(JSON.stringify({...result,modified:modified.length}));process.exitCode=result.success?0:1;
