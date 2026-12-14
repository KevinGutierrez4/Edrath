// Local allowlisted Editor driver. Does not activate or focus any window.
const fs=require('fs'),path=require('path');
const root=path.resolve(__dirname,'../..');
const [command,runId]=process.argv.slice(2);
if(!['status','tests-edit','tests-play','capture','measure','gallery-lighting','display-camera','inspect-art','refine-art'].includes(command)||!runId||!/^[a-z0-9-]+$/.test(runId))throw Error('Usage: node RunCartoonFXGallery.cjs <command> <fresh-run-id>');
const inbox=path.join(root,'Temp/EdrathCartoonFXRequest.json');
const result=path.join(root,'Docs/Phase4/Evidence',runId.startsWith('cfx-art-')?'CartoonFXArtisticAudit':'CartoonFXSelection',runId+'.json');
if(fs.existsSync(inbox)||fs.existsSync(result))throw Error('Pending request or existing run id; refusing overwrite');
const start=Date.now();fs.writeFileSync(inbox,JSON.stringify({command,runId}));
(async()=>{
 while(Date.now()-start<1200000){
  if(fs.existsSync(result)){
   let r;try{r=JSON.parse(fs.readFileSync(result,'utf8'));}catch{await new Promise(x=>setTimeout(x,500));continue;}
   if(r.runId!==runId||Date.parse(r.utc)<start-2000)throw Error('Stale or mismatched result');
   if(command.startsWith('tests-')&&!fs.existsSync(result.replace(/\.json$/,'.xml')))throw Error('Missing test XML');
   console.log(JSON.stringify(r));process.exitCode=r.success?0:2;return;
  }
  await new Promise(x=>setTimeout(x,1000));
 }
 throw Error('Editor task timed out without a fresh verdict');
})().catch(e=>{console.error(e.message);process.exitCode=3;});
