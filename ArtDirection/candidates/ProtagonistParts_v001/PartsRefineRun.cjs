const fs=require('fs'),path=require('path'),{spawn,execFileSync}=require('child_process');
const root=process.cwd(),base='.phase-evidence/ModularWardrobe_20261210',[mode,id]=process.argv.slice(2);
if(!['prepare','play','edit'].includes(mode)||!/^art-[\w-]+$/.test(id||''))throw Error('Explicit new lab job');
const dir=path.resolve(base+'/Runs/'+id);if(fs.existsSync(dir))throw Error('Preserve prior run');fs.mkdirSync(dir,{recursive:true});
async function run(){let waiting=0;while(true){const p=execFileSync('powershell.exe',['-NoProfile','-Command',"Get-CimInstance Win32_Process -Filter \"Name='Unity.exe'\" | Where-Object {$_.CommandLine -match 'EDRARH' -and $_.CommandLine -notmatch 'AssetImportWorker'} | ForEach-Object {$_.ProcessId}"],{windowsHide:true,encoding:'utf8'}).trim();if(!p)break;if(waiting++%10===0)console.log('Waiting for existing Unity process '+p.replace(/\s+/g,','));await new Promise(r=>setTimeout(r,3000));}
const before=fs.readdirSync('ProjectSettings').filter(n=>fs.statSync('ProjectSettings/'+n).isFile()).map(n=>({path:'ProjectSettings/'+n,data:fs.readFileSync('ProjectSettings/'+n)}));
for(const f of before){const out=path.join(dir,'Before',f.path);fs.mkdirSync(path.dirname(out),{recursive:true});fs.writeFileSync(out,f.data);}
const args=['-batchmode','-force-d3d11','-projectPath',root,'-logFile',path.join(dir,'Editor.log')];
if(mode==='prepare')args.push('-executeMethod','Edrath.Editor.ProtagonistPuppetPartsRefine.Run');else args.push('-runTests','-testPlatform',mode==='edit'?'EditMode':'PlayMode','-testFilter',process.argv[4]||(mode==='edit'?'Edrath.Tests.EnemyAttackArtContracts':'Edrath.Veldrath.Tests.RepertoireCombatJourney.EveryEnemyAttackArtReview'),'-testResults',path.join(dir,'Results.xml'));
const started=new Date().toISOString(),env={...process.env,EDRATH_ATTACK_ART_ROOT:path.join(dir,'Review'),EDRATH_ABILITY_REVIEW_ROOT:path.join(dir,'Aux'),EDRATH_ATTACK_ART_DISABLE:process.env.EDRATH_ATTACK_ART_DISABLE||''};
const child=spawn('C:/Program Files/Unity/Hub/Editor/6000.5.5f1/Editor/Unity.exe',args,{cwd:root,windowsHide:true,env,stdio:'ignore'});
fs.writeFileSync(path.join(dir,'Launch.json'),JSON.stringify({started,pid:child.pid,args,mode},null,2));console.log(JSON.stringify({id,pid:child.pid}));const timer=setTimeout(()=>child.kill(),900000);
child.on('exit',code=>{clearTimeout(timer);const incidental=[],unexpected=[];for(const f of before){const now=fs.readFileSync(f.path);if(now.equals(f.data))continue;const old=f.data.toString(),m=old.match(/  runInBackground: [01]/),fixed=m?now.toString().replace(/  runInBackground: [01]/,m[0]):now.toString();if(fixed===old){fs.mkdirSync(path.join(dir,'Incidental'),{recursive:true});fs.writeFileSync(path.join(dir,'Incidental',path.basename(f.path)),now);fs.writeFileSync(f.path,f.data);incidental.push(f.path);}else unexpected.push(f.path);}
 const output=mode==='prepare'?path.join(dir,'Review','Prepared.json'):path.join(dir,'Results.xml');let fresh=false,passed=false,summary=null;if(fs.existsSync(output)){fresh=fs.statSync(output).mtimeMs>=Date.parse(started);if(mode==='prepare')passed=JSON.parse(fs.readFileSync(output)).success;else{const m=fs.readFileSync(output,'utf8').match(/<test-run\s+([^>]+)>/);if(m){summary=Object.fromEntries([...m[1].matchAll(/([\w-]+)="([^"]*)"/g)].map(r=>[r[1],r[2]]));passed=summary.result==='Passed'&&+summary.passed>0&&+summary.failed===0;}}}
 const result={success:code===0&&fresh&&passed&&!unexpected.length,code,fresh,summary,incidental,unexpected,started,finished:new Date().toISOString()};fs.writeFileSync(path.join(dir,'Result.json'),JSON.stringify(result,null,2));console.log(JSON.stringify(result));process.exitCode=result.success?0:2;
});
}run().catch(error=>{console.error(error);process.exitCode=2;});


