const fs=require('node:fs'),path=require('node:path'),{spawn}=require('node:child_process');
const root='C:/Users/Kevin/EDRARH',doc=path.join(root,'.phase-work/NivoriaAtlasExpansion_20261207'),file=path.join(doc,'DeliveryPipeline02.json');
if(fs.existsSync(file))throw Error('Preserve previous pipeline');const state={success:false,startedUtc:new Date().toISOString()};
function save(){fs.writeFileSync(file,JSON.stringify(state,null,2));}
async function run(command,args){state.stage=path.basename(command)+' '+args.join(' ');save();await new Promise((resolve,reject)=>{const child=spawn(command,args,{cwd:root,windowsHide:true,stdio:'inherit'});child.on('error',reject);child.on('exit',code=>code===0?resolve():reject(Error('Failed stage exit '+code+': '+state.stage)));});}
(async()=>{
 const checkFile=path.join(doc,'Checks-06-04.json');const end=Date.now()+25*60*1000;while(!JSON.parse(fs.readFileSync(checkFile)).finishedUtc){if(Date.now()>end)throw Error('Current checks still running');await new Promise(r=>setTimeout(r,3000));}if(!JSON.parse(fs.readFileSync(checkFile)).success)throw Error('Final checks failed');
 await run(process.execPath,['Tools/Verification/PrepareNivoriaAtlasBuild.cjs','atlas-expanded-edit-06','atlas-expanded-play-04','02']);
 await run(process.execPath,['Tools/Verification/QueueNivoriaAtlasExpansion.cjs','build','atlas-expanded-build-02']);
 const build=JSON.parse(fs.readFileSync(path.join(doc,'BuildResult.json')));if(!build.success)throw Error('Build failed');
 fs.copyFileSync(path.join(root,'Builds/Windows/edrath-f10-entrance-expansion-20261207-02/Jugar-sin-sonido.cmd'),path.join(root,path.dirname(build.path),'Jugar-sin-sonido.cmd'));
 await run(process.execPath,['Tools/Verification/RunNivoriaAtlasNative.cjs','atlas-expanded-native-02']);
 await run('python',['-X','utf8','Tools/Verification/FinalizeNivoriaAtlasExpansion.py']);
 await run(process.execPath,['Tools/Verification/PublishNivoriaAtlasDelivery.cjs']);
 await run(process.execPath,['Tools/Verification/VerifyNivoriaAtlasDelivery.cjs']);
 state.success=true;state.stage='complete';state.finishedUtc=new Date().toISOString();save();
})().catch(error=>{state.error=error.stack;state.finishedUtc=new Date().toISOString();save();console.error(error.stack);process.exitCode=2;});
