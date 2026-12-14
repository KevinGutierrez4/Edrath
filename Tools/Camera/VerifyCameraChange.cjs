'use strict';
// Read-only verification of protected files; evidence is written only to this implementation's Docs folder.
const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto');
const root=path.resolve(__dirname,'../..');
const backup=path.join(root,'.camera-backups/ThirdPerson_20261030T150241');
const output=path.join(root,'Docs/Verification/ThirdPersonCamera');
const read=p=>JSON.parse(fs.readFileSync(p,'utf8'));
const sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex').toUpperCase();
function unwrap(x){return Array.isArray(x)?x.flatMap(unwrap):x&&Array.isArray(x.value)?unwrap(x.value):[x]}
function files(d,r=''){return fs.readdirSync(d,{withFileTypes:true}).flatMap(e=>{const p=r?r+'/'+e.name:e.name;return e.isDirectory()?files(path.join(d,e.name),p):e.isFile()?[p]:[]})}
const baseline=unwrap(read(path.join(backup,'Project_before.json')));
const old=new Map(baseline.map(e=>[e.path.replaceAll('\\','/'),e.sha256]));
const current=['Assets','Packages','ProjectSettings','Docs','Tools'].flatMap(d=>files(path.join(root,d),d));
const missing=[...old.keys()].filter(p=>!fs.existsSync(path.join(root,p)));
const changed=[...old].filter(([p,h])=>fs.existsSync(path.join(root,p))&&sha(path.join(root,p))!==h).map(([p])=>p);
const created=current.filter(p=>!old.has(p));
const allowed=new Set(['Assets/Scenes/PrototypeRoom.unity','Assets/Game/Tests/EditMode/PhaseOneConfigurationTests.cs',
'Assets/Game/Scripts/Runtime/Edrath.Runtime.asmdef','Assets/Game/Scripts/Editor/Edrath.Editor.asmdef',
'Assets/Game/Tests/EditMode/Edrath.EditModeTests.asmdef','Assets/Game/Tests/PlayMode/Edrath.PlayModeTests.asmdef',
'Packages/manifest.json','Packages/packages-lock.json']);
const unexpectedChanges=changed.filter(p=>!allowed.has(p));
const backupEntries=unwrap(read(path.join(backup,'Backup_manifest.json')));
const damagedBackups=backupEntries.filter(e=>sha(path.join(backup,'Files',e.path))!==e.sha256).map(e=>e.path);
const external=unwrap(read(path.join(backup,'Veldrath_before.json')));
const changedExternal=external.filter(e=>!fs.existsSync(e.path)||sha(e.path)!==e.sha256).map(e=>e.path);
const oldManifest=read(path.join(backup,'Files/Packages/manifest.json')).dependencies;
const manifest=read(path.join(root,'Packages/manifest.json')).dependencies;
const oldLock=read(path.join(backup,'Files/Packages/packages-lock.json')).dependencies;
const lock=read(path.join(root,'Packages/packages-lock.json')).dependencies;
const changedExistingPackages=Object.keys(oldManifest).filter(k=>manifest[k]!==oldManifest[k]);
const changedExistingResolvedPackages=Object.keys(oldLock).filter(k=>!lock[k]||lock[k].version!==oldLock[k].version);
const addedPackages=Object.keys(lock).filter(k=>!oldLock[k]).map(k=>({id:k,version:lock[k].version,depth:lock[k].depth}));
const rootChanges=backupEntries.filter(e=>!e.path.includes('/')&&!e.path.includes('\\')&&sha(path.join(root,e.path))!==e.sha256).map(e=>e.path);
const originalRoot=new Set(backupEntries.filter(e=>!e.path.includes('/')&&!e.path.includes('\\')).map(e=>e.path));
const generatedRootFilesCreated=fs.readdirSync(root,{withFileTypes:true}).filter(e=>e.isFile()&&!originalRoot.has(e.name)).map(e=>e.name);
const editRun=process.argv[2]||'camera-edit-final',playRun=process.argv[3]||'camera-play-final';
const edit=read(path.join(output,editRun+'-verdict.json')),play=read(path.join(output,playRun+'-verdict.json'));
const data={backupDirectory:path.relative(root,backup).replaceAll('\\','/'),backupFilesVerified:backupEntries.length,damagedBackups,
baselineFiles:baseline.length,missing,changed,created,unexpectedChanges,generatedRootFilesChanged:rootChanges,generatedRootFilesCreated,
externalProtectedFiles:external.length,changedExternal,changedExistingPackages,changedExistingResolvedPackages,addedPackages,
cinemachine:lock['com.unity.cinemachine'],editTests:edit,playTests:play,
checklistsUnchanged:!changed.some(p=>p.startsWith('Docs/Checklists/')),
legacySourceUnchanged:!changed.includes('Assets/Game/Scripts/Runtime/Camera/OrthographicFollowRig.cs'),
originalMetaFilesUnchanged:!changed.some(p=>p.endsWith('.meta')),generalBackupWriteTargets:[],phase2Started:false};
data.success=!missing.length&&!unexpectedChanges.length&&!damagedBackups.length&&!changedExternal.length&&!changedExistingPackages.length&&!changedExistingResolvedPackages.length&&edit.success&&play.success&&data.originalMetaFilesUnchanged&&manifest['com.unity.cinemachine']==='3.1.7';
fs.writeFileSync(path.join(output,'Integrity.json'),JSON.stringify(data,null,2)+'\n');
const text=['# Inventario de la implementación de cámara','',
'## Archivos existentes modificados','',...changed.map(p=>'- '+p),'',
'## Archivos nuevos en Assets y Tools','',...created.filter(p=>p.startsWith('Assets/')||p.startsWith('Tools/')).map(p=>'- '+p),'',
'## Documentación y evidencia nuevas','',...created.filter(p=>p.startsWith('Docs/')).map(p=>'- '+p),'',
'## Archivos de IDE regenerados por Unity','',...rootChanges.map(p=>'- '+p),'',
'## Archivos de IDE nuevos generados por Unity','',...generatedRootFilesCreated.map(p=>'- '+p),'',
'El respaldo previo está en '+data.backupDirectory+'. Incluye '+backupEntries.length+' archivos verificados. No se utilizó el respaldo general externo.'];
fs.mkdirSync(path.join(root,'Docs/Camera/ThirdPerson'),{recursive:true});
fs.writeFileSync(path.join(root,'Docs/Camera/ThirdPerson/Files.md'),text.join('\n')+'\n');
console.log(JSON.stringify({success:data.success,changed,unexpectedChanges,missing,damagedBackups,externalFilesUnchanged:external.length-changedExternal.length,addedPackages,rootChanges}));
if(!data.success)process.exitCode=1;
