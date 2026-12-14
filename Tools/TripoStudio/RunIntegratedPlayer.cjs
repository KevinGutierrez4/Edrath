// Runs the real cumulative Windows player, records the native child exit and fresh game evidence.
const fs=require('node:fs'),path=require('node:path'),{spawn}=require('node:child_process');
const root=path.resolve(__dirname,'../..'),doc=path.join(root,'Docs/Phase9/TripoMapIntegration_20261125_01');
const [build,id,resumeRoot]=process.argv.slice(2);
if(!/^edrath-f9-cumulative-\d{8}-\d{2}$/.test(build||'')||!/^[A-Za-z0-9_-]+$/.test(id||''))throw Error('Explicit build and fresh evidence id required');
const processFolder=path.join(doc,'Processes','player-'+id),evidence=path.join(doc,'Players',id);
if(fs.existsSync(processFolder)||fs.existsSync(evidence))throw Error('Preserve prior evidence');fs.mkdirSync(processFolder,{recursive:true});fs.mkdirSync(path.dirname(evidence),{recursive:true});
const exe=path.join(root,'Builds/Windows',build,'Edrath.exe');if(!fs.existsSync(exe))throw Error('Real built executable required');
const args=['-screen-width','1280','-screen-height','720','-screen-fullscreen','0','-force-d3d11','-logFile',path.join(processFolder,'Player.log')];
if(resumeRoot)args.push('-edrath-regional-implementation-resume',evidence,'-edrath-campaign-root',path.resolve(root,resumeRoot));
else args.push('-edrath-studio-map-verify',evidence);
if(process.env.EDRATH_VERIFY_SCALE==='1'&&!resumeRoot)args.push('-edrath-scale-verify');
if(process.env.EDRATH_VERIFY_POLISH==='1'&&!resumeRoot)args.push('-edrath-polish-verify');
if(process.env.EDRATH_VERIFY_NPC_NECK==='1'&&!resumeRoot)args.push('-edrath-npc-neck-verify');
// This is the GUI game under visual review, not a background console helper.
// Hiding its native window can leave ScreenCapture's presented backbuffer black.
const startedUtc=new Date().toISOString(),child=spawn(exe,args,{cwd:root,windowsHide:false,stdio:'ignore'});
fs.writeFileSync(path.join(processFolder,'launch.json'),JSON.stringify({build,id,startedUtc,pid:child.pid,exe,args},null,2));console.log(JSON.stringify({build,id,pid:child.pid,evidence}));
const timeout=setTimeout(()=>{fs.writeFileSync(path.join(processFolder,'timeout.json'),JSON.stringify({utc:new Date().toISOString(),limitSeconds:600}));child.kill();},600000);
child.on('error',e=>{clearTimeout(timeout);console.error(e.message);process.exitCode=3;});
child.on('exit',(code,signal)=>{
 clearTimeout(timeout);let result=null,p=path.join(evidence,'result.json');if(fs.existsSync(p))result=JSON.parse(fs.readFileSync(p,'utf8'));
 const fresh=!!result&&fs.statSync(p).mtimeMs>=Date.parse(startedUtc),success=code===0&&fresh&&result.completed&&result.failed===0&&result.runtimeErrors===0&&result.passed>0;
 const receipt={build,id,startedUtc,finishedUtc:new Date().toISOString(),nativeExitCode:code,signal,freshResult:fresh,success,passed:result?.passed,failed:result?.failed,runtimeErrors:result?.runtimeErrors,error:result?.error};
 fs.writeFileSync(path.join(processFolder,'native-result.json'),JSON.stringify(receipt,null,2));console.log(JSON.stringify(receipt));process.exitCode=success?0:2;
});
