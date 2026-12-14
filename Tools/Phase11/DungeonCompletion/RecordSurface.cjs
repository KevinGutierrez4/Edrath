const fs=require('fs'),b='.phase-evidence/XalkoraDungeonCompletion_20261208';
const rows=new Map(fs.readFileSync('ArtDirection/assets.jsonl','utf8').trim().split(/\r?\n/).map(JSON.parse).map(r=>[r.id,r]));
const file='Assets/Game/Resources/Phase11/JungleSurface.shader',owners=[...rows.values()].filter(r=>r.files.some(f=>f.path===file));
if(owners.length!==1)throw Error('Expected exactly one surface owner');const result={file,owner:owners[0].id,revision:owners[0].rev,note:'Proposed separate record was correctly rejected as a duplicate owner. No record was written; the updated map-composition record already includes this surface.'};fs.writeFileSync(b+'/Art/SurfaceOwnershipCheck.json',JSON.stringify(result,null,2));console.log(JSON.stringify(result));
