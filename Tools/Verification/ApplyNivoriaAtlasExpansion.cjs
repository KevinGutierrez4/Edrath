const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto'),{execFileSync}=require('node:child_process');
const root='C:/Users/Kevin/EDRARH',work=path.join(root,'.phase-work/NivoriaAtlasExpansion_20261207');
const busy=Number(execFileSync('powershell.exe',['-NoProfile','-NonInteractive','-Command',"@(Get-CimInstance Win32_Process -Filter \"Name='Unity.exe'\" | Where-Object {$_.CommandLine -match 'EDRARH'}).Count"],{windowsHide:true,encoding:'utf8'}).trim());
if(busy)throw Error('Unity occupied; leave staged source untouched');
if(fs.existsSync(path.join(work,'Applied.json')))throw Error('Already applied');
const manifest=JSON.parse(fs.readFileSync(path.join(work,'PatchManifest.json'),'utf8')),hash=b=>crypto.createHash('sha256').update(b).digest('hex');
for(const row of manifest.rows){const target=path.join(root,row.path);if(row.before){if(hash(fs.readFileSync(target))!==row.before||hash(fs.readFileSync(path.join(root,manifest.backup,row.path)))!==row.before)throw Error('Source/backup changed '+row.path);}else if(fs.existsSync(target))throw Error('New target already exists '+row.path);if(hash(fs.readFileSync(path.join(work,'Files',row.path)))!==row.after)throw Error('Staged source changed '+row.path);}
const protectedPaths=['Assets/Game/Resources/WorldAtlasG2.json','Assets/Scenes/VeldrathReference.unity','Packages/manifest.json','ProjectSettings/GraphicsSettings.asset','Docs/VisualAuditAndCamera/GDD_v3_FULL_readonly.txt'];
const protectedSources=protectedPaths.map(p=>({path:p,sha256:hash(fs.readFileSync(path.join(root,p)))}));
for(const row of manifest.rows){const target=path.join(root,row.path);fs.mkdirSync(path.dirname(target),{recursive:true});fs.copyFileSync(path.join(work,'Files',row.path),target);}
fs.writeFileSync(path.join(work,'Applied.json'),JSON.stringify({success:true,utc:new Date().toISOString(),files:manifest.rows.length,protectedSources,backup:manifest.backup},null,2));console.log(JSON.stringify({applied:manifest.rows.length,backupVerified:true,protectedSources:protectedSources.length}));
