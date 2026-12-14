// Source-only change inventory against the verified mission baseline. Evidence
// image trees and builds are linked separately, never mixed with game source.
const fs=require('fs'),path=require('path'),crypto=require('crypto');
const out=process.argv[2];if(!out||fs.existsSync(out))throw Error('Fresh output required.');
const checkpoint='.phase-backups/VisualAuditBefore_20261105_01';
const baseline=JSON.parse(fs.readFileSync(checkpoint+'/Manifest.json')).manifest;
// This metadata was outside the initial source-only checkpoint. Its first
// intervention saved an independently hashed copy; do not misclassify it as new.
const supplemental=JSON.parse(fs.readFileSync('.phase-backups/VisualAuditActionHeads_20261105_01/Manifest.json')).changes.find(e=>e.path==='ArtDirection/candidates/Phase2Actions_v003/action_frames.json');
if(!supplemental||baseline.some(e=>e.path===supplemental.path))throw Error('Unambiguous verified metadata baseline required.');
baseline.push({path:supplemental.path,sha256:supplemental.before,backupFile:supplemental.backup});
const sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex').toUpperCase();
const current=new Set(),original=new Map(baseline.map(e=>[e.path,e])),modified=[],unchanged=[],missing=[],backupFailures=[];
function visit(p){if(!fs.existsSync(p))return;const s=fs.lstatSync(p);if(s.isSymbolicLink())throw Error('Unexpected symlink '+p);if(s.isDirectory()){for(const f of fs.readdirSync(p))visit(p+'/'+f);}else if(s.isFile())current.add(p);}
for(const p of ['Assets','Tools','ProjectSettings','Packages','Docs/Checklists','Docs/Phase3','ArtDirection/candidates/Phase3Weapons_v001','ArtDirection/candidates/ModularAppearance_v001','ArtDirection/candidates/VisualAuditEnhancement_v002'])visit(p);
for(const p of ['ART_DIRECTION.md','ArtDirection/assets.jsonl','ArtDirection/anchors/Protagonist_v001_pixel_anchor.png','ArtDirection/candidates/Phase2Motion_v002/motion_frames.json','ArtDirection/candidates/Phase2Actions_v003/action_frames.json'])visit(p);
for(const file of fs.readdirSync('Docs/Verification/WeaponGrips'))if(/^authoring-v[0-9]+\.json$/.test(file)&&Number(file.match(/[0-9]+/)[0])>=4)visit('Docs/Verification/WeaponGrips/'+file);
for(const f of fs.readdirSync('Docs/VisualAuditAndCamera'))if(fs.statSync('Docs/VisualAuditAndCamera/'+f).isFile()&&f!=='FinalChangeManifest.json')visit('Docs/VisualAuditAndCamera/'+f);
for(const e of baseline){const copy=e.backupFile||checkpoint+'/'+e.path;if(!fs.existsSync(copy)||sha(copy)!==e.sha256.toUpperCase())backupFailures.push(e.path);if(!fs.existsSync(e.path)){missing.push(e.path);continue;}current.add(e.path);const actual=sha(e.path);const row={path:e.path,before:e.sha256.toUpperCase(),after:actual,bytes:fs.statSync(e.path).size,backup:copy};if(actual===row.before)unchanged.push({path:e.path,sha256:actual});else modified.push(row);}
const added=[...current].filter(p=>!original.has(p)).sort().map(p=>({path:p,sha256:sha(p),bytes:fs.statSync(p).size}));
const protectedFilter=p=>p.startsWith('Packages/')||p.startsWith('Assets/Game/Data/Weapons/')||p.startsWith('Assets/Game/Art/Phase2PixelMotion/Animations/')||p.endsWith('.anim')||p.endsWith('.controller')||p.endsWith('.inputactions')||(p.startsWith('Assets/Game/Scripts/Runtime/Weapons/')&&!p.endsWith('/WeaponHandSockets.cs'));
const protectedEntries=baseline.filter(e=>protectedFilter(e.path)),protectedViolations=protectedEntries.filter(e=>!fs.existsSync(e.path)||sha(e.path)!==e.sha256.toUpperCase()).map(e=>e.path);
const result={utc:new Date().toISOString(),scope:'Assets/Tools/Packages/ProjectSettings, existing phase/checklist source, declared art source and mission root documents. Evidence captures/logs/builds excluded; original originals remain in verified baseline. FinalChangeManifest excludes itself to avoid a recursive hash.',checkpoint,baselineFiles:baseline.length,counts:{modified:modified.length,added:added.length,unchanged:unchanged.length,missing:missing.length,backupFailures:backupFailures.length,protected:protectedEntries.length},modified,added,unchanged,missing,backupFailures,protectedViolations,success:!missing.length&&!backupFailures.length&&!protectedViolations.length};
result.initialBaselineFiles=baseline.length-1;
result.supplementalBaselines=[{path:supplemental.path,sha256:supplemental.before,backup:supplemental.backup,reason:'Original action metadata outside the initial source-only checkpoint, independently backed up before its first intervention.'}];
result.authoringScope='v4/v5/v6/v7 introduced during this mission; historical v1/v2/v3 are preserved and are not misclassified as new mission files.';
fs.mkdirSync(path.dirname(out),{recursive:true});fs.writeFileSync(out,JSON.stringify(result,null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({...result,modified:modified.length,added:added.length,unchanged:unchanged.length}));if(!result.success)process.exitCode=1;
