// Detached, hidden continuation: preserves per-run receipts even if the conversation is steered.
const fs=require('node:fs'),path=require('node:path'),{spawn}=require('node:child_process');
const root='C:/Users/Kevin/EDRARH',doc=path.join(root,'Docs/Phase10/EntrancesImplementation_20261207'),state={startedUtc:new Date().toISOString(),stage:'starting',success:false};
function save(){fs.writeFileSync(path.join(doc,'FinalPipeline.json'),JSON.stringify(state,null,2));}
async function run(file,args){state.stage=path.basename(file)+' '+args.join(' ');save();await new Promise((resolve,reject)=>{const p=spawn(file,args,{cwd:root,windowsHide:true,stdio:'inherit'});p.on('error',reject);p.on('exit',code=>code===0?resolve():reject(Error('Stage exited '+code+': '+state.stage)));});}
(async()=>{
 save();await run(process.execPath,['Tools/Verification/QueueNivoriaUnity.cjs','edit','entrances-edit-10','Edrath.Veldrath.Tests.Nivoria','PrepareNivoriaRestLedge.py']);
 await run(process.execPath,['Tools/Verification/QueueNivoriaUnity.cjs','play','entrances-play-15','Edrath.Veldrath.Tests.Nivoria(EntranceJourney|ApproachGeometryTests|SettlementJourney)']);
 await run(process.execPath,['Tools/Verification/PrepareNivoriaEntrancesBuild.cjs']);await run(process.execPath,['Tools/Verification/QueueNivoriaUnity.cjs','build','entrances-build-04']);
 const result=JSON.parse(fs.readFileSync(path.join(doc,'BuildResult.json')));if(!result.success)throw Error('Build receipt failed');
 fs.copyFileSync(path.join(doc,'BuildResult.json'),path.join(doc,'Runs/entrances-build-04/BuildSummary.json'));fs.copyFileSync(path.join(doc,'BuildMessages.txt'),path.join(doc,'Runs/entrances-build-04/BuildMessages.txt'));
 fs.copyFileSync(path.join(root,'Builds/Windows/edrath-f10-settlement-cumulative-20261207-02/Jugar-sin-sonido.cmd'),path.join(root,'Builds/Windows/edrath-f10-entrances-cumulative-20261207-04/Jugar-sin-sonido.cmd'));
 await run(process.execPath,['Tools/Verification/RunNivoriaEntrancesNative.cjs','entrances-native-04']);
 await run('python',['Tools/Verification/FinalizeNivoriaEntrances.py']);await run('python',['Tools/Verification/RegisterNivoriaEntranceDelivery.py']);
 state.stage='complete';state.success=true;state.finishedUtc=new Date().toISOString();save();
})().catch(e=>{state.error=e.stack;state.finishedUtc=new Date().toISOString();save();console.error(e.stack);process.exitCode=2;});
