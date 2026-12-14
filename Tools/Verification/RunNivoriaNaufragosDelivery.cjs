const fs=require('node:fs'),path=require('node:path'),{spawn}=require('node:child_process');
const root='C:/Users/Kevin/EDRARH',work=path.join(root,'.phase-work/NivoriaAtlasExpansion_20261207'),file=path.join(work,'NaufragosPipeline.json');
if(fs.existsSync(file))throw Error('Preserve previous pipeline receipt');
const cfg=JSON.parse(fs.readFileSync(path.join(work,'NaufragosDeliveryConfig.json'),'utf8'));
const state={success:false,startedUtc:new Date().toISOString()};
const save=()=>fs.writeFileSync(file,JSON.stringify(state,null,2));
async function run(stage,exe,args){state.stage=stage;save();await new Promise((yes,no)=>{const p=spawn(exe,args,{cwd:root,windowsHide:true,stdio:'inherit'});p.on('error',no);p.on('exit',c=>c===0?yes():no(Error(stage+' exit '+c)));});}
(async()=>{
 await run('source gate',process.execPath,['Tools/Verification/PrepareNivoriaAtlasBuild.cjs',cfg.edit,cfg.play,cfg.suffix]);
 await run('cumulative build',process.execPath,['Tools/Verification/QueueNivoriaAtlasExpansion.cjs','build',cfg.build]);
 const b=JSON.parse(fs.readFileSync(path.join(work,'BuildResult.json'),'utf8'));if(!b.success)throw Error('Build failed');
 fs.copyFileSync(path.join(work,'NaufragosQuietLauncher.cmd'),path.join(root,path.dirname(b.path),'Jugar-sin-sonido.cmd'));
 await run('native campaign',process.execPath,['Tools/Verification/RunNivoriaAtlasNative.cjs',cfg.native]);
 await run('finalize evidence','python',['-X','utf8','Tools/Verification/FinalizeNivoriaNaufragos.py']);
 await run('publish',process.execPath,['Tools/Verification/PublishNivoriaNaufragos.cjs']);
 await run('delivery audit','python',['-X','utf8','Tools/Verification/VerifyNivoriaNaufragos.py']);
 state.success=true;state.stage='complete';state.finishedUtc=new Date().toISOString();save();
})().catch(e=>{state.error=e.stack;state.finishedUtc=new Date().toISOString();save();console.error(e.stack);process.exitCode=2;});
