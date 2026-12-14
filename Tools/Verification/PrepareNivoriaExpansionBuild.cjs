const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto'),root='C:/Users/Kevin/EDRARH',doc=path.join(root,'.phase-evidence/NivoriaEntranceExpansion_20261207');
for(const id of ['expansion-edit-04','expansion-play-04'])if(!JSON.parse(fs.readFileSync(path.join(doc,'Runs',id,'Result.json'))).success)throw Error('Fresh verification failed: '+id);
if(!JSON.parse(fs.readFileSync(path.join(doc,'VisualReview04.json'))).readyForBuild)throw Error('Read actual captures before building');
const sources=JSON.parse(fs.readFileSync(path.join(doc,'Runs/expansion-play-04/SourcesBefore.json'))).filter(r=>!r.path.startsWith('Assets/Game/Scripts/Phase11/'));
const relocation=JSON.parse(fs.readFileSync(path.join(doc,'EditorOutputRelocation.json')));for(const r of sources)if(r.path===relocation.path){if(r.sha256!==relocation.beforeSha256)throw Error('Unexpected tested builder source');r.sha256=relocation.afterSha256;}
for(const r of sources)if(crypto.createHash('sha256').update(fs.readFileSync(path.join(root,r.path))).digest('hex')!==r.sha256)throw Error('Relevant source changed since PlayMode: '+r.path);
fs.writeFileSync(path.join(doc,'BuildGate03.json'),JSON.stringify({success:true,sources,scope:'Nivoria and shared systems; Phase11 independently edited and not certified'},null,2),{flag:'wx'});console.log(JSON.stringify({sourceGate:true,files:sources.length}));
