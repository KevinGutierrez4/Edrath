// Metadata RPC only. Does not start a model turn, connect an account, or write Codex configuration.
const fs=require('fs'),path=require('path'),cp=require('child_process');
const output=process.argv[2];if(!output||fs.existsSync(output))throw Error('Fresh discovery output required.');
const executable='C:/Users/Kevin/.vscode/extensions/openai.chatgpt-26.51021.22027-win32-x64/bin/windows-x86_64/codex.exe';
const started=new Date().toISOString(),messages=[],errors=[];let buffer='',completed=false;
const child=cp.spawn(executable,['--no-daemon','app-server','--stdio','-c','analytics.enabled=false'],{cwd:process.cwd(),windowsHide:true,stdio:['pipe','pipe','pipe']});
const send=value=>child.stdin.write(JSON.stringify(value)+'\n');
const timer=setTimeout(()=>finish('Metadata probe timed out; no model turn was sent.'),25000);
function finish(error){if(completed)return;completed=true;clearTimeout(timer);child.stdin.end();
 const response=messages.find(m=>m.id===2),data=response?.result?.data||[];
 const result={utc:new Date().toISOString(),started,executable,pid:child.pid,scope:'initialize + skills/list only; no thread/start or turn/start, no account connection or persistent configuration change.',messages,errors,error,success:!error&&!!response?.result,data};
 fs.mkdirSync(path.dirname(output),{recursive:true});fs.writeFileSync(output,JSON.stringify(result,null,2)+'\n',{flag:'wx'});
 console.log(JSON.stringify({success:result.success,error,entries:data.length,skills:data.flatMap(e=>e.skills||[]).length,skillErrors:data.flatMap(e=>e.errors||[])}));
 setTimeout(()=>{if(child.exitCode===null)child.kill();},1000);if(!result.success)process.exitCode=1;
}
child.on('error',e=>finish(String(e)));
child.stderr.on('data',bytes=>{const text=bytes.toString('utf8').replace(/(Bearer\s+|api[_-]?key[=:]\s*)\S+/gi,'$1[redacted]');errors.push(text.slice(0,2500));});
child.stdout.on('data',bytes=>{buffer+=bytes.toString('utf8');let newline;while((newline=buffer.indexOf('\n'))>=0){const line=buffer.slice(0,newline);buffer=buffer.slice(newline+1);let message;try{message=JSON.parse(line);}catch{continue;}
 if(message.id===1||message.id===2)messages.push(message);
 if(message.id===1){if(message.error){finish(JSON.stringify(message.error));return;}send({method:'initialized'});send({id:2,method:'skills/list',params:{cwds:[process.cwd()],forceReload:true}});}
 if(message.id===2){finish(message.error?JSON.stringify(message.error):null);return;}
}});
child.on('exit',(code,signal)=>{if(!completed)finish('App server exited before skills/list: '+code+' '+signal);});
send({id:1,method:'initialize',params:{clientInfo:{name:'edrath_tooling_audit',version:'1'},capabilities:{experimentalApi:true,explicitGatewayOauth:true}}});
