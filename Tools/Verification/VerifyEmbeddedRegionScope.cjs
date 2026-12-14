const fs=require('fs'),crypto=require('crypto');
const folder='Docs/VisualAuditAndCamera/Evidence/embedded-body-region-sync-20261106-01',out=folder+'/scope-verification-02.json';if(fs.existsSync(out))throw Error('Scope evidence already exists; inspect it.');
const before=JSON.parse(fs.readFileSync(folder+'/library-before.json')),after=JSON.parse(fs.readFileSync(folder+'/library-after.json')),data=JSON.parse(fs.readFileSync('Docs/VisualAuditAndCamera/Evidence/embedded-body-region-candidate-01/registration.json'));
const a=before.MonoBehaviour,b=after.MonoBehaviour;let changed=0;const unexpected=[];
for(let i=0;i<a.Sources.length;i++){
 const old=a.Sources[i],next=b.Sources[i];if(JSON.stringify(old)===JSON.stringify(next))continue;changed++;
 if(!old.EmbeddedWeapon)unexpected.push('Unarmed source '+i);
 for(const key of Object.keys(old))if(!['Torso','Waist','Neck','ShoulderLeft','ShoulderRight'].includes(key)&&JSON.stringify(old[key])!==JSON.stringify(next[key]))unexpected.push('Changed '+i+'.'+key);
}
const restA={...a,Sources:null},restB={...b,Sources:null};if(JSON.stringify(restA)!==JSON.stringify(restB))unexpected.push('Non-source library data changed');
let sourcePixelsUnchanged=0;for(const e of data.entries){const actual=crypto.createHash('sha256').update(fs.readFileSync(e.path)).digest('hex');if(actual===e.sha256)sourcePixelsUnchanged++;else unexpected.push('PNG changed '+e.path);}
const unchangedCandidates=data.entries.filter(e=>['torso','waist','neck','shoulderLeft','shoulderRight'].every(k=>JSON.stringify(e.old[k])===JSON.stringify(e.next[k]))).map(e=>e.name).sort();
if(JSON.stringify(unchangedCandidates)!==JSON.stringify(['Bow_Left_1','Staff_Back_7']))unexpected.push('Unexpected unchanged candidates');
const r={utc:new Date().toISOString(),sources:a.Sources.length,processedEmbeddedSources:data.entries.length,changedBodyRegistrations:changed,alreadyMatchingCandidates:unchangedCandidates,sourcePixelsUnchanged,unexpected,pass:changed===254&&sourcePixelsUnchanged===256&&!unexpected.length,note:'Previous audit incorrectly expected all processed records to have different bytes. Two already match the body axis; first failed audit preserved.'};fs.writeFileSync(out,JSON.stringify(r,null,2)+'\n',{flag:'wx'});console.log(JSON.stringify(r));if(!r.pass)process.exitCode=2;
