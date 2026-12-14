'use strict';
const fs=require('fs'),path=require('path'),cp=require('child_process');
const root=path.resolve(__dirname,'../..'),platform=process.argv[2],id=process.argv[3];
if(!['EditMode','PlayMode'].includes(platform)||!/^[a-z0-9-]+$/.test(id||''))throw Error('EditMode/PlayMode and a fresh run ID required');
const dir=path.join(root,'Docs/Phase4/Evidence/AdvancedAI'),out=path.join(dir,id+'.xml'),log=path.join(root,'Logs',id+'.log');
fs.mkdirSync(dir,{recursive:true});if(fs.existsSync(out)||fs.existsSync(log))throw Error('Keep previous results; choose a new run ID');
let filter=platform==='EditMode'?'Edrath.Enemies.Tests.EnemyContractTests;Edrath.Enemies.Tests.EnemyAiConfigurationTests':
'Edrath.Enemies.Tests.EnemyAiJourneyTests;Edrath.Enemies.Tests.EnemyJourneyTests;Edrath.Tests.WeaponCollisionJourneyTests;Edrath.Tests.WeaponInputJourneyTests;Edrath.Tests.PhaseOneJourneyTests';
if(process.argv[4]){if(!/^[A-Za-z0-9_.;]+$/.test(process.argv[4]))throw Error('Validated test filter required');filter=process.argv[4];}
const args=['-projectPath',root,'-runTests','-testPlatform',platform,'-testFilter',filter,'-testResults',out,'-logFile',log];
if(platform==='EditMode')args.unshift('-batchmode','-nographics');
const started=new Date().toISOString();
fs.writeFileSync(path.join(dir,id+'-launch.json'),JSON.stringify({started,platform,args},null,2)+'\n',{flag:'wx'});
const child=cp.spawn('C:/Program Files/Unity/Hub/Editor/6000.5.5f1/Editor/Unity.exe',args,{cwd:root,windowsHide:true,stdio:'ignore'});
child.on('error',e=>{console.error(String(e));process.exitCode=3});
child.on('exit',(code,signal)=>{const result={started,ended:new Date().toISOString(),pid:child.pid,code,signal,results:fs.existsSync(out)};
fs.writeFileSync(path.join(dir,id+'-exit.json'),JSON.stringify(result,null,2)+'\n',{flag:'wx'});console.log(JSON.stringify(result));process.exitCode=code===0&&result.results?0:1;});
