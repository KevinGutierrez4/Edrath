const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto');
const root='C:/Users/Kevin/EDRARH',doc=path.join(root,'Docs/Phase10/EntrancesImplementation_20261207');
for(const id of ['entrances-edit-10','entrances-play-08','entrances-play-15'])if(!JSON.parse(fs.readFileSync(path.join(doc,'Runs',id,'Result.json'))).success)throw Error('Required real test failed: '+id);
const allSources=JSON.parse(fs.readFileSync(path.join(doc,'Runs/entrances-play-15/SourcesBefore.json'))),sources=allSources.filter(s=>!s.path.startsWith('Assets/Game/Scripts/Phase11/'));
const changed=sources.filter(s=>crypto.createHash('sha256').update(fs.readFileSync(path.join(root,s.path))).digest('hex')!==s.sha256);
if(changed.length)throw Error('Changed since final play: '+changed.map(s=>s.path).join(','));
if(!sources.some(s=>s.path.endsWith('EntranceKit.fbx')))throw Error('Model FBX absent from source gate');
fs.writeFileSync(path.join(doc,'BuildGate.json'),JSON.stringify({success:true,sources,edit:'entrances-edit-10',broadBeforeModels:'entrances-play-08',finalAffected:'entrances-play-15'},null,2),{flag:'w'});
console.log(JSON.stringify({gate:true,sourceFiles:sources.length}));
