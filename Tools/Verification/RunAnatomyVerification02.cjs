'use strict';
const fs=require('fs'),path=require('path'),cp=require('child_process'),crypto=require('crypto');process.chdir(path.resolve(__dirname,'../..'));
const root='Docs/DevelopmentRoadmap/Phase2Review/AnatomyMotion/Evidence',log=root+'/VerificationDriver02.json',runs='Docs/Verification/Phase2Billboard/runs/',sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
if(fs.existsSync(log))throw Error('Fresh execution only. Resume actual stages explicitly, never overwrite results.');
const trace={started:new Date().toISOString(),state:'starting',steps:[]};const save=()=>fs.writeFileSync(log,JSON.stringify(trace,null,2)+'\n');const delay=ms=>new Promise(r=>setTimeout(r,ms));
async function request(inbox,command,runId,output,expected){
 if(fs.existsSync(inbox)||fs.existsSync(output))throw Error('Fresh idle request required '+runId);
 const row={command,runId,requested:new Date().toISOString(),output};trace.steps.push(row);trace.state=command;save();fs.writeFileSync(inbox,JSON.stringify({command,runId})+'\n',{flag:'wx'});
 const deadline=Date.now()+45*60*1000;while(!fs.existsSync(output)){if(Date.now()>deadline)throw Error('Timed out '+runId);await delay(1000);}
 const result=JSON.parse(fs.readFileSync(output));row.completed=new Date().toISOString();row.result=result;save();console.log(JSON.stringify({runId,success:result.success,passed:result.passed,failed:result.failed,output}));
 if(!result.success||result.failed||result.skipped||result.inconclusive||expected!==undefined&&result.passed!==expected)throw Error('Executed stage failed/incomplete '+runId);return result;
}
function backup(name){cp.execFileSync(process.execPath,['Tools/Verification/BackupFiles.cjs',name,'ProjectSettings/ProjectSettings.asset','ProjectSettings/UnityConnectSettings.asset'],{stdio:'inherit'});}
function snapshot(file){let files=[];function walk(p){for(const e of fs.readdirSync(p,{withFileTypes:true})){const q=p+'/'+e.name;if(e.isDirectory())walk(q);else if(!q.includes('/Editor/'))files.push({path:q,bytes:fs.statSync(q).size,sha256:sha(q)});}}['Assets','Packages','ProjectSettings'].forEach(walk);const data={utc:new Date().toISOString(),scope:'Assets excluding Editor folders; Packages; ProjectSettings',files};fs.writeFileSync(file,JSON.stringify(data,null,2)+'\n',{flag:'wx'});return data;}
async function main(){
 await request('Temp/EdrathBillboardRequest.json','modular-ui-tests','anatomy-preview-play-20261108-02',runs+'anatomy-preview-play-20261108-02.json',4);
 await request('Temp/EdrathBillboardRequest.json','play-tests','anatomy-full-play-20261108-02',runs+'anatomy-full-play-20261108-02.json',120);
 for(let n=1;n<=30;n++){const id='anatomy-prebuild-status-20261108-'+String(n).padStart(2,'0'),r=await request('Temp/EdrathBillboardRequest.json','status',id,runs+id+'.json');if(!r.playing&&!r.compiling&&r.message==='Idle')break;if(n===30)throw Error('Editor not idle');await delay(1000);}
 const deadline=Date.now()+120000;while(fs.readdirSync('Assets').some(p=>/^InitTestScene.*\.unity(?:\.meta)?$/.test(p))){if(Date.now()>deadline)throw Error('Test Framework cleanup pending');await delay(250);}
 backup('AnatomyGeneratedSettingsPrebuild_20261108_01');
 await request('Temp/EdrathWeaponsRequest.json','restore-grips-build-preload','anatomy-prebuild-preload-20261108-01','Docs/Verification/Phase3/runs/anatomy-prebuild-preload-20261108-01.json');
 if(sha('.phase-backups/AnatomyMotionBefore_20261108_01/ProjectSettings/ProjectSettings.asset')!==sha('.phase-backups/R1Before_20261108_01/ProjectSettings/ProjectSettings.asset'))throw Error('R1 narrow settings restoration no longer matches this baseline');
 await request('Temp/EdrathWindowsBuildRequest.json','restore-r1-build-settings','anatomy-prebuild-settings-20261108-01','Docs/Verification/WindowsBuilds/anatomy-prebuild-settings-20261108-01.json');
 const source=snapshot(root+'/BuildSourceSnapshot.json'),id='anatomy-motion-win64-20261108-01';
 await request('Temp/EdrathWindowsBuildRequest.json','build-windows',id,'Docs/Verification/WindowsBuilds/'+id+'.json');
 backup('AnatomyGeneratedSettingsPostbuild_20261108_01');
 await request('Temp/EdrathWeaponsRequest.json','restore-grips-build-preload','anatomy-postbuild-preload-20261108-01','Docs/Verification/Phase3/runs/anatomy-postbuild-preload-20261108-01.json');
 const changed=source.files.filter(f=>!fs.existsSync(f.path)||sha(f.path)!==f.sha256);if(changed.length)throw Error('Postbuild source mismatch: '+changed.map(f=>f.path).join(', '));
 trace.state='launching real Windows player';save();const playerOut=root+'/WindowsPlayer';
 const child=cp.spawn(process.execPath,['Tools/Verification/RunWindowsPlayer.cjs','Builds/Windows/'+id+'/Edrath.exe',playerOut,'--defer-focus','--verify-accessories'],{stdio:'inherit',windowsHide:true});
 const code=await new Promise((resolve,reject)=>{child.on('error',reject);child.on('close',resolve);});if(code!==0)throw Error('Native driver returned '+code);
 const result=JSON.parse(fs.readFileSync(playerOut+'/result.json')),exit=JSON.parse(fs.readFileSync(playerOut+'/exit.json'));trace.native={result,exit};save();if(!result.success||result.gameErrors||exit.exitCode!==0&&exit.code!==0)throw Error('Native execution failed or exit evidence incomplete.');
 trace.state='executed tests, build and native player; visual review and final documentation still required';trace.completed=new Date().toISOString();save();
}
main().catch(e=>{trace.state='stopped on error';trace.error=String(e);save();console.error(e);process.exitCode=1;});
