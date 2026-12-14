// Schema-1 append-only records using local Node (Python registry CLI is unavailable here).
const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto');
const root=path.resolve(__dirname,'../..'),doc='Docs/Phase9/TripoMapIntegration_20261125_01',player=process.argv[2];
if(!/^[A-Za-z0-9_-]+$/.test(player||''))throw Error('Explicit verified native player id required');
const read=p=>JSON.parse(fs.readFileSync(path.join(root,p),'utf8')),hash=p=>crypto.createHash('sha256').update(fs.readFileSync(path.join(root,p))).digest('hex');
const native=read(doc+'/Processes/player-'+player+'/native-result.json');if(!native.success||native.nativeExitCode!==0)throw Error('Passing real native execution required');
const gate=read(doc+'/BuildGate.json');if(!gate.passed)throw Error('Passing current test gate required');
const ledgerPath=path.join(root,'ArtDirection/assets.jsonl'),before=fs.readFileSync(ledgerPath),latest=new Map();
for(const line of before.toString('utf8').split(/\r?\n/))if(line.trim()){const r=JSON.parse(line);latest.set(r.id,r);}
const owners=new Map();for(const r of latest.values())for(const f of r.files||[])owners.set(f.path,r.id);
function file(p,role){if(!fs.existsSync(path.join(root,p)))throw Error('Actual file required: '+p);if(owners.has(p))throw Error('File already recorded by '+owners.get(p));return {path:p,role,sha256:hash(p),bytes:fs.statSync(path.join(root,p)).size};}
const ts=new Date().toISOString(),rows=[],qa='phase9/studio-map/v001/native-review-20261126';
function record(r){if(latest.has(r.id)||rows.some(x=>x.id===r.id))throw Error('Preserve existing record id '+r.id);for(const id of r.parent||[])if(!latest.has(id)&&!rows.some(x=>x.id===id))throw Error('Known lineage required '+id);rows.push({schema:1,rev:1,ts,status:'candidate',source:'authored',...r});}
const visual=doc+'/Players/'+player+'/Visual',captures=fs.readdirSync(path.join(root,visual)).filter(p=>p.endsWith('.png'));
record({id:qa,kind:'qa-sheet',files:captures.map(p=>file(visual+'/'+p,'preview')),tool:{skill:'unity-debug',script:'Assets/Game/Scripts/Phase7/Runtime/StudioMapAcceptance.cs',version:'1'},gates:[{name:'real-native-player-exit',value:native.nativeExitCode,limit:0,pass:true}],verdict:'green',note:'Native campaign evidence. Overview camera temporarily disables fog; game images preserve production camera/fog. Technical review does not grant human art approval.'});
const receipt=read(doc+'/Runs/studio-map-apply-20261126-05-placements.json');
const meshIds=[];
for(let i=0;i<6;i++){
 const fit=receipt.fits[i],id='phase9/studio-map/v001/bridge-'+(i+1)+'-profile-05',p='Assets/Game/Data/Phase9Veldrath/StudioMapIntegration/studio-map-apply-20261126-05/Meshes/StudioBridge_'+(i+1)+'_ProfileFitted.asset';meshIds.push(id);
 record({id,kind:'mesh',class:'hero-prop',parent:['phase9/tripo-studio/v001/'+fit.SourceId.toLowerCase()+'/unity-candidate'],files:[file(p,'shipped'),file(p+'.meta','shipped')],links:[{rel:'evidence',to:qa,rev:1}],tool:{skill:'unity-3d-models',script:'Assets/Tools/StudioMapIntegration/Editor/StudioMapBridgeFit.cs',version:'1'},params:{source:fit.SourceId,sourceTriangles:fit.SourceTriangles,bridge:fit.BridgeId,server_label:'local-only'},gates:[{name:'source-triangles',value:fit.SourceTriangles,limit:30000,pass:fit.SourceTriangles<=30000},{name:'author-floor-error-m',value:fit.MaximumFloorError,limit:.1,pass:fit.MaximumFloorError<.1},{name:'independent-edit-and-play-gate',value:gate.runs.map(r=>r.passed),limit:'Executed current suites',pass:true},{name:'real-native-player',value:native.passed,limit:1,pass:native.passed>0}],verdict:'green',note:'Source preserved. Shared six-metre crossing and original collision retained. Prepared candidate fitted locally; human art acceptance remains pending.'});
}
const nav='Assets/Game/Data/Phase9Veldrath/StudioMapIntegration/studio-map-apply-20261126-05/Navigation.asset';
record({id:'phase9/studio-map/v001/proxy-navigation-05',kind:'other',parent:meshIds,files:[file(nav,'shipped'),file(nav+'.meta','shipped')],tool:{skill:'unity-3d-level',script:'Assets/Tools/StudioMapIntegration/Editor/StudioMapApply.cs',version:'1'},inputs:[{path:'Assets/Scenes/VeldrathReference.unity',sha256:hash('Assets/Scenes/VeldrathReference.unity')}],gates:[{name:'native-campaign-motor-journey',value:native.passed,limit:1,pass:true}],verdict:'green',note:'Baked using existing PhysicsColliders surface, original crossings and simple environment proxies. No new campaign progression.'});
const savedScene=fs.readFileSync(path.join(root,'Assets/Scenes/VeldrathReference.unity'),'utf8');
for(const trial of ['02','03','04'])
{
 const directory='Assets/Game/Data/Phase9Veldrath/StudioMapIntegration/studio-map-apply-20261126-'+trial;
 if(!fs.existsSync(path.join(root,directory)))continue;
 for(const name of ['Navigation.asset',...Array.from({length:6},(_,i)=>'Meshes/StudioBridge_'+(i+1)+'_ProfileFitted.asset')])
 {
  const p=directory+'/'+name;if(!fs.existsSync(path.join(root,p)))continue;
  const guid=fs.readFileSync(path.join(root,p+'.meta'),'utf8').match(/guid: (\w+)/)[1];if(savedScene.includes(guid))throw Error('Historical trial still referenced by saved campaign: '+p);
  const bridge=name.match(/StudioBridge_(\d+)/),source=bridge?((+bridge[1])%2?'BridgeMainTimberSpan_v003':'BridgeSecondaryStoneSpan_v002'):null;
  record({id:'phase9/studio-map/v001/trial-'+trial+'-'+(bridge?'bridge-'+bridge[1]:'navigation'),kind:bridge?'mesh':'other',class:bridge?'hero-prop':'env-prop',status:'unused',parent:source?['phase9/tripo-studio/v001/'+source.toLowerCase()+'/unity-candidate']:[],files:[file(p,'derived'),file(p+'.meta','derived')],tool:{skill:'unity-3d-level',script:'Assets/Tools/StudioMapIntegration/Editor/StudioMapApply.cs',version:'1'},gates:[{name:'not-referenced-by-current-scene',value:true,limit:true,pass:true}],verdict:'failed',note:'Preserved local historical trial. Superseded during floor/silhouette investigation, not accepted visually and not used by the current campaign. No remote generation.'});
 }
}
if(!fs.readFileSync(ledgerPath).equals(before))throw Error('Ledger changed concurrently');
const text=(before.length&&before[before.length-1]!==10?'\n':'')+rows.map(r=>JSON.stringify(r)).join('\n')+'\n';fs.appendFileSync(ledgerPath,text,'utf8');
const issues=[];for(const r of rows)for(const f of r.files)if(hash(f.path)!==f.sha256)issues.push(f.path);
fs.writeFileSync(path.join(root,doc,'RegistryIntegration.json'),JSON.stringify({utc:ts,records:rows.map(r=>r.id),fileCount:rows.reduce((n,r)=>n+r.files.length,0),ledgerPrefixPreserved:fs.readFileSync(ledgerPath).subarray(0,before.length).equals(before),humanArtApproved:false,implementation:'Local Node schema-1 append; official Python CLI unavailable, not claimed as executed.',issues,passed:issues.length===0},null,2));console.log(JSON.stringify({records:rows.length,issues}));if(issues.length)process.exitCode=2;
