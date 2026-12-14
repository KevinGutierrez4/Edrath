const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto');
const root=path.resolve(__dirname,'../..'),doc='Docs/Phase9/FirstLamentExterior_20261129_01',runs='Docs/Phase9/FirstLamentEntranceImplementation_20261129_02/Processes',backup='.phase-backups/FirstLamentExteriorBefore_20261129_01';
const read=p=>JSON.parse(fs.readFileSync(path.join(root,p),'utf8').replace(/^\uFEFF/,'')),sha=p=>crypto.createHash('sha256').update(fs.readFileSync(path.join(root,p))).digest('hex');
function walk(p){return fs.readdirSync(path.join(root,p),{withFileTypes:true}).flatMap(e=>e.isDirectory()?walk(p+'/'+e.name):[p+'/'+e.name]);}
const sources=()=>['Assets','Packages','ProjectSettings'].flatMap(walk).sort().map(p=>({path:p,sha256:sha(p)}));
const write=(name,r)=>fs.writeFileSync(path.join(root,doc,name),JSON.stringify(r,null,2),{flag:'wx'});
function sceneBlocks(file){const text=fs.readFileSync(path.join(root,file),'utf8'),matches=[...text.matchAll(/^--- !u!(\d+) &(-?\d+)(?: stripped)?\r?$/gm)];return new Map(matches.map((m,i)=>[m[2],{type:m[1],text:text.slice(m.index,i+1<matches.length?matches[i+1].index:text.length)}]));}
function tests(id){const r=read(doc+'/Processes/'+id+'/NativeResult.json');if(!r.success||!r.fresh||r.nativeExitCode!==0||!r.counts?.passed||r.counts.failed||r.counts.skipped||r.counts.inconclusive)throw Error('Current tests did not pass: '+id);return r;}
if(process.argv[2]==='gate'){
 const receipts=['exterior-final-edit-20261129-02','exterior-final-play-20261129-02'].map(tests);
 const before=read(doc+'/BeforeSources.json'),now=sources(),old=new Map(before.map(f=>[f.path,f.sha256])),current=new Map(now.map(f=>[f.path,f.sha256]));
 const modified=before.filter(f=>current.has(f.path)&&current.get(f.path)!==f.sha256).map(f=>f.path),removed=before.filter(f=>!current.has(f.path)).map(f=>f.path),added=now.filter(f=>!old.has(f.path)).map(f=>f.path);
 const allowed=new Set(['Assets/Scenes/VeldrathReference.unity','Assets/Game/Scripts/Phase7/Runtime/FirstLamentEntrancePresentation.cs','Assets/Game/Scripts/Phase7/Runtime/FirstLamentMapAcceptance.cs','Assets/Game/Scripts/Editor/FirstLamentEntranceLiveBridge.cs','Assets/Game/Scripts/Phase7/Tests/PlayMode/FirstLamentEntranceJourney.cs']);
 const newAllowed=/^(Assets\/Game\/Art\/Phase9FirstLamentExterior_v001(?:\/|\.meta$)|Assets\/Tools\/StudioMapIntegration\/(?:Editor\/FirstLamentExterior(?:Author|Geometry|Natural|Organic)|Tests\/EditMode\/FirstLamentExteriorTests)\.cs(?:\.meta)?$|Assets\/Game\/Scripts\/Phase7\/(?:Runtime\/FirstLamentExteriorAcceptance|Tests\/PlayMode\/FirstLamentExteriorJourney)\.cs(?:\.meta)?$)/;
 if(removed.length||modified.some(p=>!allowed.has(p))||added.some(p=>!newAllowed.test(p)))throw Error('Unexpected source changes: '+JSON.stringify({modified,removed,added:added.filter(p=>!newAllowed.test(p))}));
 const a=sceneBlocks(backup+'/Assets/Scenes/VeldrathReference.unity'),b=sceneBlocks('Assets/Scenes/VeldrathReference.unity'),changed=[],missing=[];let roots=false;
 for(const[id,block]of a){const next=b.get(id);if(!next){missing.push(id);continue;}if(block.text!==next.text){if(block.text.includes('\nSceneRoots:')){const rootsOf=s=>[...s.matchAll(/- \{fileID: (-?\d+)\}/g)].map(m=>m[1]),oldRoots=rootsOf(block.text),newRoots=rootsOf(next.text);roots=oldRoots.every(x=>newRoots.includes(x))&&newRoots.length===oldRoots.length+1;}else changed.push({id,type:block.type});}}
 if(changed.length||missing.length||!roots)throw Error('Original scene objects changed '+JSON.stringify({changed,missing,roots}));
 const physicsTypes=new Set(['64','65','135','136','143','154']);const physics=[...a.values()].filter(x=>physicsTypes.has(x.type)).length;
 const manifest=read(backup+'/Manifest.json');if(manifest.entries.some(f=>sha(backup+'/'+f.path)!==f.sha256))throw Error('Backup mismatch');
 const extra=read(backup+'/NativeAcceptanceBackup.json');if(sha(backup+'/'+extra.path).toUpperCase()!==extra.sha256)throw Error('Native acceptance backup changed');
 const journey=read(backup+'/InteriorJourneyBackup.json');if(sha(backup+'/'+journey.path).toUpperCase()!==journey.sha256)throw Error('Interior journey backup changed');
 const scene={passed:true,originalBlocks:a.size,originalPhysicsBlocks:physics,allOriginalObjectsAndTransformsIdentical:true,onlySceneRootsAppend:true,newBlocks:[...b.keys()].filter(id=>!a.has(id)).length};
 write('SceneInvariant.json',scene);write('BuildGate.json',{utc:new Date().toISOString(),passed:true,sources:now,modified,added,removed,runs:receipts.map(r=>({id:r.id,action:r.action,counts:r.counts})),scene,backupFilesVerified:manifest.entries.length+2});
 console.log(JSON.stringify({passed:true,modified,added:added.length,scene,edit:receipts.filter(r=>r.action==='edit').reduce((n,r)=>n+r.counts.passed,0),play:receipts.filter(r=>r.action==='play').reduce((n,r)=>n+r.counts.passed,0)}));
}else if(process.argv[2]==='final'){
 const gate=read(doc+'/BuildGate.json');if(JSON.stringify(gate.sources)!==JSON.stringify(sources()))throw Error('Sources changed after verified gate');
 const build='edrath-f9-cumulative-20261129-05',native=read(runs+'/player-exterior-native-20261129-01/NativeResult.json'),report=read('Docs/Phase9/TripoMapIntegration_20261125_01/Runs/'+build+'-build.json');
 if(!native.success||native.nativeExitCode!==0||!native.fresh||native.build!==build||native.failed||native.runtimeErrors||report.result!=='Succeeded'||report.errors)throw Error('Build/native not verified');
 write('FinalVerification.json',{passed:true,utc:new Date().toISOString(),sourcesMatchTestsAndBuild:true,build:report,native,phaseClosed:false,humanArtApproved:false});
 console.log(JSON.stringify({passed:true,build,native:native.passed,warnings:report.warnings}));
}else throw Error('gate/final');
