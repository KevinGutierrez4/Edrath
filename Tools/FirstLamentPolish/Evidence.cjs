const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto'),{spawnSync}=require('node:child_process');
const root=path.resolve(__dirname,'../..'),doc='Docs/Phase9/FirstLamentPolish_20261129_01',art='Assets/Game/Art/Phase9FirstLamentPolish_v001',base='phase9/first-lament-polish/20261129';
const read=p=>JSON.parse(fs.readFileSync(path.join(root,p),'utf8').replace(/^\uFEFF/,'')),sha=p=>crypto.createHash('sha256').update(fs.readFileSync(path.join(root,p))).digest('hex');
function walk(p){return fs.readdirSync(path.join(root,p),{withFileTypes:true}).flatMap(e=>e.isDirectory()?walk(p+'/'+e.name):[p+'/'+e.name]);}
const source=()=>['Assets','Packages','ProjectSettings'].flatMap(walk).filter(p=>!p.startsWith('Assets/InitTestScene')).sort().map(p=>({path:p,sha256:sha(p)}));
function invariant(now){
 const old=read(doc+'/BeforeSources.json'),before=new Map(old.map(r=>[r.path,r])),current=new Map(now.map(r=>[r.path,r]));
 const modified=old.filter(r=>current.has(r.path)&&current.get(r.path).sha256!==r.sha256),removed=old.filter(r=>!current.has(r.path)),added=now.filter(r=>!before.has(r.path));
 const allow=new Set(['Assets/Scenes/VeldrathFirstLament.unity','Assets/Game/Scripts/Phase7/Runtime/FirstLamentFinish.cs','Assets/Game/Scripts/Phase7/Runtime/FirstLamentFinishAcceptance.cs','Assets/Game/Scripts/Phase7/Runtime/CanonicalVeldrathLocalDungeon.cs']);
 if(removed.length||modified.some(r=>!allow.has(r.path)))throw Error('Unexpected original source changes '+JSON.stringify({modified:modified.map(r=>r.path),removed}));
 const addedAllowed=/^(Assets\/Game\/Art\/Phase9FirstLamentPolish_v001(?:\/|\.meta$)|Assets\/Game\/Scripts\/Phase7\/Runtime\/FirstLament(?:FinishPolish|PolishAcceptance)\.cs(?:\.meta)?$|Assets\/Tools\/StudioMapIntegration\/(?:Editor\/FirstLamentPolish(?:Author|Geometry)|Tests\/EditMode\/FirstLamentPolishTests)\.cs(?:\.meta)?$|Assets\/Game\/Scripts\/Phase7\/Tests\/PlayMode\/FirstLamentPolishJourney\.cs(?:\.meta)?$)/;
 if(added.some(r=>!addedAllowed.test(r.path)))throw Error('Unexpected new source files '+JSON.stringify(added.filter(r=>!addedAllowed.test(r.path))));
 const backups=['.phase-backups/FirstLamentPolishBefore_20261129_01/Manifest.json','.phase-backups/FirstLamentPolishCandidate01_20261129_01/Manifest.json'].map(read).flatMap(m=>m.entries);
 for(const b of backups)if(sha(b.backup)!==b.sha256)throw Error('Backup mismatch '+b.backup);
 const protectedScenes=['Assets/Scenes/VeldrathReference.unity','Assets/Scenes/VeldrathWhisperGrove.unity','Assets/Scenes/VeldrathBlackPollen.unity','Assets/Scenes/VeldrathSanctuary.unity'].map(p=>({path:p,unchanged:before.get(p)?.sha256===current.get(p)?.sha256}));
 if(protectedScenes.some(r=>!r.unchanged))throw Error('Other scene changed');
 return{modified:modified.map(r=>({...r,after:current.get(r.path).sha256,backup:backups.find(b=>b.path===r.path&&b.sha256===r.sha256)?.backup})),added,removed,backupCopies:backups.length,uniqueBackupPaths:new Set(backups.map(b=>b.path)).size,protectedScenes,otherScenesPackagesSettingsUnchanged:true};
}
function test(id){const r=read(doc+'/Processes/'+id+'/NativeResult.json');if(!r.success||!r.fresh||r.nativeExitCode!==0||!r.counts||!+r.counts.passed||['failed','skipped','inconclusive'].some(k=>+(r.counts[k]||0)))throw Error('Executed passing test required '+id);return r;}
function record(name,r){const p=doc+'/Registry-'+name+'.json';fs.writeFileSync(path.join(root,p),JSON.stringify(r,null,2),{flag:'wx'});const x=spawnSync(path.join(root,'.phase-tools/blender-4.5.15-windows-x64/4.5/python/bin/python.exe'),['C:/Users/Kevin/.agents/skills/art-asset-registry/scripts/registry.py','record','--json',p,'--root',root],{encoding:'utf8',windowsHide:true});fs.writeFileSync(path.join(root,doc+'/Registry-'+name+'-receipt.json'),JSON.stringify({exitCode:x.status,stdout:x.stdout,stderr:x.stderr},null,2));if(x.status!==0)throw Error(x.stdout+x.stderr);console.log('Recorded '+name);}
const [action,...args]=process.argv.slice(2);
if(action==='gate'){
 const runs=args.map(test);if(!runs.some(r=>r.action==='edit')||!runs.some(r=>r.action==='play'))throw Error('Both Edit/Play required');
 const sources=source(),integrity=invariant(sources),scene=read(doc+'/SceneInvariant.json');if(!scene.passed)throw Error('Scene invariant required');
 fs.writeFileSync(path.join(root,doc+'/BuildGate.json'),JSON.stringify({utc:new Date().toISOString(),passed:true,runs:runs.map(r=>({id:r.id,action:r.action,passed:+r.counts.passed})),sources,integrity,scene},null,2),{flag:'wx'});
 console.log(JSON.stringify({files:sources.length,modified:integrity.modified.map(r=>r.path),added:integrity.added.length,runs:runs.map(r=>({id:r.id,passed:+r.counts.passed}))}));
}else if(action==='registry'||action==='scene'){
 const id=args[0];if(action==='registry'){const r=read(doc+'/Processes/player-'+id+'/NativeResult.json');if(!r.success||!r.fresh||r.nativeExitCode!==0)throw Error('Successful executed player required');}
 const latest=new Map(fs.readFileSync(path.join(root,'ArtDirection/assets.jsonl'),'utf8').trim().split(/\r?\n/).map(JSON.parse).map(r=>[r.id,r]));const scene=latest.get('phase9/place/first-lament-v001');
 if(!fs.existsSync(path.join(root,doc+'/Registry-scene.json')))record('scene',{id:scene.id,kind:scene.kind,source:'authored',status:'candidate',parent:[...new Set([...(scene.parent||[]),base+'/art',base+'/audio'])],files:scene.files.map(f=>({path:f.path,role:f.role})),tool:{skill:'unity-3d-level',script:'Assets/Tools/StudioMapIntegration/Editor/FirstLamentPolishGeometry.cs',version:'1'},note:'Seven first-dungeon improvements. SceneInvariant verifies4219 original serialized colliders and original camera/navigation/physics; other dungeons preserved. Runtime portal changes only mesh/material, not its two capsules. Candidate pending human review.'});
 if(action==='registry'){const collection=doc+'/Players/'+id+'/Collection';record('qa',{id:base+'/qa',kind:'qa-sheet',source:'authored',status:'candidate',parent:[base+'/art',base+'/audio'],files:fs.readdirSync(path.join(root,collection)).filter(n=>n.endsWith('.png')).map(n=>({path:collection+'/'+n,role:'preview'})),tool:{skill:'unity-debug',script:'Assets/Game/Scripts/Phase7/Runtime/FirstLamentPolishAcceptance.cs',version:'1'},note:'Unedited actual camera/native captures. Sentinel/cutaway/background-off frames remain diagnostics and do not represent normal play. No human artistic approval.'});}
}else if(action==='final-check'){
 const gate=read(doc+'/BuildGate.json');gate.runs.forEach(r=>test(r.id));const now=source();if(JSON.stringify(now)!==JSON.stringify(gate.sources))throw Error('Sources differ from tested gate');
 const integrity=invariant(now),build=args[0],id=args[1],built=read('Docs/Phase9/TripoMapIntegration_20261125_01/Runs/'+build+'-build.json'),native=read(doc+'/Processes/player-'+id+'/NativeResult.json');
 if(built.result!=='Succeeded'||built.errors||!native.success||!native.fresh||native.nativeExitCode!==0||native.build!==build||native.failed||native.runtimeErrors)throw Error('Build/native not approved');
 const log=fs.readFileSync(path.join(root,doc+'/Processes/player-'+id+'/Player.log'),'utf8');const presentationDiagnostics=(log.match(/PresentFrame|WaitForLastPresentation/g)||[]).length;
 if(presentationDiagnostics)throw Error('Inspect native presentation diagnostics; do not hide console');
 const result={utc:new Date().toISOString(),passed:true,sourceMatchesTestedBuild:true,sourceFiles:now.length,...integrity,build:built,native,presentationDiagnostics,humanArtApproved:false,phaseClosed:false};
 fs.writeFileSync(path.join(root,doc+'/ChangeManifest.json'),JSON.stringify(result,null,2));console.log(JSON.stringify({files:now.length,modified:integrity.modified.length,added:integrity.added.length,edit:gate.runs.find(r=>r.action==='edit').passed,play:gate.runs.find(r=>r.action==='play').passed,native:native.passed,presentationDiagnostics}));
}else throw Error('gate/scene/registry/final-check required');
