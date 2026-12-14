// Launch a real player and retain its native exit status (not PowerShell's wrapper status).
const fs=require('fs'),path=require('path'),cp=require('child_process');
const root=path.resolve(__dirname,'../..'),exe=path.resolve(root,process.argv[2]||''),relative=process.argv[3];
if(!exe.startsWith(root+path.sep)||path.extname(exe)!=='.exe'||!fs.existsSync(exe)||!relative)throw Error('Existing workspace executable and fresh evidence directory required.');
const output=path.resolve(root,relative);if(!output.startsWith(root+path.sep)||fs.existsSync(output))throw Error('Use a fresh workspace evidence directory.');
fs.mkdirSync(output,{recursive:true});const started=new Date().toISOString(),log=path.join(output,'Player.log');
const args=['-screen-fullscreen','0','-screen-width','1280','-screen-height','960','-logFile',log,process.argv.includes('--identity-default-smoke')?'-edrath-default-identity-smoke':'-edrath-verify',output];
if(process.argv.includes('--defer-focus'))args.push('-edrath-defer-focus');
if(process.argv.includes('--verify-accessories'))args.push('-edrath-verify-accessories');
let reopenSource=null;
if(process.argv[4]&&!process.argv[4].startsWith('--')){
 const previous=path.resolve(root,process.argv[4]);
 if(!previous.startsWith(root+path.sep)||!fs.existsSync(path.join(previous,'exit.json')))throw Error('Existing workspace native evidence required.');
 const priorExit=JSON.parse(fs.readFileSync(path.join(previous,'exit.json'))),priorResult=JSON.parse(fs.readFileSync(path.join(previous,'result.json')));
 const passedExecutedScope=priorExit.code===0&&priorResult.success;
 const fullyPassed=passedExecutedScope&&!(priorResult.deferredChecks||[]).length;
 const deferredOnlyFocus=passedExecutedScope&&priorResult.scope==='CoreWithFocusDeferred'&&priorResult.deferredChecks?.length===1&&priorResult.deferredChecks[0]==='NativeWindowFocusJourney';
 const independentFromFocus=process.argv.includes('--reopen-from-incomplete-focus')&&priorExit.code===2&&!priorResult.success&&priorResult.gameErrors===0&&/^System.TimeoutException: Real OS focus loss\/gain cycle did not complete; not approved\./.test(priorResult.error||'')&&priorResult.checks.length>=307&&priorResult.checks.every(c=>c.passed)&&priorResult.checks.some(c=>c.name==='Native performance windows actually sampled')&&priorResult.checks.some(c=>c.name==='Native free orbit restores without duplicate controllers');
 if(!fullyPassed&&!independentFromFocus&&!deferredOnlyFocus)throw Error('A successful previous native run is required, or an explicitly documented OS-focus-only exception.');
 reopenSource={path:previous,primaryFullyPassed:fullyPassed,sourceExit:priorExit.code,sourceChecks:priorResult.checks.length,sourceDeferredChecks:priorResult.deferredChecks||[],scope:fullyPassed?'Independent reopen of completed native verification.':deferredOnlyFocus?'Independent reopen after approved executed core checks; OS focus explicitly deferred by user and remains unapproved.':'Independent persistence test only. Source primary remains incomplete due actual OS focus; this option never approves it.'};
 args.push('-edrath-reopen-profile',path.join(previous,'persistent'));
}
fs.writeFileSync(path.join(output,'launch.json'),JSON.stringify({started,exe,args,runner:__filename,reopenSource},null,2)+'\n');
const stdout=fs.openSync(path.join(output,'stdout.txt'),'wx'),stderr=fs.openSync(path.join(output,'stderr.txt'),'wx');
const child=cp.spawn(exe,args,{cwd:path.dirname(exe),windowsHide:true,stdio:['ignore',stdout,stderr]});
// A focused second game window exercises real Unity OS-focus callbacks. This is
// opt-in via the parent's fresh evidence request; no desktop-input automation.
let focusPeer=null,peerRequested=false;
const peerPoll=setInterval(()=>{
 const request=path.join(output,'focus-peer-request.json');if(peerRequested||!fs.existsSync(request))return;
 try{
  const data=JSON.parse(fs.readFileSync(request,'utf8'));
  if(data.request==='observe-player-launched-peer'){
   peerRequested=true;fs.writeFileSync(path.join(output,'focus-peer-observer.json'),JSON.stringify({utc:new Date().toISOString(),parentPid:child.pid,peerPid:data.pid,method:'Peer launched by the foreground Unity player; its native exit is read through Process.ExitCode.'},null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({event:'REAL_FOCUS_WINDOW_READY',utc:new Date().toISOString(),parentPid:child.pid,peerPid:data.pid,source:'Actual peer launch request from the game'}));return;
  }
  if(data.request!=='launch-same-executable-peer')throw Error('Unknown native focus peer request.');
  peerRequested=true;
  const peerOutput=path.join(output,'focus-peer');fs.mkdirSync(peerOutput,{recursive:false});const peerStarted=new Date().toISOString();
  const peerArgs=['-screen-fullscreen','0','-screen-width','640','-screen-height','480','-logFile',path.join(peerOutput,'Player.log'),'-edrath-focus-peer',peerOutput];
  fs.writeFileSync(path.join(peerOutput,'launch.json'),JSON.stringify({started:peerStarted,exe,args:peerArgs},null,2)+'\n',{flag:'wx'});
  focusPeer=cp.spawn(exe,peerArgs,{cwd:path.dirname(exe),windowsHide:true,stdio:'ignore'});
  focusPeer.on('error',error=>fs.writeFileSync(path.join(peerOutput,'launch-error.json'),JSON.stringify({utc:new Date().toISOString(),message:String(error)},null,2)+'\n',{flag:'wx'}));
  focusPeer.on('exit',(code,signal)=>fs.writeFileSync(path.join(peerOutput,'exit.json'),JSON.stringify({started:peerStarted,ended:new Date().toISOString(),pid:focusPeer.pid,code,signal},null,2)+'\n',{flag:'wx'}));
 }catch(error){if(error instanceof SyntaxError)return;peerRequested=true;fs.writeFileSync(path.join(output,'focus-peer-launch-error.json'),JSON.stringify({utc:new Date().toISOString(),message:String(error)},null,2)+'\n',{flag:'wx'});}
},150);
child.on('error',error=>{fs.writeFileSync(path.join(output,'launch-error.json'),JSON.stringify({utc:new Date().toISOString(),message:String(error)},null,2));process.exitCode=2;});
child.on('exit',(code,signal)=>{clearInterval(peerPoll);fs.closeSync(stdout);fs.closeSync(stderr);const result={started,ended:new Date().toISOString(),pid:child.pid,code,signal};fs.writeFileSync(path.join(output,'exit.json'),JSON.stringify(result,null,2)+'\n');console.log(JSON.stringify(result));process.exitCode=code===0?0:1;});
