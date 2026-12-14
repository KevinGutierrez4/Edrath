const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto');
const root=path.resolve(__dirname,'../..'),doc='Docs/Phase9/GroveFinish_20261205_01';
const read=p=>fs.readFileSync(path.join(root,p),'utf8').replace(/^\uFEFF/,''),hash=p=>crypto.createHash('sha256').update(fs.readFileSync(path.join(root,p))).digest('hex');
for(const [run,count] of [['cinematic-grove-finish-edit-textured-04',19],['cinematic-grove-finish-play-close-03',3]])
{
 const r=JSON.parse(read(doc+'/Runs/'+run+'/Result.json'));if(!r.success||!r.fresh||+r.counts.passed!==count||+r.counts.failed!==0||+r.counts.skipped!==0)throw Error('Fresh final QA missing: '+run);
}
const inv=JSON.parse(read(doc+'/EvidenceInventory.json')),external=JSON.parse(read(doc+'/ExternalDocumentChange.json'));
for(const r of inv.protectedFiles)if(hash(r.path)!==r.sha256&&!(r.path===external.path&&hash(r.path)===external.observedSha256))throw Error('Unexpected protected change: '+r.path);
const walk=p=>fs.readdirSync(path.join(root,p),{withFileTypes:true}).flatMap(e=>e.isDirectory()?walk(p+'/'+e.name):[p+'/'+e.name]);
const code=walk('Assets/Game/Scripts').concat(walk('Assets/Tools/StudioMapIntegration')).filter(p=>/\.(cs|shader|asmdef)$/.test(p));
const files=[...new Set(code.concat(walk('Assets/Game/Art/Phase9GroveFinish_v001'),inv.protectedFiles.map(r=>r.path),['Assets/Scenes/VeldrathWhisperGrove.unity','ProjectSettings/EditorBuildSettings.asset','Assets/Game/Art/Phase9FirstLamentKit_v001/FirstLamentParts.fbx','Assets/Game/Art/Phase9FirstLamentKit_v001/Prefabs/FLP_21_MossRock.prefab','Assets/Game/Art/Phase9FirstLamentKit_v001/Prefabs/FLP_29_Boulder.prefab','Assets/Game/Art/Phase9FirstLamentKit_v001/Prefabs/FLP_08_RuinedPillars.prefab']))];
const gate={utc:new Date().toISOString(),success:true,scope:'Final Grove EditMode19/19 and PlayMode3/3; physical owners unchanged; master external update preserved and explicitly reviewed',sources:files.map(path=>({path,sha256:hash(path)}))};fs.writeFileSync(path.join(root,doc,'BuildGate.json'),JSON.stringify(gate,null,2));
console.log(JSON.stringify({gate:true,sources:gate.sources.length}));
