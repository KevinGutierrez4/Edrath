// Adapt the survey to the existing executor's own Node stat representation.
// No file bodies are changed by this preparation; the original failed run is retained.
const fs = require('node:fs'), path = require('node:path'), zlib = require('node:zlib');
const root = path.resolve(__dirname, '../..');
const previous = path.join(root, 'Docs/DevelopmentRoadmap/EvidenceDedup_20261202_01');
const next = path.join(root, 'Docs/DevelopmentRoadmap/EvidenceDedup_20261202_02');
if (fs.existsSync(next)) throw Error('Preserve previous evidence');
const plan = JSON.parse(zlib.gunzipSync(fs.readFileSync(path.join(previous, 'Plan.json.gz'))));
const originalExecution = JSON.parse(fs.readFileSync(path.join(previous, 'Execution.json'), 'utf8'));
if (originalExecution.consolidated !== 0) throw Error('Unexpected partial application');
function info(relative) {
  const s = fs.statSync(path.join(root, relative), {bigint:true});
  return {size:Number(s.size), mtime:String(s.mtimeNs), ino:String(s.ino), dev:String(s.dev), nlink:Number(s.nlink)};
}
const example = {python:plan.operations[0].canonicalExpected, node:info(plan.operations[0].canonical)};
let corrected = 0;
for (const op of plan.operations) {
  for (const [file, field] of [[op.canonical,'canonicalExpected'], [op.candidate,'expected']]) {
    const old = op[field], current = info(file);
    // Verify size/inode/mtime, tolerate only Windows timestamp precision differences
    // and device-id representation. The executor will rehash actual bytes before linking.
    const delta = BigInt(old.mtime) - BigInt(current.mtime);
    if (old.size !== current.size || old.ino !== current.ino || current.nlink !== 1 || delta > 1000n || delta < -1000n)
      throw Error('File actually changed: ' + file);
    if (JSON.stringify(old) !== JSON.stringify(current)) corrected++;
    op[field] = current;
  }
}
for (const row of plan.inventory) Object.assign(row, info(row.path));
fs.mkdirSync(next);
fs.writeFileSync(path.join(next, 'Plan.json.gz'), zlib.gzipSync(JSON.stringify(plan)), {flag:'wx'});
fs.writeFileSync(path.join(next, 'Preparation.json'), JSON.stringify({
  authority:'User 2026-12-02 safe project cleanup; identical historical PNG consolidation retaining all paths and contents.',
  previousRun:'EvidenceDedup_20261202_01', initialResult:'0 consolidated, 616 skipped by metadata guard; original journal retained',
  correction:'Use Node stat representation required by unchanged executor; content SHA256 remains mandatory.',
  corrected, example, operations:plan.operations.length,
  scope:'Excludes all 298 previously blocked deletion targets, source assets, backups, builds, recent files and editable documents.'
}, null, 2), {flag:'wx'});
process.stdout.write(JSON.stringify({operations:plan.operations.length, corrected, example}));
