const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto'),{spawnSync}=require('node:child_process');
const root=path.resolve(__dirname,'../..'),doc='Docs/Phase9/FirstLamentEntranceRear_20261129_01',prior='Docs/Phase9/FirstLamentEntranceImplementation_20261129_02',art='Assets/Game/Art/Phase9FirstLamentEntrance_v002';
const read=p=>JSON.parse(fs.readFileSync(path.join(root,p),'utf8').replace(/^\uFEFF/,''));
const hash=p=>crypto.createHash('sha256').update(fs.readFileSync(path.join(root,p))).digest('hex');
function walk(p){return fs.readdirSync(path.join(root,p),{withFileTypes:true}).flatMap(e=>e.isDirectory()?walk(p+'/'+e.name):[p+'/'+e.name]);}
const sources=()=>['Assets','Packages','ProjectSettings'].flatMap(walk).sort().map(p=>({path:p,sha256:hash(p)}));
function write(name,data){fs.writeFileSync(path.join(root,doc,name),JSON.stringify(data,null,2),{flag:'wx'});}
function record(name,r){const input=doc+'/Registry-'+name+'.json';write('Registry-'+name+'.json',r);const x=spawnSync(path.join(root,'.phase-tools/blender-4.5.15-windows-x64/4.5/python/bin/python.exe'),['C:/Users/Kevin/.agents/skills/art-asset-registry/scripts/registry.py','record','--json',input,'--root',root],{encoding:'utf8',windowsHide:true});write('Registry-'+name+'-receipt.json',{exitCode:x.status,stdout:x.stdout,stderr:x.stderr});if(x.status!==0)throw Error(x.stdout+x.stderr);}
const action=process.argv[2];
if(action==='gate'){
 const runs=['rear-edit-20261129-02','rear-play-20261129-02'].map(id=>read(prior+'/Processes/'+id+'/NativeResult.json'));
 if(runs.some(r=>!r.success||!r.fresh||!r.editorApiCompleted||r.counts.failed||r.counts.skipped||r.counts.inconclusive||!r.counts.passed))throw Error('Current successful tests required');
 if(runs[0].counts.passed!==4||runs[1].counts.passed!==1)throw Error('Expected exact test set');
 const before=read(doc+'/BeforeSources.json'),now=sources(),old=new Map(before.map(f=>[f.path,f.sha256])),current=new Map(now.map(f=>[f.path,f.sha256]));
 const removed=before.filter(f=>!current.has(f.path)),changed=before.filter(f=>current.has(f.path)&&f.sha256!==current.get(f.path)).map(f=>f.path),added=now.filter(f=>!old.has(f.path)).map(f=>f.path);
 const allow=new Set([art+'/FirstLamentReturnEntrance.prefab','Assets/Scenes/VeldrathFirstLament.unity','Assets/Game/Scripts/Editor/FirstLamentEntranceLiveBridge.cs','Assets/Tools/StudioMapIntegration/Tests/EditMode/FirstLamentEntranceTests.cs','Assets/Game/Scripts/Phase7/Tests/PlayMode/FirstLamentEntranceJourney.cs']);
 const newAllowed=new Set(['Assets/Tools/StudioMapIntegration/Editor/FirstLamentEntranceRearAuthor.cs','Assets/Tools/StudioMapIntegration/Editor/FirstLamentEntranceRearAuthor.cs.meta',...['RearMasonryClosure','RearAnchoringRoots'].flatMap(n=>[art+'/'+n+'.asset',art+'/'+n+'.asset.meta'])]);
 if(removed.length||changed.some(p=>!allow.has(p))||added.some(p=>!newAllowed.has(p)))throw Error('Unexpected source change '+JSON.stringify({removed,changed,added}));
 const backup='.phase-backups/FirstLamentEntranceRearBefore_20261129_01',manifest=read(backup+'/Manifest.json');
 if(manifest.files.some(f=>hash(backup+'/'+f.path)!==f.sha256))throw Error('Backup changed');
 const apply=read(prior+'/Runs/rear-apply-20261129-02.json');if(!apply.success||!apply.physicsPreserved||!apply.navigationPreserved)throw Error('Apply invariant failed');
 write('BuildGate.json',{utc:new Date().toISOString(),passed:true,runs,sources:now,changed,added,removed,backupFilesVerified:manifest.files.length,physicsPreserved:true,navigationPreserved:true});
 console.log(JSON.stringify({passed:true,changed,added,edit:4,play:1,triangles:apply.triangles,backups:manifest.files.length}));
}else if(action==='registry'){
 const rows=fs.readFileSync(path.join(root,'ArtDirection/assets.jsonl'),'utf8').trim().split(/\r?\n/).map(JSON.parse);
 const previous=rows.filter(r=>r.id==='phase9/first-lament-entrance-implementation/20261129/model').at(-1);
 record('model',{id:previous.id,kind:previous.kind,class:previous.class,source:'authored',status:'candidate',parent:previous.parent,inputs:previous.inputs,files:walk(art).map(p=>({path:p,role:'shipped'})).concat([{path:art+'.meta',role:'shipped'}]),tool:{skill:'unity-3d-level',script:'Assets/Tools/StudioMapIntegration/Editor/FirstLamentEntranceRearAuthor.cs',version:'1'},gates:[{name:'static-triangles',value:11890,limit:12000,pass:true}],note:'Kevin explicitly requested closing the rear. Solid rear masonry and two roots behind the preserved forest plane, no colliders or gameplay changes. Initial foreground overlap found and corrected; fresh final EditMode/PlayMode evidence in FirstLamentEntranceRear_20261129_01. Human art acceptance pending.'});
 console.log('Recorded rear model revision');
}else if(action==='qa'){
 const folder=prior+'/Play/51f912338c98457886b0ea67e771436e';
 record('qa',{id:'phase9/first-lament-entrance-rear/20261129/qa',kind:'qa-sheet',source:'authored',status:'candidate',parent:['phase9/first-lament-entrance-implementation/20261129/model'],files:['Entrance-front.png','Entrance-rear.png','Entry-away.png'].map(n=>({path:folder+'/'+n,role:'preview'})),tool:{skill:'unity-debug',script:'Assets/Game/Scripts/Phase7/Tests/PlayMode/FirstLamentEntranceJourney.cs',version:'3'},note:'Fresh final live-Editor PlayMode campaign captures after rear overlap correction. Agent inspected front and rear; human art approval not inferred. No standalone build executed for this scoped adjustment.'});
 console.log('Recorded final rear QA');
}else if(action==='final'){
 const gate=read(doc+'/BuildGate.json');if(JSON.stringify(sources())!==JSON.stringify(gate.sources))throw Error('Sources changed after final tests');
 write('FinalVerification.json',{utc:new Date().toISOString(),passed:true,sourcesMatchTestedGate:true,editPassed:4,playPassed:1,newBuildGenerated:false,standaloneTestsExecuted:false,phaseClosed:false,humanArtApproved:false});
 console.log(JSON.stringify({passed:true,edit:4,play:1,newBuildGenerated:false}));
}else throw Error('gate/registry/qa/final');
