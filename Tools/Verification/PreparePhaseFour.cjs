'use strict';
const fs=require('fs'),path=require('path'),crypto=require('crypto');
const root=fs.realpathSync('.'),backup='.phase-backups/Phase4Before_20261109_01',docs='Docs/Phase4';
if(root.toLowerCase()!=='c:\\users\\kevin\\edrarh')throw Error('Unexpected workspace');if(fs.existsSync(backup))throw Error('Keep prior checkpoint; inspect rather than repeat');
const walk=d=>fs.readdirSync(d,{withFileTypes:true}).flatMap(e=>e.isSymbolicLink()?[]:e.isDirectory()?walk(d+'/'+e.name):[d+'/'+e.name]);
const targets=['Assets','Packages','ProjectSettings','Tools'].flatMap(walk).concat(walk('Docs').filter(p=>/\.(md|json|jsonl|html|txt)$/.test(p)&&!p.includes('/WindowsPlayer/')&&!p.includes('/captures-')&&!p.includes('/runs/')),['AGENTS.md','ART_DIRECTION.md','ArtDirection/assets.jsonl']);
const hash=b=>crypto.createHash('sha256').update(b).digest('hex'),rows=[];
for(const p of [...new Set(targets)].sort()){
 const destination=path.resolve(backup,p);if(!destination.startsWith(root+path.sep))throw Error('Unsafe backup destination');
 const bytes=fs.readFileSync(p);fs.mkdirSync(path.dirname(destination),{recursive:true});fs.writeFileSync(destination,bytes,{flag:'wx'});
 if(!fs.readFileSync(destination).equals(bytes))throw Error('Backup copy differs: '+p);rows.push({path:p,sha256:hash(bytes),bytes:bytes.length});
}
fs.writeFileSync(backup+'/Manifest.json',JSON.stringify({utc:new Date().toISOString(),scope:'Phase4 source baseline, existing pending Phase2 work protected. No build binaries/screenshots copied unless in Assets; existing archives retained.',files:rows},null,2)+'\n',{flag:'wx'});
fs.mkdirSync(docs+'/Evidence',{recursive:true});fs.writeFileSync(docs+'/Evidence/Baseline.json',JSON.stringify({utc:new Date().toISOString(),backup,files:rows},null,2)+'\n',{flag:'wx'});
fs.copyFileSync('C:/Users/Kevin/.codex/attachments/f04bc087-beed-4c16-ab4d-b3902e99efe7/Pasted text.txt',docs+'/SourceInstruction.original.txt',fs.constants.COPYFILE_EXCL);
console.log(JSON.stringify({backup,verifiedCopies:rows.length,bytes:rows.reduce((n,r)=>n+r.bytes,0)}));
