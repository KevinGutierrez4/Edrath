const fs=require('node:fs'),path=require('node:path'),{spawn}=require('node:child_process');
const root=path.resolve(__dirname,'../..'),doc=path.join(root,'Docs/Phase9/FirstLamentEntranceImplementation_20261129_02');
const [build,id,resume]=process.argv.slice(2);if(!/^edrath-f9-cumulative-\d{8}-\d{2}$/.test(build||'')||!/^[A-Za-z0-9_-]+$/.test(id||''))throw Error('Explicit build and fresh id required');
const folder=path.join(doc,'Processes','player-'+id),evidence=path.join(doc,'Players',id);if(fs.existsSync(folder)||fs.existsSync(evidence))throw Error('Preserve old evidence');fs.mkdirSync(folder,{recursive:true});
const exe=path.join(root,'Builds/Windows',build,'Edrath.exe');if(!fs.existsSync(exe))throw Error('Built native executable required');
const graphics=process.env?.EDRATH_VERIFY_GRAPHICS_API||'d3d11';if(!['d3d11','d3d12'].includes(graphics))throw Error('Explicit supported graphics API required');
const args=['-screen-width','1280','-screen-height','720','-screen-fullscreen','0','-force-'+graphics,'-logFile',path.join(folder,'Player.log')];
if(resume)args.push('-edrath-regional-implementation-resume',evidence,'-edrath-campaign-root',path.resolve(root,resume));
else args.push('-edrath-studio-map-verify',evidence,'-edrath-first-lament-verify','-edrath-scale-verify','-edrath-npc-neck-verify');
// Initialize the normal visible player from its first frame. Starting hidden can omit native
// presentation timing even if the window is shown later. Never hide/suppress engine errors.
const startedUtc=new Date().toISOString(),child=spawn(exe,args,{cwd:root,windowsHide:false,stdio:'ignore'});fs.writeFileSync(path.join(folder,'Launch.json'),JSON.stringify({build,id,startedUtc,pid:child.pid,args,windowsHide:false},null,2));console.log(JSON.stringify({build,id,pid:child.pid,evidence}));
// Observe stable visibility. Already visible windows receive no ShowWindow call or focus change.
const reveal=spawn(path.join(root,'.phase-tools/blender-4.5.15-windows-x64/4.5/python/bin/python.exe'),[path.join(root,'Tools/FirstLamentArchitecture/ShowPlayerWithoutFocus.py'),String(child.pid),exe,path.join(folder,'WindowReveal.json')],{cwd:root,windowsHide:true,stdio:'ignore'});
reveal.on('error',e=>console.error('Window reveal helper: '+e.message));
const timer=setTimeout(()=>{fs.writeFileSync(path.join(folder,'Timeout.json'),JSON.stringify({utc:new Date().toISOString(),seconds:900}));child.kill();},900000);
child.on('error',e=>fs.writeFileSync(path.join(folder,'SpawnError.json'),JSON.stringify({message:e.message})));
child.on('exit',(code,signal)=>{
 clearTimeout(timer);const file=path.join(evidence,'result.json');let result=null,resultReadError=null;
 if(fs.existsSync(file)){try{result=JSON.parse(fs.readFileSync(file,'utf8'));}catch(e){resultReadError=e.message;}}
 let windowReveal=null;try{windowReveal=JSON.parse(fs.readFileSync(path.join(folder,'WindowReveal.json'),'utf8'));}catch(e){resultReadError=resultReadError||('Window reveal: '+e.message);}
 const fresh=!!result&&fs.statSync(file).mtimeMs>=Date.parse(startedUtc),success=code===0&&fresh&&result.completed===true&&result.failed===0&&result.runtimeErrors===0&&result.passed>0&&windowReveal?.shown===true;
 const receipt={id,build,startedUtc,finishedUtc:new Date().toISOString(),nativeExitCode:code,signal,fresh,success,resultReadError,windowReveal,passed:result?.passed,failed:result?.failed,runtimeErrors:result?.runtimeErrors,error:result?.error};
 // Keep the native verdict in the caller output even when a full disk prevents the receipt write.
 console.log(JSON.stringify(receipt));process.exitCode=success?0:2;
 try{fs.writeFileSync(path.join(folder,'NativeResult.json'),JSON.stringify(receipt,null,2));}catch(e){console.error('Native receipt write failed: '+e.message);process.exitCode=2;}
});
