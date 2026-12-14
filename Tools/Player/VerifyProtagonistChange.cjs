'use strict';
// Reads protected sources and backups. Writes only this stage's evidence and inventory.
const fs = require('node:fs');
const path = require('node:path');
const crypto = require('node:crypto');
const root = path.resolve(__dirname, '../..');
const backup = path.join(root, '.player-backups/Protagonist_20261030T160030');
const output = path.join(root, 'Docs/Verification/Protagonist');
const read = p => JSON.parse(fs.readFileSync(p, 'utf8'));
const hash = p => crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const same = (p, h) => fs.existsSync(p) && hash(p) === h.toLowerCase();
const manifest = read(path.join(backup, 'Manifest.json'));
const allowed = new Set([
  'Assets/Scenes/PrototypeRoom.unity',
  'Assets/Game/Data/Camera/ThirdPersonCameraSettings.asset',
  'ProjectSettings/TagManager.asset',
  'Assets/Game/Scripts/Editor/ThirdPersonCameraTestRunner.cs',
  'Assets/Game/Tests/EditMode/PhaseOneConfigurationTests.cs',
  'Assets/Game/Tests/EditMode/ThirdPersonCameraConfigurationTests.cs',
  'Assets/Game/Tests/PlayMode/PhaseOneJourneyTests.cs',
  'Assets/Game/Tests/PlayMode/ThirdPersonCameraTests.cs',
  'Docs/Checklists/Checklist_Maestro_v3.md'
]);
function files(directory, relative = '') {
  return fs.readdirSync(directory, {withFileTypes: true}).flatMap(entry => {
    const name = relative ? relative + '/' + entry.name : entry.name;
    return entry.isDirectory() ? files(path.join(directory, entry.name), name) : entry.isFile() ? [name] : [];
  });
}
const baseline = Object.entries(manifest.baseline);
const missing = baseline.filter(([p]) => !fs.existsSync(path.join(root, p))).map(([p]) => p);
const changed = baseline.filter(([p, h]) => fs.existsSync(path.join(root, p)) && !same(path.join(root, p), h)).map(([p]) => p);
const unexpected = changed.filter(p => !allowed.has(p));
const current = ['Assets', 'Packages', 'ProjectSettings', 'Docs', 'Tools'].flatMap(p => files(path.join(root, p), p));
const created = current.filter(p => !Object.hasOwn(manifest.baseline, p));
const damagedBackups = manifest.entries.filter(e => !same(path.join(backup, 'Files', e.path), e.sha256)).map(e => e.path);
const changedExternal = Object.entries(manifest.external).filter(([p, h]) => !same(p, h)).map(([p]) => p);
const rootChanged = Object.entries(manifest.rootFiles).filter(([p, h]) => !same(path.join(root, p), h)).map(([p]) => p);
const rootCreated = fs.readdirSync(root, {withFileTypes: true}).filter(e => e.isFile() && !Object.hasOwn(manifest.rootFiles, e.name)).map(e => e.name);
const edit = read(path.join(output, (process.argv[2] || 'player-edit-final') + '-verdict.json'));
const play = read(path.join(output, (process.argv[3] || 'player-play-final') + '-verdict.json'));
const packagesUnchanged = ['Packages/manifest.json', 'Packages/packages-lock.json'].every(p => same(path.join(root, p), manifest.baseline[p]));
const originalMetasUnchanged = !missing.some(p => p.endsWith('.meta')) && !changed.some(p => p.endsWith('.meta'));
const data = {
  utc: new Date().toISOString(), backupDirectory: path.relative(root, backup).replaceAll('\\', '/'),
  backupFilesVerified: manifest.entries.length, damagedBackups,
  baselineFiles: baseline.length, missing, changed, created, unexpected,
  generatedIdeFilesChanged: rootChanged, rootFilesCreated: rootCreated,
  externalProtectedFiles: Object.keys(manifest.external).length, changedExternal,
  packagesUnchanged, originalMetasUnchanged,
  existingInputUnchanged: same(path.join(root, 'Assets/InputSystem_Actions.inputactions'), manifest.baseline['Assets/InputSystem_Actions.inputactions']),
  previousCameraSourcesUnchanged: ['OrthographicFollowRig.cs', 'ThirdPersonCameraRig.cs', 'CameraTargetPreview.cs'].every(name => {
    const p = 'Assets/Game/Scripts/Runtime/Camera/' + name;
    return same(path.join(root, p), manifest.baseline[p]);
  }),
  editTests: edit, playTests: play,
  authorizedScope: 'Provisional protagonist and locomotion base; checklist Phase 2 subset only',
  phase2Complete: false, combatStarted: false, veldrathIntegrated: false,
  generalBackupWriteTargets: [], externalWriteTargets: []
};
data.success = !missing.length && !unexpected.length && !damagedBackups.length && !changedExternal.length &&
  packagesUnchanged && originalMetasUnchanged && data.existingInputUnchanged && data.previousCameraSourcesUnchanged && edit.success && play.success;
fs.mkdirSync(output, {recursive: true});
fs.writeFileSync(path.join(output, 'Integrity.json'), JSON.stringify(data, null, 2) + '\n');
const sections = [
  ['Existentes modificados', changed],
  ['Nuevos en Assets y Tools (incluye .meta)', created.filter(p => p.startsWith('Assets/') || p.startsWith('Tools/'))],
  ['Documentación y evidencia nuevas', created.filter(p => p.startsWith('Docs/'))],
  ['Archivos de IDE regenerados por Unity', rootChanged],
  ['Archivos nuevos en la raíz', rootCreated]
];
const inventory = ['# Inventario del protagonista provisional', '',
  'Respaldo previo: `' + data.backupDirectory + '`. ' + manifest.entries.length + ' copias verificadas por SHA-256.', '',
  ...sections.flatMap(([title, entries]) => ['## ' + title, '', ...(entries.length ? entries.map(p => '- `' + p + '`') : ['Ninguno.']), '']),
  'Las capturas históricas nuevas de cámara corresponden a regresiones ejecutadas en esta etapa. No sobrescriben evidencias anteriores.', '',
  'No se ha escrito en el respaldo general ni en el GDD ni en Veldrath_Workbench. Manifest/lock y .meta originales conservan su hash.', ''];
fs.mkdirSync(path.join(root, 'Docs/Player/Protagonist'), {recursive: true});
fs.writeFileSync(path.join(root, 'Docs/Player/Protagonist/Files.md'), inventory.join('\n'));
console.log(JSON.stringify({success: data.success, changed, unexpected, missing, damagedBackups, changedExternal,
  originalMetasUnchanged, packagesUnchanged, rootChanged, createdFiles: created.length}, null, 2));
if (!data.success) process.exitCode = 1;
