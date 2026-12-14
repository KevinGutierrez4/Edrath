// Promote only reviewed, technically gated pieces. Keep GUIDs, geometry and default identity.
const fs=require('fs'),path=require('path'),crypto=require('crypto'),cp=require('child_process');
const [folder,name]=process.argv.slice(2),sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
if(!folder||!/^[A-Za-z0-9_-]+$/.test(name||''))throw Error('Candidate folder and fresh backup name required.');
const report=JSON.parse(fs.readFileSync(folder+'/registration.json')),gate=JSON.parse(fs.readFileSync(folder+'/audit.json')),backup='.phase-backups/'+name,parts='Assets/Game/Art/ModularAppearance_v001/parts.json',ledger='ArtDirection/assets.jsonl';
const counts={Upper:40,Lower:32,Boots:24,Capes:24,Shoulders:24};
if(fs.existsSync(backup)||!gate.pass||gate.rows.length!==report.entries.length||report.entries.length!==counts[report.kind])throw Error('Requires a complete gated Upper/Lower/Boots set and fresh backup.');
const data=JSON.parse(fs.readFileSync(parts)),protectedSources=data.sources.map(s=>({path:s.path,sha256:sha(s.path)}));
for(const e of report.entries){const piece=data.pieces.find(p=>p.path===e.path),row=gate.rows.find(p=>p.path===e.candidate);if(!piece||!row?.pass||piece.kind!==report.kind||JSON.stringify(piece.bounds)!==JSON.stringify(e.bounds)||sha(e.path)!==e.before||sha(e.candidate)!==e.after)throw Error('Source/candidate/bounds changed: '+e.path);}
const files=[...report.entries.flatMap(e=>[e.path,e.path+'.meta']),parts,ledger,'Assets/Game/Resources/ModularAppearanceLibrary.asset'];
cp.execFileSync(process.execPath,['Tools/Verification/BackupFiles.cjs',name,...files],{stdio:'inherit'});
for(const e of report.entries){const piece=data.pieces.find(p=>p.path===e.path);fs.writeFileSync(e.path,fs.readFileSync(e.candidate));piece.sha256=e.after;piece.source=report.raw;piece.sourceBounds={x:e.sourceBounds[0],y:e.sourceBounds[1],w:e.sourceBounds[2],h:e.sourceBounds[3]};piece.visualRefinement={report:folder+'/registration.json',method:report.method};}
if(!data.sheets.some(s=>s.path===report.raw))data.sheets.push({path:report.raw,sha256:sha(report.raw)});
fs.writeFileSync(parts,JSON.stringify(data,null,2)+'\n');
for(const e of protectedSources)if(sha(e.path)!==e.sha256)throw Error('Character source changed: '+e.path);
const record=fs.readFileSync(ledger,'utf8').trim().split('\n').map(JSON.parse).filter(r=>r.files.some(f=>f.path===parts)).at(-1);
for(const k of ['schema','rev','ts','status'])delete record[k];
record.parent=[...new Set([...(record.parent||[]),'artdirection/candidates/visualauditenhancement-v002/normalized-'+report.kind.toLowerCase()+'-01'])];record.inputs=[...(record.inputs||[]),{path:folder+'/registration.json'}];record.note+=' '+report.entries.length+' '+report.kind+' pieces promoted for live before/after review; default source identity and sprite metadata unchanged. No human artistic approval.';
fs.writeFileSync(folder+'/integration.record.json',JSON.stringify(record,null,2)+'\n',{flag:'wx'});cp.execFileSync(process.execPath,['Tools/Art/RegisterModularArtwork.cjs',folder+'/integration.record.json'],{stdio:'inherit'});
console.log(JSON.stringify({promoted:report.entries.length,kind:report.kind,backup,protectedSources:protectedSources.length,next:'Unity import and actual rendering comparison; not accepted by promotion alone.'}));
