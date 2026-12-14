const fs=require('fs'),path=require('path'),crypto=require('crypto');
const sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex').toUpperCase();
const mode=process.argv[2],out=process.argv[3],snapshot=process.argv[4];if(!out||fs.existsSync(out))throw Error('Fresh evidence path required.');
const files=[];function visit(p){for(const e of fs.readdirSync(p,{withFileTypes:true})){const f=p+'/'+e.name;if(e.isDirectory()){if(!f.endsWith('/Editor'))visit(f);}else files.push({path:f,sha256:sha(f)});}}
let result;
if(mode==='snapshot'){for(const folder of ['Assets','Packages','ProjectSettings'])visit(folder);result={utc:new Date().toISOString(),files};}
else if(mode==='verify'){const original=JSON.parse(fs.readFileSync(snapshot)),changed=original.files.filter(e=>!fs.existsSync(e.path)||sha(e.path)!==e.sha256);result={utc:new Date().toISOString(),snapshot,files:original.files.length,changed,success:!changed.length};}
else throw Error('snapshot or verify required.');
fs.mkdirSync(path.dirname(out),{recursive:true});fs.writeFileSync(out,JSON.stringify(result,null,2)+'\n');console.log(JSON.stringify({...result,files:Array.isArray(result.files)?result.files.length:result.files}));if(result.success===false)process.exitCode=1;
