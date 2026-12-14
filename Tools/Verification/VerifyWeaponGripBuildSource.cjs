// Prove that cleanup after native verification changed no game content.
const fs=require('fs'),crypto=require('crypto');
const sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex').toUpperCase(),read=p=>JSON.parse(fs.readFileSync(p,'utf8'));
const original=read('Docs/Phase3/WeaponGripChangeManifest.json'),baseline=read('.phase-backups/WeaponGripsBefore_20261104_01/Manifest.json').manifest;
const files=new Map(baseline.filter(e=>e.path.startsWith('Assets/')&&!e.path.includes('/Editor/')).map(e=>[e.path,e.sha256]));
for(const e of original.modified.concat(original.added))if(e.path.startsWith('Assets/')&&!e.path.includes('/Editor/'))files.set(e.path,e.sha256);
const changed=[];for(const [p,hash] of files)if(!fs.existsSync(p)||sha(p)!==hash)changed.push(p);
const settings='ProjectSettings/ProjectSettings.asset',before=baseline.find(e=>e.path===settings);
const result={utc:new Date().toISOString(),reference:'Docs/Phase3/WeaponGripChangeManifest.json',build:'weapon-grips-win64-20261104-01',nonEditorAssetFiles:files.size,changed,playerSettingsRestoredToOriginal:sha(settings)===before.sha256,cleanup:'Only exact InputSystem_Actions preload build residue restored through PlayerSettings API; source and snapshots preserved.'};
result.success=!changed.length&&result.playerSettingsRestoredToOriginal;
const out=process.argv[2]||'Docs/Verification/WeaponGrips/build-source-correspondence.json';if(!out.startsWith('Docs/Verification/WeaponGrips/')||fs.existsSync(out))throw Error('Use fresh evidence.');fs.writeFileSync(out,JSON.stringify(result,null,2)+'\n');console.log(JSON.stringify(result));process.exitCode=result.success?0:1;
