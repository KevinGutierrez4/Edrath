const fs=require('node:fs'),path=require('node:path'),{spawn}=require('node:child_process');
const root='C:/Users/Kevin/EDRARH',doc=path.join(root,'.phase-work/NivoriaAtlasExpansion_20261207'),file=path.join(doc,'DeliveryPipeline.json');
if(fs.existsSync(file))throw Error('Preserve previous pipeline');const state={success:false,startedUtc:new Date().toISOString()};
function save(){fs.writeFileSync(file,JSON.stringify(state,null,2));}
async function run(command,args){state.stage=path.basename(command)+' '+args.join(' ');save();await new Promise((resolve,reject)=>{const child=spawn(command,args,{cwd:root,windowsHide:true,stdio:'inherit'});child.on('error',reject);child.on('exit',code=>code===0?resolve():reject(Error('Failed stage exit '+code+': '+state.stage)));});}
(async()=>{
 if(!JSON.parse(fs.readFileSync(path.join(doc,'Checks-05-03.json'))).success)throw Error('Final checks incomplete');
 await run(process.execPath,['Tools/Verification/PrepareNivoriaAtlasBuild.cjs','atlas-expanded-edit-05','atlas-expanded-play-03','01']);
 await run(process.execPath,['Tools/Verification/QueueNivoriaAtlasExpansion.cjs','build','atlas-expanded-build-01']);
 const build=JSON.parse(fs.readFileSync(path.join(doc,'BuildResult.json')));if(!build.success)throw Error('Build failed');
 fs.copyFileSync(path.join(root,'Builds/Windows/edrath-f10-entrance-expansion-20261207-02/Jugar-sin-sonido.cmd'),path.join(root,path.dirname(build.path),'Jugar-sin-sonido.cmd'));
 await run(process.execPath,['Tools/Verification/RunNivoriaAtlasNative.cjs','atlas-expanded-native-01']);
 await run('python',['-X','utf8','Tools/Verification/FinalizeNivoriaAtlasExpansion.py']);
 await run(process.execPath,['Tools/Verification/PublishNivoriaAtlasDelivery.cjs']);
 await run(process.execPath,['Tools/Verification/VerifyNivoriaAtlasDelivery.cjs']);
 state.success=true;state.stage='complete';state.finishedUtc=new Date().toISOString();save();
})().catch(error=>{state.error=error.stack;state.finishedUtc=new Date().toISOString();save();console.error(error.stack);process.exitCode=2;});
