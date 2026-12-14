'use strict';
const fs=require('node:fs'),path=require('node:path');
const {decode,pixel,hash}=require('./BuildPixelMotionAssets.cjs');
const root=path.resolve(__dirname,'../..');
const read=p=>JSON.parse(fs.readFileSync(path.join(root,p),'utf8'));
const backup='.art-backups/Phase2Motion_20261030T214040',manifest=read(backup+'/Manifest.json');
const metadata=read('ArtDirection/candidates/Phase2Motion_v002/motion_frames.json');
const palette=new Set([...fs.readFileSync(path.join(root,'ART_DIRECTION.md'),'utf8').matchAll(/#([0-9A-Fa-f]{6})/g)].map(m=>m[1].toLowerCase()));
const failures=[],checks=[];
function assert(condition,message){checks.push({message,passed:!!condition});if(!condition)failures.push(message);}
assert(palette.size===32,'Approved palette remains 32 colours');
assert(metadata.frames.length===192&&metadata.clips.length===24,'192 frames and 24 directional clips');
for(const source of metadata.sourceSprites)assert(hash(path.join(root,source.path))===source.sha256,'v001 source unchanged: '+source.name);
let opaque=0,headPixels=0;
for(const frame of metadata.frames){
 const p=path.join(root,frame.path),image=decode(p),source=decode(path.join(root,metadata.sourceSprites[frame.direction].path));
 assert(hash(p)===frame.sha256,'Recorded frame hash: '+path.basename(p));
 let soft=0,outside=0,crop=0;
 for(let y=0;y<image.h;y++)for(let x=0;x<image.w;x++){const c=image.rgba.subarray(((image.h-1-y)*image.w+x)*4,((image.h-1-y)*image.w+x)*4+4);if(c[3]!==0&&c[3]!==255)soft++;if(!c[3])continue;opaque++;if(!palette.has(c.subarray(0,3).toString('hex')))outside++;if(x<2||x>157||y<2||y>157)crop++;}
 assert(image.w===160&&image.h===160&&!soft&&!outside&&!crop,'Canvas / binary alpha / palette / margins: '+path.basename(p));
 let different=0;
 for(let y=92;y<128;y++)for(let x=0;x<96;x++){const original=pixel(source,x,y);if(!original)continue;headPixels++;const actual=pixel(image,x+frame.headShiftX,y+frame.headShiftY);if(!actual||!actual.equals(original))different++;}
 assert(!different,'Exact approved head pixels: '+path.basename(p));
}
const allowed=new Set(['ART_DIRECTION.md','ArtDirection/manifest.md','Assets/Game/Scripts/Runtime/Input/AimProjector.cs','Docs/Checklists/Checklist_Maestro_v3.md']);
const changed=[],unexpected=[],missing=[];
for(const [p,sha]of Object.entries(manifest.baseline)){const file=path.join(root,p);if(!fs.existsSync(file)){missing.push(p);continue;}if(hash(file)!==sha){changed.push(p);if(!allowed.has(p))unexpected.push(p);}}
assert(!missing.length,'No pre-existing files removed');assert(!unexpected.length,'Only explicitly scoped existing files changed');
for(const entry of manifest.entries)assert(hash(path.join(root,backup,'Files',entry.path))===entry.sha256,'Backup copy intact: '+entry.path);
for(const [p,sha]of Object.entries(manifest.external))assert(hash(p)===sha,'External reference unchanged: '+p);
const result={utc:new Date().toISOString(),success:!failures.length,frameCount:192,clipCount:24,opaquePixelSamples:opaque,approvedHeadPixelSamples:headPixels,
 baselineCount:Object.keys(manifest.baseline).length,backupCount:manifest.entries.length,externalCount:Object.keys(manifest.external).length,
 changed,unexpected,missing,failures,checks,
 generatedIdeProjectChanges:manifest.entries.filter(e=>e.path.endsWith('.csproj')&&fs.existsSync(path.join(root,e.path))&&hash(path.join(root,e.path))!==e.sha256).map(e=>e.path)};
const evidence=path.join(root,'Docs/Verification/Phase2PixelMotion');fs.mkdirSync(evidence,{recursive:true});fs.writeFileSync(path.join(evidence,'Integrity.json'),JSON.stringify(result,null,2)+'\n');
const files=[];
function walk(folder){for(const e of fs.readdirSync(path.join(root,folder),{withFileTypes:true})){const p=folder+'/'+e.name;if(e.isDirectory())walk(p);else if(!Object.hasOwn(manifest.baseline,p))files.push({path:p,bytes:fs.statSync(path.join(root,p)).size,sha256:hash(path.join(root,p))});}}
for(const folder of ['Assets','Docs','Tools','ArtDirection'])walk(folder);
const inventory={utc:result.utc,added:files.filter(e=>!['Docs/Verification/Phase2PixelMotion/Files.json','Docs/Verification/Phase2PixelMotion/Integrity.json'].includes(e.path)),modified:changed.map(p=>({path:p,sha256:hash(path.join(root,p))})),generatedIdeProjectChanges:result.generatedIdeProjectChanges,
 note:'Verification inventories do not self-hash. New regression screenshots in earlier verification folders were produced by the full existing test suite. Backups have a separate immutable stage manifest.'};
fs.writeFileSync(path.join(evidence,'Files.json'),JSON.stringify(inventory,null,2)+'\n');
console.log(JSON.stringify({...result,checks:undefined,addedFileCount:inventory.added.length},null,2));process.exitCode=result.success?0:2;
