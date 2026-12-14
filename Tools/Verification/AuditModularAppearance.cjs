const fs=require('fs'),path=require('path'),crypto=require('crypto');
const root='.phase-backups/ModularAppearanceBefore_20261104_01',sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex').toUpperCase();
const manifest=JSON.parse(fs.readFileSync(root+'/Manifest.json')).manifest;
const allowed=new Set([
 'Assets/Game/Scripts/Runtime/Character/CharacterIdentity.cs','Assets/Game/Scripts/Runtime/Character/CharacterAppearance.cs','Assets/Game/Scripts/Runtime/Character/CosmeticSpriteCache.cs',
 'Assets/Game/Scripts/Runtime/UI/CharacterCreatorView.cs','Assets/Game/Scripts/Runtime/UI/MainMenuView.cs','Assets/Game/Scripts/Runtime/SceneFlow/Bootstrap.cs','Assets/Game/Scripts/Runtime/Weapons/WeaponHandSockets.cs',
 'Assets/Game/Scripts/Runtime/Verification/StandaloneVerificationRunner.cs','Assets/Game/Scripts/Runtime/Verification/StandaloneWeaponVerification.cs',
 'Assets/Game/Scripts/Editor/PhaseThreeWeaponsTasks.cs','Assets/Game/Scripts/Editor/PhaseTwoBillboardVerification.cs',
 'Assets/Game/Tests/EditMode/PhaseTwoCompletionConfigurationTests.cs','Assets/Game/Tests/PlayMode/InputFocusTestScope.cs','Assets/Game/Tests/PlayMode/WeaponBalanceAndVisualJourneyTests.cs','Assets/Game/Tests/PlayMode/PhaseOneJourneyTests.cs',
 'Docs/Phase3/ImplementationReport.md','Docs/Checklists/Checklist_Maestro_v3.md','Docs/Checklists/Checklist_Fase3.md','Tools/Verification/CreateCheckpoint.cjs','Tools/Verification/RunWindowsPlayer.cjs'
]);
const missing=[],backupFailures=[],unexpected=[],modified=[];let protectedFiles=0;
for(const entry of manifest){const p=entry.path.replaceAll('\\','/');if(!fs.existsSync(root+'/'+p)||sha(root+'/'+p)!==entry.sha256)backupFailures.push(p);if(!fs.existsSync(p)){missing.push(p);continue;}const current=sha(p);if(!allowed.has(p))protectedFiles++;if(current!==entry.sha256){modified.push({path:p,before:entry.sha256,after:current,backup:root+'/'+p});if(!allowed.has(p))unexpected.push(p);}}
const ledger='ArtDirection/assets.jsonl',records=fs.readFileSync(ledger,'utf8').trim().split('\n').map(JSON.parse),last=new Map(),revisions=new Map(),owners=new Map(),ledgerFailures=[];
for(const r of records){const rev=(revisions.get(r.id)||0)+1;if(r.rev!==rev)ledgerFailures.push(r.id+' revision');revisions.set(r.id,rev);last.set(r.id,r);if(r.status==='approved')ledgerFailures.push(r.id+' unexpected automatic human approval');for(const f of r.files){if(owners.has(f.path)&&owners.get(f.path)!==r.id)ledgerFailures.push(f.path+' dual owner');owners.set(f.path,r.id);}}
for(const r of last.values())for(const f of r.files)if(!fs.existsSync(f.path)||sha(f.path)!==f.sha256.toUpperCase())ledgerFailures.push(f.path+' current hash');
const parts=JSON.parse(fs.readFileSync('Assets/Game/Art/ModularAppearance_v001/parts.json'));
const sourceFailures=parts.sources.filter(s=>sha(s.path)!==s.sha256.toUpperCase()).map(s=>s.path);
const additionalBackups=[];
for(const backup of ['.phase-backups/ModularAppearanceBeforeAnchors_20261105_02','.phase-backups/ModularAppearanceTestHarness_20261105_03']){
 const saved=JSON.parse(fs.readFileSync(backup+'/Manifest.json')).manifest;
 const failures=saved.filter(e=>!fs.existsSync(backup+'/'+e.path)||sha(backup+'/'+e.path)!==e.sha256).map(e=>e.path);
 additionalBackups.push({backup,files:saved.length,failures});
}
const result={utc:new Date().toISOString(),baseline:root,baselineFiles:manifest.length,protectedFiles,missing,backupFailures,additionalBackups,unexpected,modified,ledger:{records:records.length,assets:last.size,failures:ledgerFailures},registeredOriginalFrames:parts.sources.length,templatePNGs:parts.pieces.length,sourceFailures,success:!missing.length&&!backupFailures.length&&!unexpected.length&&!ledgerFailures.length&&!sourceFailures.length&&additionalBackups.every(b=>!b.failures.length)};
const out=process.argv[2];if(!out||fs.existsSync(out))throw Error('Fresh output required');fs.mkdirSync(path.dirname(out),{recursive:true});fs.writeFileSync(out,JSON.stringify(result,null,2)+'\n');console.log(JSON.stringify({...result,modified:modified.length}));process.exitCode=result.success?0:1;
