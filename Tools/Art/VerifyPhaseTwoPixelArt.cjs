'use strict';
// Independent PNG decoding + preservation audit. No external modules or project settings changes.
const fs = require('node:fs');
const path = require('node:path');
const zlib = require('node:zlib');
const crypto = require('node:crypto');
const root = path.resolve(__dirname, '../..');
const backup = path.join(root, '.art-backups/Phase2Pixel_20261030T181038');
const evidence = path.join(root, 'Docs/Verification/Phase2PixelArt');
const read = p => JSON.parse(fs.readFileSync(p, 'utf8'));
const sha = p => crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const same = (p, h) => fs.existsSync(p) && sha(p) === h.toLowerCase();
const baseline = read(path.join(backup, 'Manifest.json'));
function files(dir, relative) {
  return fs.readdirSync(dir, {withFileTypes: true}).flatMap(e => {
    const p = relative + '/' + e.name;
    return e.isDirectory() ? files(path.join(dir, e.name), p) : e.isFile() ? [p] : [];
  });
}
function png(file) {
  const input = fs.readFileSync(file);
  if (input.subarray(0, 8).toString('hex') !== '89504e470d0a1a0a') throw Error('Invalid PNG: ' + file);
  let width, height, channels, palette, transparency;
  const chunks = [];
  for (let offset = 8; offset < input.length;) {
    const size = input.readUInt32BE(offset);
    const kind = input.toString('ascii', offset + 4, offset + 8);
    const chunk = input.subarray(offset + 8, offset + 8 + size);
    if (kind === 'IHDR') {
      width = chunk.readUInt32BE(0); height = chunk.readUInt32BE(4);
      if (chunk[8] !== 8 || chunk[12] !== 0) throw Error('Expected 8-bit non-interlaced PNG');
      channels = {2: 3, 3: 1, 6: 4}[chunk[9]];
      if (!channels) throw Error('Unsupported PNG colour type ' + chunk[9]);
    } else if (kind === 'IDAT') chunks.push(chunk);
    else if (kind === 'PLTE') palette = chunk;
    else if (kind === 'tRNS') transparency = chunk;
    offset += size + 12;
    if (kind === 'IEND') break;
  }
  const packed = zlib.inflateSync(Buffer.concat(chunks));
  const stride = width * channels, raw = Buffer.alloc(stride * height);
  let at = 0;
  const paeth = (a, b, c) => { const p = a + b - c, x = Math.abs(p - a), y = Math.abs(p - b), z = Math.abs(p - c); return x <= y && x <= z ? a : y <= z ? b : c; };
  for (let y = 0; y < height; y++) {
    const filter = packed[at++];
    if (filter > 4) throw Error('Invalid PNG filter');
    for (let x = 0; x < stride; x++) {
      const left = x >= channels ? raw[y * stride + x - channels] : 0;
      const up = y ? raw[(y - 1) * stride + x] : 0;
      const corner = y && x >= channels ? raw[(y - 1) * stride + x - channels] : 0;
      const prediction = [0, left, up, (left + up) >> 1, paeth(left, up, corner)][filter];
      raw[y * stride + x] = (packed[at++] + prediction) & 255;
    }
  }
  const colours = new Set(), alpha = new Set();
  let opaque = 0, transparent = 0, minX = width, minY = height, maxX = -1, maxY = -1;
  for (let i = 0; i < width * height; i++) {
    let r, g, b, a;
    if (channels === 1) { const index = raw[i]; r = palette[index * 3]; g = palette[index * 3 + 1]; b = palette[index * 3 + 2]; a = transparency?.[index] ?? 255; }
    else { r = raw[i * channels]; g = raw[i * channels + 1]; b = raw[i * channels + 2]; a = channels === 4 ? raw[i * channels + 3] : 255; }
    alpha.add(a);
    if (a === 0) { transparent++; continue; }
    if (a === 255) opaque++;
    if (a >= 128) { minX = Math.min(minX, i % width); maxX = Math.max(maxX, i % width); minY = Math.min(minY, Math.floor(i / width)); maxY = Math.max(maxY, Math.floor(i / width)); }
    colours.add('#' + [r, g, b].map(c => c.toString(16).padStart(2, '0')).join('').toUpperCase());
  }
  return {width, height, opaque, transparent, transparentFraction: transparent / (width * height),
    alphaValues: [...alpha].sort((a, b) => a - b), colours: [...colours].sort(),
    boundsTopLeft: {minX, minY, maxX, maxY},
    // PNG scanlines start at the top; Unity texture pixels/pivots start at the bottom.
    bounds: {minX, minY: height - 1 - maxY, maxX, maxY: height - 1 - minY}};
}

