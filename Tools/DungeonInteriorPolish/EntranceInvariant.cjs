const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto');
const root=path.resolve(__dirname,'../..'),doc='Docs/Phase9/Entrances_20261205_01';const read=p=>fs.readFileSync(path.join(root,p),'utf8'),digest=s=>crypto.createHash('sha256').update(s).digest('hex');
const blocks=s=>new Map((s.match(/--- !u![^\n]+\n[\s\S]*?(?=--- !u!|$)/g)||[]).map(s=>[s.match(/^--- !u!\d+ &(-?\d+)/)[1],s]));
const before=blocks(read('.phase-backups/Entrances_20261205_01/Assets/Scenes/VeldrathReference.unity')),after=blocks(read('Assets/Scenes/VeldrathReference.unity'));
const missing=[],changed=[],allowed=[],defaults=[];
for(const [id,b]of before)
{
 if(!after.has(id))missing.push(id);
 else if(digest(b)!==digest(after.get(id)))
 {
  if(/\nSceneRoots:\n/.test(b))allowed.push(id);
  else if(id==='2085443153'&&!b.includes('MaximumGuideGap:')&&after.get(id).replace(/  MaximumGuideGap: 125\r?\n/,'')===b&&read('Assets/Game/Scripts/Phase7/Runtime/VeldrathLandscapeFinish.cs').includes('MaximumGuideGap=125'))defaults.push({id,field:'MaximumGuideGap',value:125,reason:'Existing script default serialized by Unity; no behavior change'});
  else changed.push({id,header:b.split('\n')[1]});
 }
}
const sourceBefore=read('.phase-backups/Entrances_20261205_01/Assets/Game/Scripts/Phase7/Runtime/CanonicalVeldrathRegionalEntrances.cs').replace('"Santuario: faltan D1–D3":"Entrar a mazmorra D"+(index+1)','"Santuario cerrado · completa las tres mazmorras":"Entrar · "+VeldrathRegionalLocations.DungeonName(index)');
const onlyLabelsChanged=sourceBefore===read('Assets/Game/Scripts/Phase7/Runtime/CanonicalVeldrathRegionalEntrances.cs');
const result={utc:new Date().toISOString(),originalBlocks:before.size,afterBlocks:after.size,newBlocks:[...after.keys()].filter(k=>!before.has(k)).length,allowedRootListChanges:allowed,serializedDefaults:defaults,missing,changed,onlyLabelsChanged,success:missing.length===0&&changed.length===0&&onlyLabelsChanged};fs.writeFileSync(path.join(root,doc,'SceneInvariant.json'),JSON.stringify(result,null,2));console.log(JSON.stringify(result));if(!result.success)process.exitCode=2;
