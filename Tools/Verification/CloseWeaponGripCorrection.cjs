// Close only after real Editor and native-player evidence exists; never rewrites old closures.
const fs=require('fs'),path=require('path'),crypto=require('crypto');
const root=path.resolve(__dirname,'../..');process.chdir(root);
const out=process.argv[2]||'Docs/Phase3/WeaponGripChangeManifest.json';if(!out.startsWith('Docs/Phase3/')||fs.existsSync(out))throw Error('Use a fresh Phase3 closure path.');
const sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex').toUpperCase();
const read=p=>JSON.parse(fs.readFileSync(p,'utf8').replace(/^\uFEFF/,''));
const buildId='weapon-grips-win64-20261104-01',player='Docs/Verification/WindowsBuilds/'+buildId+'-player';
const paths={edit:'Docs/Verification/Phase2Billboard/runs/grips-edit-final-20261104-02.json',play:'Docs/Verification/Phase2Billboard/runs/grips-full-play-20261104-05-continuity.json',build:'Docs/Verification/WindowsBuilds/'+buildId+'.json',player:player+'/result.json',exit:player+'/exit.json',audit:process.argv[3]||'Docs/Verification/WeaponGrips/audit-final-20261104-01.json',cameras:'Docs/Verification/WeaponGrips/views-20261105T003253055/cameras.json'};
if(out.includes('Amended'))paths.buildSource='Docs/Verification/WeaponGrips/build-source-correspondence-02.json';
const evidence=Object.fromEntries(Object.entries(paths).map(([k,p])=>[k,{path:p,sha256:sha(p),result:read(p)}]));
if(!evidence.edit.result.success||evidence.edit.result.passed!==68||!evidence.play.result.success||evidence.play.result.passed!==71)throw Error('Editor acceptance not complete.');
for(const k of ['edit','play'])for(const n of ['failed','skipped','inconclusive'])if(evidence[k].result[n]!==0)throw Error('Unsuccessful Editor tests.');
const native=evidence.player.result;
if(evidence.buildSource&&!evidence.buildSource.result.success)throw Error('Current game content differs from verified build.');
if(!evidence.build.result.success||evidence.build.result.errors!==0||!native.success||native.gameErrors!==0||native.checks.length<85||native.checks.some(c=>!c.passed)||evidence.exit.result.code!==0||!evidence.audit.result.success||evidence.cameras.result.activeDisplayCameras<1)throw Error('Native, camera or integrity gate failed.');
const backup='.phase-backups/WeaponGripsBefore_20261104_01',before=read(backup+'/Manifest.json').manifest,known=new Map(before.map(e=>[e.path.replaceAll('\\','/'),e]));
const modified=[],added=[],missing=[];
function visit(relative){for(const e of fs.readdirSync(relative,{withFileTypes:true})){const p=relative+'/'+e.name;if(e.isDirectory())visit(p);else if(e.isFile()&&p!==out){const hash=sha(p),old=known.get(p);if(!old)added.push({path:p,sha256:hash});else if(hash!==old.sha256)modified.push({path:p,sha256:hash,before:old.sha256,backup:backup+'/'+p});}}}
for(const folder of ['Assets','Docs/Checklists','Docs/Phase3','Tools','ProjectSettings','Packages','ArtDirection/candidates/Phase3Weapons_v001'])visit(folder);
for(const p of known.keys())if(!fs.existsSync(p))missing.push(p);if(missing.length)throw Error('Original files missing.');
const captures=[];for(const folder of ['Docs/Verification/WeaponGrips/views-20261105T003253055','Docs/Verification/Phase3/captures-20261105T003146922',player])for(const name of fs.readdirSync(folder).filter(n=>n.endsWith('.png')))captures.push({path:folder+'/'+name,sha256:sha(folder+'/'+name)});
if(captures.filter(c=>c.path.includes('/views-')).length!==96||captures.filter(c=>c.path.includes('/grip-')).length!==16)throw Error('Capture matrix incomplete.');
for(const kind of ['Staff','Axe','Rapier','Bow'])for(const state of ['40-'+kind+'-held-idle','41-'+kind+'-held-walk','42-'+kind+'-held-run','43-'+kind+'-held-block'])if(!captures.some(c=>path.basename(c.path)===state+'.png'))throw Error('Native held capture missing '+state);
const result={utc:new Date().toISOString(),scope:'Weapon hand attachment and actual display camera only; no Phase 4',success:true,backup,protectedFiles:evidence.audit.result.protectedFiles,evidence,modified,added,missing,captures,report:'Docs/Phase3/WeaponGripCorrection.md',calibration:'Docs/Phase3/WeaponGripCalibration.md',nativeCheckCount:native.checks.length};
fs.writeFileSync(out,JSON.stringify(result,null,2)+'\n');console.log(JSON.stringify({out,modified:modified.length,added:added.length,captures:captures.length,nativeChecks:native.checks.length,success:true}));
