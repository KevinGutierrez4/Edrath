// Read-only comparison with the immutable checkpoint before the Run correction.
const fs=require('fs'),crypto=require('crypto');
const out=process.argv[2],base='.phase-backups/VisualAuditRunPostureBefore_20261107_01';
if(!out||fs.existsSync(out))throw Error('Fresh output required.');
const sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex').toUpperCase();
const manifest=JSON.parse(fs.readFileSync(base+'/Manifest.json')).manifest;
const changed=[],missing=[],backupFailures=[];
for(const e of manifest){if(!fs.existsSync(base+'/'+e.path)||sha(base+'/'+e.path)!==e.sha256.toUpperCase())backupFailures.push(e.path);if(!fs.existsSync(e.path))missing.push(e.path);else if(sha(e.path)!==e.sha256.toUpperCase())changed.push(e.path);}
const motion=changed.filter(p=>/^Assets\/Game\/Art\/Phase2PixelMotion\/MotionFrames\/.*\.png$/.test(p));
const unexpectedMotion=motion.filter(p=>!/^Assets\/Game\/Art\/Phase2PixelMotion\/MotionFrames\/Run_/.test(p));
const protectedChanges=changed.filter(p=>p.endsWith('.anim')||p.endsWith('.controller')||p.endsWith('.inputactions')||p.startsWith('Packages/')||p.startsWith('Assets/Game/Data/Weapons/')||p.startsWith('Assets/Game/Art/Phase2Actions_v003/Frames/')||p.startsWith('Assets/Game/Art/Phase3Weapons_v001/')||p.endsWith('/WeaponGripLibrary.asset'));
const old=JSON.parse(fs.readFileSync('Docs/Verification/WeaponGrips/authoring-v6.json')),current=JSON.parse(fs.readFileSync('Docs/Verification/WeaponGrips/authoring-v7.json'));
function withoutHashes(frames){return frames.map(({sha256,...rest})=>rest);}
const bindingsIdentical=JSON.stringify(old.bindings)===JSON.stringify(current.bindings);
// Metadata attached to the new registration may differ. Anatomical hand fields do not.
const handDifferences=old.frames.filter((e,i)=>{const n=current.frames[i];return e.path!==n.path||JSON.stringify(e.left)!==JSON.stringify(n.left)||JSON.stringify(e.right)!==JSON.stringify(n.right);}).map(e=>e.path);
const r={utc:new Date().toISOString(),checkpoint:base,checked:manifest.length,changed,missing,backupFailures,motionChanged:motion.length,unexpectedMotion,protectedChanges,handFrames:old.frames.length,handDifferences,bindingsIdentical,success:motion.length===64&&!unexpectedMotion.length&&!protectedChanges.length&&!missing.length&&!backupFailures.length&&!handDifferences.length&&bindingsIdentical};
fs.writeFileSync(out,JSON.stringify(r,null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({...r,changed:changed.length}));if(!r.success)process.exitCode=1;
