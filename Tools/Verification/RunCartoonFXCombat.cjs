// Existing local Editor only; never activates or focuses a window.
const fs=require('fs'),path=require('path');const root=path.resolve(__dirname,'../..');
const [command,runId]=process.argv.slice(2);
if(!['status','recover','restore-background','configure','edit','play','regression','build'].includes(command)||!/^[a-z0-9-]+$/.test(runId||''))throw Error('Valid command and fresh run id required.');
const inbox=path.join(root,'Temp/EdrathCombatFxRequest.json'),result=path.join(root,'Docs/Phase4/Evidence/CartoonFXCombatIntegration',runId+'.json');
if(fs.existsSync(inbox)||fs.existsSync(result))throw Error('Pending request or existing evidence; preserve it.');
const started=Date.now();fs.writeFileSync(inbox,JSON.stringify({command,runId}));
(async()=>{while(Date.now()-started<1200000){if(fs.existsSync(result)){const r=JSON.parse(fs.readFileSync(result,'utf8'));if(r.runId!==runId||Date.parse(r.utc)<started-2000)throw Error('Stale verdict');if(['edit','play','regression'].includes(command)&&!fs.existsSync(result.replace(/\.json$/,'.xml')))throw Error('Missing test XML');console.log(JSON.stringify(r));process.exitCode=r.success?0:2;return;}await new Promise(r=>setTimeout(r,1000));}throw Error('No fresh Editor result before timeout');})().catch(e=>{console.error(e);process.exitCode=3});
