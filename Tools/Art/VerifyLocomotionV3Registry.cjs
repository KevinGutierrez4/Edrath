const fs=require('fs'),crypto=require('crypto'),assert=require('assert/strict');
const root='ArtDirection/candidates/CharacterLocomotion_v003',registration=JSON.parse(fs.readFileSync(root+'/Registration.json'));
const rows=fs.readFileSync('ArtDirection/assets.jsonl','utf8').trim().split('\n').map(JSON.parse),latest=new Map(rows.map(r=>[r.id,r]));
const files=[...registration.entries.flatMap(e=>[e.path,e.target]),root+'/Registration.json',...new Set(registration.entries.map(e=>e.source))];
for(const path of files){const bytes=fs.readFileSync(path),sha=crypto.createHash('sha256').update(bytes).digest('hex');
 const owners=[...latest.values()].flatMap(r=>r.files.filter(f=>f.path===path));assert(owners.length,'Unregistered '+path);
 for(const file of owners){assert.equal(file.sha256,sha,path);assert.equal(file.bytes,bytes.length,path+' bytes');}
}
const review=latest.get('artdirection/candidates/characterlocomotion-v003/review/final-campaign-loops');assert(review);
for(const file of review.files){const bytes=fs.readFileSync(file.path);assert.equal(file.sha256,crypto.createHash('sha256').update(bytes).digest('hex'),file.path);assert.equal(file.bytes,bytes.length,file.path);}
const result={utc:new Date().toISOString(),passed:true,checked:files.length,reviewFiles:review.files.length,globalHistoricalLedgerNotCertified:true};
fs.writeFileSync(root+'/ScopedRegistryCheck.json',JSON.stringify(result,null,2));console.log(JSON.stringify(result));
