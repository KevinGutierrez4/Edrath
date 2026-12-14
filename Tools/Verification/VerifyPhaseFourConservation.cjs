'use strict';
const fs=require('fs'),crypto=require('crypto'),path=require('path');
const hash=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const baseline=JSON.parse(fs.readFileSync('Docs/Phase4/Evidence/Baseline.json','utf8'));
const changed=[],missing=[];
for(const row of baseline.files){if(!fs.existsSync(row.path))missing.push(row.path);else if(hash(row.path)!==row.sha256)changed.push(row.path);}
const protectedFiles=baseline.files.filter(r=>/^(Assets|Packages|ProjectSettings)\//.test(r.path)&&!['Assets/Game/Scripts/Runtime/SceneFlow/Bootstrap.cs','Assets/Game/Scripts/Runtime/SceneFlow/SceneLoader.cs','Assets/Game/Scripts/Runtime/Weapons/WeaponWorld.cs','ProjectSettings/EditorBuildSettings.asset'].includes(r.path));
const failures=protectedFiles.filter(r=>!fs.existsSync(r.path)||hash(r.path)!==r.sha256).map(r=>r.path);
const report={utc:new Date().toISOString(),baselineFiles:baseline.files.length,protectedFiles:protectedFiles.length,protectedFailures:failures,changed,missing,success:failures.length===0&&missing.length===0,note:'Three existing runtime integration changes precede this resumed session. New Phase4 sources/data/scene are additional, not a replacement for protagonist/animation sources. EditorBuildSettings adds the demo scene.'};
fs.writeFileSync('Docs/Phase4/Evidence/ProtectedSources-20261109-03.json',JSON.stringify(report,null,2)+'\n',{flag:'wx'});
if(!report.success)throw Error('Protected source difference');
console.log(JSON.stringify(report));