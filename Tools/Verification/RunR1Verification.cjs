// Sequential fixed-command driver. Fresh identifiers, real results, no approval inferred.
const fs=require('fs'),path=require('path'),crypto=require('crypto');
process.chdir(path.resolve(__dirname,'../..'));
const retry=process.argv.includes('--retry');
const buildOnly=process.argv.includes('--build-only');
const correctedBuild=process.argv.includes('--corrected-build');
const root='Docs/DevelopmentRoadmap/Phase2Review/R1Correction/Evidence',log=root+(correctedBuild?'/DriverBuild02.json':buildOnly?'/DriverBuild.json':retry?'/DriverRetry.json':'/Driver.json');
if(fs.existsSync(log))throw Error('Fresh driver required; resume actual runs instead.');
const trace={started:new Date().toISOString(),steps:[],state:'starting'};
const save=()=>fs.writeFileSync(log,JSON.stringify(trace,null,2)+'\n');
const delay=ms=>new Promise(r=>setTimeout(r,ms));
async function request(inbox,command,runId,output){
 if(fs.existsSync(inbox)||fs.existsSync(output)||fs.existsSync(output.replace('.json','-started.json')))throw Error('Fresh idle request required '+runId);
 const step={command,runId,requested:new Date().toISOString(),output};trace.steps.push(step);trace.state=command;save();
 fs.writeFileSync(inbox,JSON.stringify({command,runId})+'\n',{flag:'wx'});
 const deadline=Date.now()+40*60*1000;let heartbeat=0;
 while(!fs.existsSync(output)){if(Date.now()>deadline)throw Error('Timed out '+runId+'; do not declare passed or cancel silently.');await delay(1000);if(Date.now()>heartbeat){trace.lastObserved=new Date().toISOString();save();heartbeat=Date.now()+10000;}}
 const result=JSON.parse(fs.readFileSync(output));step.completed=new Date().toISOString();step.result=result;save();console.log(JSON.stringify({runId,success:result.success,passed:result.passed,failed:result.failed,output}));
 if(!result.success||result.failed||result.skipped||result.inconclusive)throw Error('Executed run failed/incomplete: '+runId);
 return result;
}
async function main(){
 const inbox='Temp/EdrathBillboardRequest.json',runs='Docs/Verification/Phase2Billboard/runs/';
 if(retry&&!buildOnly){
  const p=runs+'r1-regression-replay-20261108-01.json',deadline=Date.now()+10*60*1000;trace.state='waiting for selective replay';save();
  while(!fs.existsSync(p)){if(Date.now()>deadline)throw Error('Selective replay did not finish');await delay(1000);}
  const r=JSON.parse(fs.readFileSync(p));if(!r.success||r.passed!==3||r.failed||r.skipped||r.inconclusive)throw Error('Selective replay failed; no full rerun/build claimed.');trace.selectiveReplay=p;save();
 }
 if(buildOnly){for(const [id,count]of [['r1-full-edit-20261108-01',131],['r1-full-play-20261108-02',120]]){const r=JSON.parse(fs.readFileSync(runs+id+'.json'));if(!r.success||r.passed!==count||r.failed||r.skipped||r.inconclusive)throw Error('Full suites not passed');}trace.acceptedExecutedSuites=['r1-full-edit-20261108-01','r1-full-play-20261108-02'];save();}
 const tasks=buildOnly?[]:retry?[['play-tests','r1-full-play-20261108-02']]:[['r1-play-tests','r1-after-play-20261108-01'],['edit-tests','r1-full-edit-20261108-01'],['play-tests','r1-full-play-20261108-01']];
 for(const [command,id]of tasks)await request(inbox,command,id,runs+id+'.json');
 for(let n=1;n<=20;n++){const id=(correctedBuild?'r1-corrected-prebuild-status-20261108-':buildOnly?'r1-final-prebuild-status-20261108-':'r1-prebuild-status-20261108-')+String(n).padStart(2,'0');const r=await request(inbox,'status',id,runs+id+'.json');if(!r.playing&&!r.compiling&&r.message==='Idle')break;if(n===20)throw Error('Editor did not return to idle');await delay(1000);}
 const cleanupDeadline=Date.now()+120000;trace.state='waiting for Test Framework temporary scene cleanup';save();
 while(fs.readdirSync('Assets').some(p=>/^InitTestScene.*\.unity(?:\.meta)?$/.test(p))){if(Date.now()>cleanupDeadline)throw Error('Framework temporary scene cleanup still pending; no source snapshot/build claimed.');await delay(250);}
 const files=[];function walk(p){for(const e of fs.readdirSync(p,{withFileTypes:true})){const q=p+'/'+e.name;if(e.isDirectory())walk(q);else if(!q.includes('/Editor/')){const b=fs.readFileSync(q);files.push({path:q,bytes:b.length,sha256:crypto.createHash('sha256').update(b).digest('hex')});}}}
 ['Assets','Packages','ProjectSettings'].forEach(walk);fs.writeFileSync(root+(correctedBuild?'/BuildSourceSnapshot-02.json':'/BuildSourceSnapshot.json'),JSON.stringify({utc:new Date().toISOString(),scope:'Assets excluding Editor folders; Packages; ProjectSettings immediately before new build.',files},null,2)+'\n',{flag:'wx'});
 const id='r1-anatomy-win64-20261108-'+(correctedBuild?'02':'01');await request('Temp/EdrathWindowsBuildRequest.json','build-windows',id,'Docs/Verification/WindowsBuilds/'+id+'.json');
 trace.state='tests and new build complete; native execution still required';trace.completed=new Date().toISOString();save();
}
main().catch(error=>{trace.state='stopped on error';trace.error=String(error);save();console.error(error);process.exitCode=1;});
