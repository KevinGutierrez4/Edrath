// Verified append-only file backup inside this workspace. No deletes or overwrites.
const fs=require('fs'),path=require('path'),crypto=require('crypto');
const [name,...files]=process.argv.slice(2),root=path.resolve(__dirname,'../..');if(!/^[A-Za-z0-9_-]+$/.test(name||'')||!files.length)throw Error('Fresh backup name and explicit project files required.');
const base=path.join(root,'.phase-backups',name);if(fs.existsSync(base))throw Error('Backup already exists.');
const entries=files.map(file=>{
 const source=fs.realpathSync(path.resolve(root,file));if(!source.startsWith(root+path.sep)||!fs.statSync(source).isFile())throw Error('File outside workspace or not a file: '+file);
 return{path:path.relative(root,source).replaceAll('\\','/'),source};
});
for(const e of entries){const bytes=fs.readFileSync(e.source),target=path.join(base,e.path);fs.mkdirSync(path.dirname(target),{recursive:true});fs.writeFileSync(target,bytes,{flag:'wx'});const copy=fs.readFileSync(target);if(!copy.equals(bytes))throw Error('Backup verification failed: '+e.path);e.bytes=bytes.length;e.sha256=crypto.createHash('sha256').update(bytes).digest('hex');e.backup=path.relative(root,target).replaceAll('\\','/');delete e.source;}
fs.writeFileSync(path.join(base,'Manifest.json'),JSON.stringify({utc:new Date().toISOString(),verified:true,entries},null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({backup:path.relative(root,base).replaceAll('\\','/'),verified:entries.length}));
