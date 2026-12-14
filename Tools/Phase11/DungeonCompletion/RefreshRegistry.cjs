const fs=require('fs'),{execFileSync}=require('child_process');
const base='.phase-evidence/XalkoraDungeonCompletion_20261208',id='xalkora/playable-mechanism-and-creature-presentation-20261208';
const rows=new Map(fs.readFileSync('ArtDirection/assets.jsonl','utf8').trim().split(/\r?\n/).map(JSON.parse).map(r=>[r.id,r])),old=rows.get(id);
const record={id,kind:old.kind,source:old.source,status:'candidate',parent:old.parent,links:old.links,files:old.files.map(f=>({path:f.path,role:f.role})),note:'Final navigation correction: physical acid deposit carves its capsule in NavMesh, disabled after solving. Existing rich model dressing retained; no human approval implied.'};
const file=base+'/Art/FinalRegistry-navigation07.json';if(fs.existsSync(file))throw Error('Do not duplicate registry append');fs.writeFileSync(file,JSON.stringify(record,null,2));
process.stdout.write(execFileSync('C:/Users/Kevin/VideoAI/FramePack/framepack_cu126_torch26/system/python/python.exe',['C:/Users/Kevin/.agents/skills/art-asset-registry/scripts/registry.py','record','--root',process.cwd(),'--json',file],{encoding:'utf8'}));
