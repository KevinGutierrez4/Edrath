const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto');
const root=path.resolve(__dirname,'../..'),base='Docs/Phase9/FirstLamentOrganic_20261128_01',full=p=>path.join(root,p),hash=p=>crypto.createHash('sha256').update(fs.readFileSync(full(p))).digest('hex');
const read=p=>JSON.parse(fs.readFileSync(full(p),'utf8').replace(/^\uFEFF/,''));
const mode=process.argv[2];
if(mode==='plan'){
 const areas=read(base+'/Plan.json').areas;const svg='<svg xmlns="http://www.w3.org/2000/svg" viewBox="-29 -113 50 126" style="background:#111b1c">'+areas.map(a=>'<polygon points="'+a.points.map(p=>p.x+','+(-p.y)).join(' ')+'" fill="#647462" fill-opacity=".6" stroke="#ced4b0" stroke-width=".12"/>').join('')+[[0,4],[-9,26],[-20,32],[-8,35],[0,37],[8,35],[0,44],[0,60],[0,77],[0,96]].map(p=>'<circle cx="'+p[0]+'" cy="'+(-p[1])+'" r=".5" fill="#edbd71"/>').join('')+'</svg>';
 fs.writeFileSync(full(base+'/Floorplan.svg'),svg);console.log(JSON.stringify({areas:areas.length,points:areas.reduce((n,a)=>n+a.points.length,0)}));
}else if(mode==='gate'){
 const ids=process.argv.slice(3);if(ids.length!==2)throw Error('Explicit final EditMode and PlayMode IDs');const runs=ids.map(id=>read(base+'/Processes/'+id+'/NativeResult.json'));if(runs.some(r=>!r.success||!r.fresh||r.nativeExitCode!==0))throw Error('Actual passing runs required');
 function walk(p){return fs.readdirSync(full(p),{withFileTypes:true}).flatMap(e=>e.isDirectory()?walk(p+'/'+e.name):[p+'/'+e.name]);}
 const sources=['Assets','Packages','ProjectSettings'].flatMap(walk).filter(p=>!/^Assets\/InitTestScene/.test(p)).map(p=>({path:p,sha256:hash(p)}));fs.writeFileSync(full(base+'/BuildGate.json'),JSON.stringify({utc:new Date().toISOString(),passed:true,runs:runs.map(r=>({id:r.id,action:r.action,passed:+r.counts.passed})),sources},null,2));console.log(JSON.stringify({sourceFiles:sources.length,runs:ids}));
}else if(mode==='integrity'){
 const baseline=read('Docs/Phase9/FirstLamentArchitecture_20261128_01/BuildGate.json').sources,allowed=['Assets/Scenes/VeldrathFirstLament.unity','Assets/Game/Art/Phase9FirstLamentArchitecture_v001/Navigation.asset'];const changed=[],missing=[];
 for(const p of baseline)if(!fs.existsSync(full(p.path)))missing.push(p.path);else if(hash(p.path)!==p.sha256)changed.push({path:p.path,expected:allowed.includes(p.path)});
 const gate=fs.existsSync(full(base+'/BuildGate.json'))?read(base+'/BuildGate.json').sources:[],gateMismatch=gate.filter(p=>!fs.existsSync(full(p.path))||hash(p.path)!==p.sha256).map(p=>p.path);
 const manifest={entries:['FirstLamentOrganicBefore_20261128_01','FirstLamentOrganicSolidsBefore_20261128_01','FirstLamentOrganicWallBefore_20261128_01','FirstLamentOrganicGalleryBefore_20261128_01','FirstLamentOrganicUnionBefore_20261128_01'].flatMap(n=>read('.phase-backups/'+n+'/Manifest.json').entries)},backupMismatch=manifest.entries.filter(p=>hash(p.backup)!==p.sha256).map(p=>p.path);
 const before=fs.readFileSync(full('.phase-backups/FirstLamentOrganicBefore_20261128_01/ArtDirection/assets.jsonl')),after=fs.readFileSync(full('ArtDirection/assets.jsonl'));
 const result={utc:new Date().toISOString(),priorSourceFiles:baseline.length,changed,missing,backups:manifest.entries.length,backupMismatch,gateFiles:gate.length,gateMismatch,ledgerPrefixRetained:after.subarray(0,before.length).equals(before)};
 result.success=!missing.length&&changed.every(p=>p.expected)&&!backupMismatch.length&&!gateMismatch.length&&result.ledgerPrefixRetained;fs.writeFileSync(full(base+'/Integrity.json'),JSON.stringify(result,null,2));console.log(JSON.stringify(result));if(!result.success)process.exitCode=2;
}else throw Error('Explicit plan, gate or integrity action');
