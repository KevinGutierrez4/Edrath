const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto');
const root=path.resolve(__dirname,'../..'),doc='Docs/UI/CharacterAndOptions_20261202_01';
const hash=p=>crypto.createHash('sha256').update(fs.readFileSync(path.join(root,p))).digest('hex');
const read=p=>JSON.parse(fs.readFileSync(path.join(root,p),'utf8'));
const backups=['02','03','04','05','06'].map(id=>'.phase-backups/CharacterOptionsBefore_20261202_'+id);
const changed=[],same=[],receipts=[];
for(const dir of backups){const json=read(dir+'/Manifest.json'),rows=Array.isArray(json)?json:json.entries||[json];for(const row of rows){const backup=(row.backup||dir+'/'+row.path).replaceAll('\\','/');if(hash(backup)!==row.sha256.toLowerCase())throw Error('Backup mismatch: '+backup);const current=hash(row.path);const entry={path:row.path,before:row.sha256.toLowerCase(),after:current,backup};(current===entry.before?same:changed).push(entry);receipts.push({path:backup,sha256:hash(backup)});}}
const newAssets=[
'Scripts/Runtime/UI/CharacterCreatorPersonality.cs','Scripts/Runtime/UI/EdrathOptionsSettings.cs','Scripts/Runtime/UI/EdrathOptionsView.cs','Scripts/Runtime/UI/Identity/EdrathAmbientStage.cs',
'Scripts/Runtime/Input/EdrathControlCatalog.cs','Scripts/Runtime/Input/EdrathControlPreferences.cs','Scripts/Editor/CharacterOptionsSetup.cs',
'Tests/EditMode/CharacterOptionsEditTests.cs','Tests/PlayMode/CharacterOptionsJourneyTests.cs','Resources/EdrathControls.asset'
].flatMap(p=>['Assets/Game/'+p,'Assets/Game/'+p+'.meta']).map(p=>({path:p,sha256:hash(p),bytes:fs.statSync(path.join(root,p)).size}));
const protectedFiles=read('Docs/DevelopmentRoadmap/StorageCleanup_20261202_UI/CleanupResult.json').gddAndChecklist;
for(const row of protectedFiles)if(hash(row.path)!==row.sha256.toLowerCase())throw Error('Protected document changed: '+row.path);
for(const p of ['Assets/InputSystem_Actions.inputactions','Assets/Game/Scripts/Runtime/UI/CharacterCreatorHeldPreview.cs'])if(!same.some(r=>r.path===p))throw Error('Protected input/grip source changed: '+p);
const data={utc:new Date().toISOString(),scope:'UI/options only; unrelated CharacterPolish work exists in the shared project and is not attributed to this manifest',changed,same,newAssets,verifiedBackupCopies:receipts.length,protectedFiles:protectedFiles.map(r=>({...r,currentSha256:hash(r.path)})),tools:['Tools/Verification/RunCharacterOptions.cjs','Tools/Verification/CharacterOptionsEvidence.cjs','Tools/Verification/CloseCharacterOptions.cjs'].map(p=>({path:p,sha256:hash(p)})),noPackagesInstalled:true,noSourceAssetsDeleted:true,noNewArtGenerated:true};
fs.writeFileSync(path.join(root,doc,'ChangeManifest.json'),JSON.stringify(data,null,2));
console.log(JSON.stringify({modified:changed.length,unchanged:same.length,newAssetsIncludingMetas:newAssets.length,verifiedBackupCopies:receipts.length,protectedUnchanged:true}));
