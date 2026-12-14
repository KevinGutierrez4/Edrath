const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto');
const root=path.resolve(__dirname,'../..');
const records=fs.readFileSync(path.join(root,'ArtDirection/assets.jsonl'),'utf8').trim().split(/\r?\n/).map(JSON.parse),latest=new Map(records.map(r=>[r.id,r]));
const sceneRecords=[...latest.values()].filter(r=>r.files.some(f=>f.path==='Assets/Scenes/VeldrathFirstLament.unity'));
const current=[...latest.values()].filter(r=>r.id.startsWith('phase9/first-lament-architecture/20261128/'));
const checked=[...new Map([...current,...sceneRecords].map(r=>[r.id,r])).values()],mismatches=[];
for(const r of checked)for(const f of r.files){const absolute=path.join(root,f.path);if(!fs.existsSync(absolute)||crypto.createHash('sha256').update(fs.readFileSync(absolute)).digest('hex')!==f.sha256)mismatches.push(f.path);}
const result={utc:new Date().toISOString(),sceneOwners:sceneRecords.map(r=>({id:r.id,rev:r.rev,status:r.status,files:r.files.length})),records:current.map(r=>({id:r.id,rev:r.rev,status:r.status,files:r.files.length})),checkedFiles:checked.reduce((n,r)=>n+r.files.length,0),mismatches,success:sceneRecords.length===1&&!mismatches.length};
fs.writeFileSync(path.join(root,'Docs/Phase9/FirstLamentArchitecture_20261128_01/LedgerAudit.json'),JSON.stringify(result,null,2));console.log(JSON.stringify(result));if(!result.success)process.exitCode=2;
