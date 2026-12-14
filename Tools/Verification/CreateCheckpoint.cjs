const fs=require('fs'),path=require('path'),crypto=require('crypto');
const root=path.resolve(__dirname,'../..'),name=process.argv[2];
if(!/^[a-zA-Z0-9_-]+$/.test(name||''))throw Error('Supply a new checkpoint name.');
const target=path.join(root,'.phase-backups',name);if(fs.existsSync(target))throw Error('Checkpoint already exists.');
const manifest=[];function visit(relative){const source=path.join(root,relative);for(const e of fs.readdirSync(source,{withFileTypes:true})){const p=relative+'/'+e.name;if(e.isDirectory())visit(p);else if(e.isFile()){const bytes=fs.readFileSync(path.join(root,p)),copy=path.join(target,p);fs.mkdirSync(path.dirname(copy),{recursive:true});fs.writeFileSync(copy,bytes,{flag:'wx'});manifest.push({path:p,bytes:bytes.length,sha256:crypto.createHash('sha256').update(bytes).digest('hex').toUpperCase()});}}}
const folders=process.argv.includes('--source-only')?['Assets','Docs/Checklists','Docs/Phase3','Tools','ProjectSettings','Packages','ArtDirection/candidates/Phase3Weapons_v001']:['Assets/Game','Docs','Tools','ProjectSettings','Packages'];
for(const folder of folders)visit(folder);
if(process.argv.includes('--include-modular-appearance')){
 visit('ArtDirection/candidates/ModularAppearance_v001');
 for(const relative of ['ArtDirection/assets.jsonl','ArtDirection/anchors/Protagonist_v001_pixel_anchor.png']){const bytes=fs.readFileSync(path.join(root,relative)),copy=path.join(target,relative);fs.mkdirSync(path.dirname(copy),{recursive:true});fs.writeFileSync(copy,bytes,{flag:'wx'});manifest.push({path:relative,bytes:bytes.length,sha256:crypto.createHash('sha256').update(bytes).digest('hex').toUpperCase()});}
}
if(process.argv.includes('--include-motion-registration'))for(const relative of ['ART_DIRECTION.md','ArtDirection/candidates/Phase2Motion_v002/motion_frames.json']){
 const bytes=fs.readFileSync(path.join(root,relative)),copy=path.join(target,relative);fs.mkdirSync(path.dirname(copy),{recursive:true});fs.writeFileSync(copy,bytes,{flag:'wx'});manifest.push({path:relative,bytes:bytes.length,sha256:crypto.createHash('sha256').update(bytes).digest('hex').toUpperCase()});
}
fs.writeFileSync(path.join(target,'Manifest.json'),JSON.stringify({utc:new Date().toISOString(),manifest},null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({target,files:manifest.length}));
