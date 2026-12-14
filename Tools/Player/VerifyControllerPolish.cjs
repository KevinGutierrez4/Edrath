'use strict';
const fs = require('node:fs');
const path = require('node:path');
const crypto = require('node:crypto');
const root = path.resolve(__dirname, '../..');
const backup = path.join(root, '.player-backups/Polish_20261030T172413');
const evidence = path.join(root, 'Docs/Verification/ControllerPolish');
const read = p => JSON.parse(fs.readFileSync(p, 'utf8'));
const hash = p => crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const same = (p, h) => fs.existsSync(p) && hash(p) === h.toLowerCase();
const manifest = read(path.join(backup, 'Manifest.json'));
const allowed = new Set([
  'Assets/Game/Scripts/Runtime/Player/ProtagonistController.cs',
  'Assets/Game/Tests/EditMode/ProtagonistConfigurationTests.cs',
  'Assets/Game/Tests/PlayMode/ProtagonistJourneyTests.cs',
  'Assets/Game/Tests/PlayMode/ThirdPersonCameraTests.cs',
  'Assets/Game/Tests/PlayMode/PhaseOneJourneyTests.cs',
  'Docs/Checklists/Checklist_Protagonista_Base.md',
  'Docs/Player/Protagonist/Report.md',
  'Docs/Player/Protagonist/Using.md'
]);
function files(directory, relative) {
  return fs.readdirSync(directory, {withFileTypes: true}).flatMap(entry => {
    const p = relative + '/' + entry.name;
    return entry.isDirectory() ? files(path.join(directory, entry.name), p) : entry.isFile() ? [p] : [];
  });
}
const baseline = Object.entries(manifest.baseline).map(([p, h]) => [p.replaceAll('\\', '/'), h]);
const oldPaths = new Set(baseline.map(([p]) => p));
const missing = baseline.filter(([p]) => !fs.existsSync(path.join(root, p))).map(([p]) => p);
const changed = baseline.filter(([p, h]) => fs.existsSync(path.join(root, p)) && !same(path.join(root, p), h)).map(([p]) => p);
const created = ['Assets', 'Packages', 'ProjectSettings', 'Docs', 'Tools'].flatMap(p => files(path.join(root, p), p)).filter(p => !oldPaths.has(p));
const unexpected = changed.filter(p => !allowed.has(p));
const damagedBackups = manifest.entries.filter(e => !same(path.join(backup, 'Files', e.path), e.sha256)).map(e => e.path);
const previousBackup = path.join(root, '.player-backups/Protagonist_20261030T160030');
const previousManifest = read(path.join(previousBackup, 'Manifest.json'));
const damagedPreviousBackups = previousManifest.entries.filter(e => !same(path.join(previousBackup, 'Files', e.path), e.sha256)).map(e => e.path);
const changedExternal = Object.entries(manifest.external).filter(([p, h]) => !same(p, h)).map(([p]) => p);
const protectedFiles = [
  'Packages/manifest.json', 'Packages/packages-lock.json', 'ProjectSettings/ProjectSettings.asset',
  'ProjectSettings/TagManager.asset', 'Assets/Scenes/PrototypeRoom.unity',
  'Assets/InputSystem_Actions.inputactions', 'Assets/Game/Data/Camera/ThirdPersonCameraSettings.asset',
  'Assets/Game/Data/Player/ProtagonistMovement.asset',
  'Assets/Game/Scripts/Runtime/Player/CharacterMotor3D.cs',
  'Assets/Game/Scripts/Runtime/Camera/ThirdPersonCameraRig.cs', 'Docs/Checklists/Checklist_Maestro_v3.md'
];
const protectedChanges = protectedFiles.filter(p => !same(path.join(root, p), manifest.baseline[p]));
const editId = process.argv[2] || 'player-polish-edit-final';
const playId = process.argv[3] || 'player-polish-play-02';
const output = path.join(root, 'Docs/Verification/Protagonist');
const edit = read(path.join(output, editId + '-verdict.json'));
const play = read(path.join(output, playId + '-verdict.json'));
const data = {
  utc: new Date().toISOString(), backup: path.relative(root, backup).replaceAll('\\', '/'),
  backupFilesVerified: manifest.entries.length, damagedBackups,
  previousBackupFilesVerified: previousManifest.entries.length, damagedPreviousBackups,
  baselineFiles: baseline.length, missing, changed, created, unexpected,
  originalMetaFilesUnchanged: !changed.some(p => p.endsWith('.meta')) && !missing.some(p => p.endsWith('.meta')),
  externalProtectedFiles: Object.keys(manifest.external).length, changedExternal, protectedChanges,
  initialPlayRun: read(path.join(output, 'player-polish-play-01-verdict.json')),
  partiallyIsolatedPlayRun: read(path.join(output, 'player-polish-play-final-verdict.json')),
  demonstratedConfigurationFailures: read(path.join(output, 'player-polish-edit-red-01-verdict.json')),
  editTests: edit, playTests: play,
  scope: 'Controller/camera polish and tests only; no new gameplay mechanics',
  generalBackupWriteTargets: [], externalWriteTargets: []
};
data.success = !missing.length && !unexpected.length && !damagedBackups.length && !damagedPreviousBackups.length &&
  !changedExternal.length && !protectedChanges.length && data.originalMetaFilesUnchanged && edit.success && play.success;
fs.mkdirSync(evidence, {recursive: true});
fs.writeFileSync(path.join(evidence, 'Integrity.json'), JSON.stringify(data, null, 2) + '\n');
fs.writeFileSync(path.join(root, 'Docs/Player/Protagonist/PolishFiles.md'), [
  '# Archivos del pulido de controlador y cámara', '',
  '## Existentes modificados', '', ...changed.map(p => '- `' + p + '`'), '',
  '## Nuevos', '', ...created.map(p => '- `' + p + '`'), '',
  'Las capturas nuevas de Fase 1 y cámara son regresiones con identificadores distintos: no se reemplaza evidencia anterior.', '',
  'Unity regenera Edrath.PlayModeTests.csproj al incluir los archivos nuevos de pruebas. Es un archivo derivado de IDE.', '',
  'Respaldo previo de fuentes/documentos afectados: `' + data.backup + '`. Se verifican también las copias de la etapa anterior.', ''
].join('\n'));
console.log(JSON.stringify({success: data.success, changed, unexpected, missing, damagedBackups, damagedPreviousBackups,
  changedExternal, protectedChanges, createdFiles: created.length}, null, 2));
if (!data.success) process.exitCode = 1;
