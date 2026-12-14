// Preserve authoring-v2 as historical evidence; v3 reflects the measured live presentation.
const fs=require('fs'),crypto=require('crypto');
const input='Docs/Verification/WeaponGrips/authoring-v2.json',out='Docs/Verification/WeaponGrips/authoring-v3.json';
if(fs.existsSync(out))throw Error('Current revision already exists; inspect instead of overwriting.');
const data=JSON.parse(fs.readFileSync(input));data.version=3;data.previous=input;data.utc=new Date().toISOString();
data.method+='; visual audit: two Bow side-view bindings use the visible palm, demonstrated by 48 paired renders; all other original binding values and hand landmarks retained.';
for(const binding of data.bindings)if(binding.kind==='Bow'&&(binding.direction===2||binding.direction===6))binding.hand=binding.direction===2?'Left':'Right';
for(const frame of data.frames)frame.sha256=crypto.createHash('sha256').update(fs.readFileSync(frame.path)).digest('hex');
data.evidence='Docs/VisualAuditAndCamera/Evidence/bow-profile-palm-adoption-20261106-01';
fs.writeFileSync(out,JSON.stringify(data,null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({out,frames:data.frames.length,bindings:data.bindings.length}));
