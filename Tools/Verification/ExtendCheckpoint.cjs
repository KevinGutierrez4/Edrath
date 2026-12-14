// Add explicit evidence/source trees to a fresh existing checkpoint, without replacing any copy.
const fs=require('fs'),path=require('path'),crypto=require('crypto');const [name,...inputs]=process.argv.slice(2),root=path.resolve(__dirname,'../..');
if(!/^[A-Za-z0-9_-]+$/.test(name||'')||!inputs.length)throw Error('Checkpoint name and explicit project trees required.');
const base=path.join(root,'.phase-backups',name);if(!fs.existsSync(path.join(base,'Manifest.json'))||fs.existsSync(path.join(base,'AdditionalManifest.json')))throw Error('Existing main manifest and fresh extension required.');
const manifest=[];let totalBytes=0;const sha=b=>crypto.createHash('sha256').update(b).digest('hex').toUpperCase();
function copy(p){
 const source=fs.realpathSync(path.resolve(root,p));if(!source.startsWith(root+path.sep)||source.startsWith(path.join(root,'.phase-backups')+path.sep))throw Error('Source must be a project tree outside backups.');
 const rel=path.relative(root,source).replaceAll('\\','/'),stat=fs.statSync(source);
 if(stat.isDirectory()){for(const e of fs.readdirSync(source,{withFileTypes:true})){if(e.isSymbolicLink())throw Error('Explicit symlink policy required: '+rel+'/'+e.name);copy(rel+'/'+e.name);}return;}
 if(!stat.isFile())throw Error('Not a regular file '+rel);const bytes=fs.readFileSync(source),target=path.join(base,rel);
 if(fs.existsSync(target)){if(!bytes.equals(fs.readFileSync(target)))throw Error('Existing backup differs; never overwrite '+rel);return;}
 fs.mkdirSync(path.dirname(target),{recursive:true});fs.writeFileSync(target,bytes,{flag:'wx'});if(!bytes.equals(fs.readFileSync(target)))throw Error('Copy verification failed '+rel);totalBytes+=bytes.length;manifest.push({path:rel,bytes:bytes.length,sha256:sha(bytes)});
}
for(const p of inputs)copy(p);fs.writeFileSync(path.join(base,'AdditionalManifest.json'),JSON.stringify({utc:new Date().toISOString(),verified:true,inputs,totalBytes,manifest},null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({checkpoint:name,additionalFiles:manifest.length,totalBytes,verified:true}));
