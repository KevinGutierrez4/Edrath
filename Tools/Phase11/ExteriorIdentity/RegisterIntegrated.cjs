const fs=require('fs'),path=require('path'),{execFileSync}=require('child_process');
const root=process.cwd(),base='.phase-work/Phase11/ExteriorIdentity',python='C:/Users/Kevin/VideoAI/FramePack/framepack_cu126_torch26/system/python/python.exe',registry='C:/Users/Kevin/.agents/skills/art-asset-registry/scripts/registry.py';
const rows=fs.readFileSync('ArtDirection/assets.jsonl','utf8').trim().split(/\r?\n/).map(JSON.parse),latest=new Map(rows.map(r=>[r.id,r]));
function record(r,name){const file=base+'/'+name+'.json';fs.writeFileSync(file,JSON.stringify(r,null,2));const out=execFileSync(python,[registry,'record','--root',root,'--json',file],{encoding:'utf8',windowsHide:true});console.log(out.trim());}
function files(dir){return fs.readdirSync(dir,{withFileTypes:true}).flatMap(e=>e.isDirectory()?files(dir+'/'+e.name):[{path:dir+'/'+e.name,role:e.name.endsWith('.meta')?'derived':'shipped'}]);}
const note='Four distinct decorated entrances, depth vestibules, ten overlooks/shortcuts, material/lighting/settlement finish. Candidate; human art review pending.';
for(const id of ['xalkora/map-composition-20261207-v001','xalkora/archipelago-environments-20261207','xalkora/island-expansion-art-20261207']){
 const old=latest.get(id);record({id,kind:old.kind,source:old.source,status:'candidate',files:old.files.map(f=>({path:f.path,role:f.role})),parent:old.parent||[],inputs:(old.inputs||[]).map(i=>i.path),tool:{skill:'unity-3d-level'},links:[{rel:'made-by',to:'job:f11-exterior-identity-20261207'}],note},id.split('/')[1]+'-record');
}
const owned=new Set([...latest.values()].flatMap(r=>(r.files||[]).map(f=>f.path)));
const kit=[...files('Assets/Game/Art/XalkoraEntranceKit_v001'),...files('Assets/Game/Resources/Phase11/Entrances')];
for(const p of ['Assets/Game/Scripts/Phase11/Runtime/XalkoraEnvironmentFinish.cs','Assets/Game/Scripts/Phase11/Editor/XalkoraEntranceAuthor.cs'])for(const f of [p,p+'.meta'])if(fs.existsSync(f))kit.push({path:f,role:'shipped'});
record({id:'xalkora/entrance-assemblies-unity-v001',kind:'model',source:'authored',status:'candidate',parent:['xalkora/entrance-assemblies-derived-v001'],files:kit.filter(f=>!owned.has(f.path)),tool:{skill:'unity-3d-models'},gates:[{name:'central-passages',value:4,limit:4,pass:true},{name:'editmode-assets-and-trails',value:2,limit:2,pass:true}],note},'UnityKitRecord');
fs.writeFileSync(base+'/SourceManifest.json',JSON.stringify({dateLocal:'2026-12-07',files:[...kit,...['XalkoraArchipelagoLayout.cs','XalkoraArchipelagoArt.cs','XalkoraIslandExplorationArt.cs','XalkoraMapArt.cs','XalkoraNativeVerification.cs'].map(n=>({path:'Assets/Game/Scripts/Phase11/Runtime/'+n}))].map(f=>({path:f.path,sha256:require('crypto').createHash('sha256').update(fs.readFileSync(f.path)).digest('hex')}))},null,2));
