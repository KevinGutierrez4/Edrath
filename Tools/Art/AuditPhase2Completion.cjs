'use strict';
const fs=require('fs'),path=require('path'),crypto=require('crypto');
const root=path.resolve(__dirname,'../..'),sha=p=>crypto.createHash('sha256').update(fs.readFileSync(path.join(root,p))).digest('hex').toUpperCase();
const entries=JSON.parse(fs.readFileSync(path.join(root,'.camera-backups/BillboardVerification_20261103_Resume/immutable-art-and-packages-before.json'),'utf8').replace(/^\uFEFF/,''));
const changed=[],missing=[];
for(const e of entries){const p=e.path.replaceAll('\\','/');if(!fs.existsSync(path.join(root,p)))missing.push(p);else if(sha(p)!==e.sha256.toUpperCase())changed.push(p);}
const manifest=JSON.parse(fs.readFileSync(path.join(root,'ArtDirection/candidates/Phase2Actions_v003/action_frames.json'),'utf8'));
const frames=manifest.frames.map(f=>({path:f.path,hashMatches:sha(f.path)===f.sha256.toUpperCase()}));
const backupRoot='.phase-backups/Phase2Completion_20261104_Start',backups=JSON.parse(fs.readFileSync(path.join(root,backupRoot,'Manifest.json'),'utf8').replace(/^\uFEFF/,''));
const backupFailures=[],modified=[];
for(const e of backups){const p=e.path.replaceAll('\\','/');if(!fs.existsSync(path.join(root,backupRoot,p))||sha(backupRoot+'/'+p)!==e.sha256.toUpperCase())backupFailures.push(p);if(fs.existsSync(path.join(root,p))&&sha(p)!==e.sha256.toUpperCase())modified.push({path:p,before:e.sha256,after:sha(p),backup:backupRoot+'/'+p});}
const report={utc:new Date().toISOString(),immutableFiles:entries.length,immutableChanged:changed,immutableMissing:missing,actionFrames:frames.length,actionHashFailures:frames.filter(f=>!f.hashMatches),backupFiles:backups.length,backupFailures,modified,success:!changed.length&&!missing.length&&!backupFailures.length&&frames.every(f=>f.hashMatches)};
const file=process.argv[2];if(!file)throw Error('Provide a new report path.');if(fs.existsSync(path.join(root,file)))throw Error('Refusing to overwrite evidence.');fs.mkdirSync(path.dirname(path.join(root,file)),{recursive:true});fs.writeFileSync(path.join(root,file),JSON.stringify(report,null,2)+'\n');console.log(JSON.stringify({report:file,success:report.success,immutableFiles:entries.length,actionFrames:frames.length,modified:modified.length,backupFiles:backups.length}));if(!report.success)process.exitCode=2;
