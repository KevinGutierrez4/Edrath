// Later targeted executions supersede the same test's earlier result. This is
// explicitly a per-case coverage record, never a claim of one green full suite.
const fs=require('fs'),crypto=require('crypto');
const out=process.argv[2];if(!out||fs.existsSync(out))throw Error('Fresh coverage output required.');
const runIds=['orbit-integrated-full-play-20261107-01','orbit-final-ui-camera-play-20261107-01','orbit-forward-combat-ui-final-play-20261107-01','orbit-combat-midpoint-editor-20261107-01'];const latest=new Map(),executions=[];
for(const id of runIds){
 const file='Docs/Verification/Phase2Billboard/runs/'+id+'.xml',xml=fs.readFileSync(file,'utf8'),json=JSON.parse(fs.readFileSync(file.replace(/xml$/,'json'),'utf8'));
 const tags=xml.match(/<test-case\b[^>]*>/g)||[];let passed=0,failed=0;
 for(const tag of tags){const name=tag.match(/fullname="([^"]+)"/)?.[1],result=tag.match(/result="([^"]+)"/)?.[1];if(!name||!result)throw Error('Missing test identity/result.');if(result==='Passed')passed++;else failed++;
 const history=latest.get(name)?.history||[];history.push({runId:id,result,xml:file});latest.set(name,{name,result,runId:id,history});}
 if(tags.length!==json.passed+json.failed+json.skipped+json.inconclusive||passed!==json.passed||failed!==json.failed||json.skipped||json.inconclusive)throw Error('XML/JSON case counts differ: '+id);
 executions.push({runId:id,xml:file,xmlSha256:crypto.createHash('sha256').update(xml).digest('hex'),utc:json.utc,passed:json.passed,failed:json.failed,skipped:json.skipped,inconclusive:json.inconclusive,success:json.success});
}
const cases=[...latest.values()],unresolved=cases.filter(c=>c.result!=='Passed');if(cases.length!==110||unresolved.length)throw Error('Unresolved/missing case evidence: '+JSON.stringify({cases:cases.length,unresolved}));
const result={utc:new Date().toISOString(),scope:'Latest executed result per test across the initial full suite and final targeted camera/UI regression. NOT one full-suite execution.',executions,uniqueCases:cases.length,latestPassed:cases.length,unresolved,cases,success:true};fs.writeFileSync(out,JSON.stringify(result,null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({...result,cases:cases.length}));