fs.mkdirSync(evidence, {recursive: true});
const current = ['Assets', 'Packages', 'ProjectSettings', 'Docs', 'Tools'].flatMap(p => files(path.join(root, p), p));
const original = Object.entries(baseline.baseline).map(([p, h]) => [p.replaceAll('\\', '/'), h]);
const originals = new Set(original.map(([p]) => p));
const missing = original.filter(([p]) => !fs.existsSync(path.join(root, p))).map(([p]) => p);
const changed = original.filter(([p, h]) => fs.existsSync(path.join(root, p)) && !same(path.join(root, p), h)).map(([p]) => p);
const created = current.filter(p => !originals.has(p));
const backupDamage = baseline.entries.filter(e => !same(path.join(backup, 'Files', e.path), e.sha256)).map(e => e.path);
const externalChanges = Object.entries(baseline.external).filter(([p, h]) => !same(p, h)).map(([p]) => p);
const rootGeneratedChanges = baseline.entries.filter(e => !e.path.includes('/') && !e.path.includes('\\') && !same(path.join(root, e.path), e.sha256)).map(e => e.path);
const directionText = fs.readFileSync(path.join(root, 'ART_DIRECTION.md'), 'utf8');
const palette = [...new Set(directionText.match(/#[0-9A-Fa-f]{6}/g).map(c => c.toUpperCase()))];
const names = ['Front', 'FrontLeft', 'Left', 'BackLeft', 'Back', 'BackRight', 'Right', 'FrontRight'];
const views = names.map(name => {
  const p = 'Assets/Game/Art/Phase2PixelProbe/Sprites/Probe_' + name + '.png';
  const metric = png(path.join(root, p));
  return {name, path: p, sha256: sha(path.join(root, p)), ...metric,
    pass: metric.width === 96 && metric.height === 128 && metric.opaque > 1500 && metric.alphaValues.every(a => a === 0 || a === 255) &&
      metric.colours.every(c => palette.includes(c)) && metric.bounds.minY >= 4 && metric.bounds.minY <= 5 && metric.bounds.maxY >= 118 && metric.bounds.maxY <= 119};
});
const sourcePath = 'ArtDirection/candidates/Phase2_v001/character_directions_source.png';
const source = png(path.join(root, sourcePath));
const sourceOriginal = 'C:/Users/Kevin/.codex/generated_images/01a18afa-d047-7331-9975-f271f5065806/exec-5d4425b1-0872-49e6-baa9-607feb4118be.png';
const edit = read(path.join(evidence, (process.argv[2] || 'pixel-edit-01') + '-verdict.json'));
const play = read(path.join(evidence, (process.argv[3] || 'pixel-play-01') + '-verdict.json'));
const data = {
  utc: new Date().toISOString(), backup: path.relative(root, backup).replaceAll('\\', '/'),
  backupCopiesVerified: baseline.entries.length, backupDamage, baselineFiles: original.length, changed, missing, created,
  generatedIdeFilesChanged: rootGeneratedChanges,
  externalProtectedFilesVerified: Object.keys(baseline.external).length, externalChanges,
  originalMetaFilesUnchanged: !changed.some(p => p.endsWith('.meta')) && !missing.some(p => p.endsWith('.meta')),
  source: {path: sourcePath, sha256: sha(path.join(root, sourcePath)), width: source.width, height: source.height,
    alphaValueCount: source.alphaValues.length, visibleRgbColourCount: source.colours.length, transparentFraction: source.transparentFraction,
    copiedOriginalMatches: same(sourceOriginal, sha(path.join(root, sourcePath)))},
  palette, views, logicalPixelGridVerified: views.every(v => v.pass),
  uniformScreenPixelSizeVerified: false, finalArtApproved: false, animationImplemented: false,
  editTests: edit, playTests: play,
  masterChecklistChanged: changed.includes('Docs/Checklists/Checklist_Maestro_v3.md'),
  noNewPackages: !changed.some(p => p.startsWith('Packages/')),
  noOriginalSceneChanges: !changed.some(p => p.endsWith('.unity')),
  noCameraOrInputSourceChanges: !changed.some(p => /Scripts\/Runtime\/(Camera|Input)\//.test(p)),
  protectedExternalWriteTargets: [], generalBackupWriteTargets: [],
  scope: 'Phase 2 provisional protagonist visual diagnostic; no production art or later gameplay phases'
};
data.brokenDocumentLinks = [];
for (const relative of ['Docs/Phase2/PixelArt/Report.md', 'Docs/Phase2/PixelArt/Scope.md',
  'Docs/Phase2/PixelArt/SkillsAudit.md', 'Docs/Phase2/PixelArt/VerificationChecklist.md']) {
  const file = path.join(root, relative);
  if (!fs.existsSync(file)) { data.brokenDocumentLinks.push(relative); continue; }
  for (const match of fs.readFileSync(file, 'utf8').matchAll(/\[[^\]]*\]\(([^)]+)\)/g)) {
    const target = match[1];
    if (/^(https?:|#)/.test(target)) continue;
    if (!fs.existsSync(path.resolve(path.dirname(file), target.split('#')[0])))
      data.brokenDocumentLinks.push({file: relative, target});
  }
}
data.success = !changed.length && !missing.length && !backupDamage.length && !externalChanges.length &&
  !data.brokenDocumentLinks.length && data.source.copiedOriginalMatches && data.logicalPixelGridVerified && palette.length === 32 && edit.success && play.success;
fs.writeFileSync(path.join(evidence, 'Integrity.json'), JSON.stringify(data, null, 2) + '\n');
const artFiles = files(path.join(root, 'ArtDirection'), 'ArtDirection');
const inventory = ['# Inventario de la auditoría y ensayo Pixel Art de Fase 2', '',
  '## Archivos preexistentes modificados', '', ...(changed.length ? changed.map(p => '- `' + p + '`') : ['Ninguno en Assets, Packages, ProjectSettings, Docs o Tools.']), '',
  '## Archivos nuevos en el proyecto', '', ...created.map(p => '- `' + p + '`'), '',
  '## Dirección artística y fuentes nuevas', '', '- `ART_DIRECTION.md`', ...artFiles.map(p => '- `' + p + '`'), '',
  '## Archivos de IDE regenerados por Unity', '', ...rootGeneratedChanges.map(p => '- `' + p + '`'), '',
  'Respaldo de ' + baseline.entries.length + ' archivos: `' + data.backup + '`. Ningún archivo anterior se elimina o reemplaza.'];
fs.mkdirSync(path.join(root, 'Docs/Phase2/PixelArt'), {recursive: true});
fs.writeFileSync(path.join(root, 'Docs/Phase2/PixelArt/Files.md'), inventory.join('\n') + '\n');
const manifest = ['# Arte candidato · Fase 2 · v001', '',
  'Dirección: ART_DIRECTION.md, Version 1, Status PENDING. Ningún recurso se considera definitivo o aprobado.', '',
  '| Archivo | Tipo/estado | Tamaño | SHA-256 | Procedencia |', '|---|---|---|---|---|',
  '| `' + sourcePath + '` | hoja / candidate | ' + source.width + '×' + source.height + ' | `' + data.source.sha256 + '` | imagegen: herramienta integrada, 2026-10-30; modelo raster no expuesto en el resultado |',
  ...views.map(v => '| `' + v.path + '` | sprite / diagnostic | 96×128 | `' + v.sha256 + '` | recorte, normalización y paleta en Unity Editor desde la hoja original |'), '',
  'Prompt exacto: `ArtDirection/candidates/Phase2_v001/GenerationPrompt.txt`; SHA-256 `' + sha(path.join(root, 'ArtDirection/candidates/Phase2_v001/GenerationPrompt.txt')) + '`.', '',
  'Normalización: `Assets/Game/Scripts/Editor/PhaseTwoPixelArtTasks.cs`; SHA-256 `' + sha(path.join(root, 'Assets/Game/Scripts/Editor/PhaseTwoPixelArtTasks.cs')) + '`.', '',
  'El original de la sesión del generador se conserva en `' + sourceOriginal + '`; su copia de proyecto coincide. No se ejecutaron motores externos ni se instalaron paquetes.', ''];
fs.writeFileSync(path.join(root, 'ArtDirection/manifest.md'), manifest.join('\n'));
const gallery = views.map(v => '<figure><img src="../../' + v.path + '" alt="' + v.name + '"><figcaption>' + v.name + ' · 96×128</figcaption></figure>').join('');
const swatches = palette.map(c => '<div class="swatch"><span style="background:' + c + '"></span><code>' + c + '</code></div>').join('');
fs.mkdirSync(path.join(root, 'ArtDirection/review'), {recursive: true});
fs.writeFileSync(path.join(root, 'ArtDirection/review/Phase2Pixel_v001.html'), `<!doctype html><html lang="es"><meta charset="utf-8"><meta name="viewport" content="width=device-width"><title>Edrath · candidato Pixel Art v001</title>
<style>body{background:#11151d;color:#d9dfc4;font:16px system-ui;max-width:1240px;margin:40px auto;padding:0 24px}h1{font-size:30px}.note{color:#b1bba4;max-width:850px}.views{display:grid;grid-template-columns:repeat(auto-fit,minmax(210px,1fr));gap:16px}figure{margin:0;background:#303940;text-align:center;padding:20px 0;border:1px solid #66716f}figure img{width:192px;height:256px;image-rendering:pixelated;object-fit:contain}figcaption{margin-top:12px}.palette{display:grid;grid-template-columns:repeat(auto-fit,minmax(120px,1fr));gap:10px}.swatch{background:#1e242b;padding:10px}.swatch span{display:block;height:44px;margin-bottom:8px}.tag{border:1px solid #64805a;padding:6px 10px;display:inline-block}a{color:#bce0c5}code{font-size:13px}</style>
<p class="tag">FASE 2 · CANDIDATO · SIN APROBACIÓN FINAL</p><h1>Edrath: El Último Mandato</h1><p class="note">Estudio provisional de ocho vistas. Píxel lógico exacto y paleta limitada. El aspecto no define la apariencia canónica del protagonista. No hay animación, combate ni nuevos escenarios.</p><h2>Vistas · ampliación entera ×2</h2><div class="views">${gallery}</div><h2>Paleta candidata · 32 colores</h2><div class="palette">${swatches}</div><p class="note">La prueba conserva cámara perspectiva trasera, mundo 3D e Input System. La cuadrícula del archivo está verificada; uniformidad de píxel en pantalla y sombras de contacto siguen pendientes. <a href="../../Docs/Phase2/PixelArt/Report.md">Informe</a> · <a href="../../ART_DIRECTION.md">Dirección propuesta</a></p></html>`);
console.log(JSON.stringify({success: data.success, baselineFiles: original.length, changed, missing, backupDamage, externalChanges,
  rootGeneratedChanges, source: data.source, logicalPixelGridVerified: data.logicalPixelGridVerified,
  spriteOpaqueColours: views.map(v => ({name: v.name, colours: v.colours.length, bounds: v.bounds, pass: v.pass}))}, null, 2));
if (!data.success) process.exitCode = 1;
