const fs=require('fs'),path=require('path'),crypto=require('crypto');
const root=path.resolve(__dirname,'../..'),checkpoint=process.argv[2],out=process.argv[3];
if(!checkpoint||!out)throw Error('checkpoint and fresh output path required');
const manifest=JSON.parse(fs.readFileSync(path.join(root,checkpoint,'Manifest.json'),'utf8').replace(/^\uFEFF/,''));
const entries=Array.isArray(manifest)?manifest:manifest.manifest,sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex').toUpperCase();
const changed=[],missing=[],backupFailures=[];
for(const e of entries){const relative=e.path.replaceAll('\\','/'),live=path.join(root,relative),copy=path.join(root,checkpoint,relative);if(!fs.existsSync(copy)||sha(copy)!==e.sha256.toUpperCase())backupFailures.push(relative);if(!fs.existsSync(live))missing.push(relative);else if(sha(live)!==e.sha256.toUpperCase())changed.push({path:relative,expected:e.sha256,current:sha(live)});}
const result={utc:new Date().toISOString(),checkpoint,files:entries.length,changed,missing,backupFailures,success:!changed.length&&!missing.length&&!backupFailures.length};
const target=path.resolve(root,out);if(!target.startsWith(root+path.sep)||fs.existsSync(target))throw Error('Use a fresh workspace output path');fs.mkdirSync(path.dirname(target),{recursive:true});fs.writeFileSync(target,JSON.stringify(result,null,2)+'\n');console.log(JSON.stringify(result));
