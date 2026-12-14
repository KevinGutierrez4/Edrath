// Navigation over preserved evidence; does not recertify historical phase claims.
const fs = require('node:fs'), path = require('node:path'), zlib = require('node:zlib');
const root = path.resolve(__dirname, '../..');
const audit = 'Docs/DevelopmentRoadmap/StorageCleanup_20261129_01';
const read = p => fs.readFileSync(path.join(root, p), 'utf8');
const inventory = JSON.parse(zlib.gunzipSync(fs.readFileSync(path.join(root, audit, 'DocsBefore.json.gz'))));
const config = [
  ['Preparación y arquitectura', 'Arquitectura, identidad del producto, persistencia y verificación de la base del proyecto.', ['Docs/DevelopmentRoadmap/Phase1IdentityCloseout.md', 'Docs/Phase1/Report.md', 'Docs/Phase1/Architecture.md']],
  ['Protagonista, movimiento y personalización', 'Protagonista Pixel Art, locomoción, ocho direcciones, cámara y revisiones visuales. Los cierres históricos no sustituyen la revisión humana pendiente del maestro vigente.', ['Docs/DevelopmentRoadmap/DefinitiveMasterChecklist.md', 'Docs/Phase2/Completion_20261104/CloseoutReport.md', 'Docs/Phase2/PixelArt/Billboard_Final_Verification_Report.md']],
  ['Armas y combate del protagonista', 'Bastón, hacha, estoque y arco; agarres, ataques y correcciones documentadas.', ['Docs/Phase3/ImplementationReport.md', 'Docs/Phase3/DesignAndAcceptance.md', 'Docs/Phase3/WeaponGripCorrection.md']],
  ['Combate y enemigos', 'IA, ataques, presentación, balance, coordinación y Cartoon FX. El cierre autorizado conserva sus pendientes.', ['Docs/Phase4/Phase4CloseoutReport.md', 'Docs/Phase4/Phase4FullAuditReport.md', 'Docs/Phase4/ImplementationReport.md']],
  ['Maldición y Mandato', 'Prototipo P0, estados del Mandato/maldición, feedback y pruebas asociadas.', ['Docs/Phase5/Phase5ImplementationReport.md']],
  ['Inventario, objetos y progresión', 'Inventario, interacción I/E, comercio, cursor, progresión, modelos y cofre del usuario.', ['Docs/Phase6/Phase6ImplementationReport.md', 'Docs/Phase6/InventoryDesignReport.md', 'Docs/Phase6/InventoryCursorFixReport.md', 'Docs/Phase6/UserChestIntegrationReport.md']],
  ['Vertical slice de Veldrath', 'Escenario acumulativo y entrega canónica de NPC, misión, decisiones, mazmorra y guardián. La primera entrega es un antecedente, no el estado completo actual.', ['Docs/Architecture/Phase7CanonicalCompletionReport.md', 'Docs/Phase7/Phase7ImplementationReport.md', 'Docs/Phase7/Progress.md']],
  ['Mapa general y exploración', 'Atlas, propuesta G2, navegación del mapa y límites de aceptación.', ['Docs/Phase8/Phase8WorldMapExplorationReport.md', 'Docs/Phase8/Architecture.md', 'Docs/Phase8/AtlasAcceptanceChecklist.md']],
  ['Veldrath: Bosque Marchito', 'Región y campaña acumulativa. La entrega más reciente afecta al acabado del Primer Lamento; la fase continúa abierta.', ['Docs/Phase9/FirstLamentFinish_20261128_01/ImplementationReport.md', 'Docs/Phase9/FirstLamentFinish_20261128_01/Gallery.html', 'Docs/Phase9/VeldrathCompletionReport.md', 'Docs/Phase9/ImplementationProgress.md']],
];
const outputs = [], listings = [];
function write(p, text) {
  if (fs.existsSync(path.join(root, p))) throw Error('Do not overwrite an existing document: ' + p);
  fs.writeFileSync(path.join(root, p), text, {flag: 'wx'});
  outputs.push(p);
}
const link = (from, to, label) => `[${label}](<${path.relative(path.join(root, from), path.join(root, to)).replaceAll('\\', '/')}> )`.replace('> )', '>)');
for (let i = 0; i < config.length; i++) {
  const n = i + 1, folder = `Docs/Phase${n}`, [name, description, preferred] = config[i];
  const docs = inventory.filter(r => r.path.startsWith(folder + '/') && /\.(md|html)$/i.test(r.path)).sort((a, b) => a.path.localeCompare(b.path));
  const entries = preferred.filter(p => fs.existsSync(path.join(root, p)));
  const overview = `# Fase ${n} — ${name}\n\nInforme principal de navegación documental, 29/11/2026. ${description}\n\nEsta síntesis organiza entregas existentes; no es una auditoría nueva, no repite pruebas y no concede aprobación artística ni cierre de fase. Las fechas, builds y resultados citados por informes antiguos pertenecen a sus ejecuciones originales.\n\nEl estado vigente se consulta en ${link(folder, 'Docs/DevelopmentRoadmap/CurrentTaskState.json', 'CurrentTaskState')} y ${link(folder, 'Docs/DevelopmentRoadmap/DefinitiveMasterChecklist.md', 'maestro definitivo')}.\n\n## Lectura recomendada\n\n${entries.map(p => '- ' + link(folder, p, p.split('/').slice(-2).join('/'))).join('\n')}\n\n## Documentación y evidencia\n\n${link(folder, folder + '/Index.md', 'Índice completo de informes y galerías')} — ${docs.length} documentos conservados. JSON, XML, CSV, logs, capturas y comparaciones permanecen en sus rutas originales. Los registros históricos grandes elegibles usan compresión NTFS transparente; se abren normalmente y conservan sus bytes.\n\nLa build acumulativa de uso actual está en ${link(folder, 'Builds/Windows/edrath-f9-cumulative-20261129-02/Edrath.exe', 'edrath-f9-cumulative-20261129-02')}. Las nueve distribuciones antiguas autorizadas se retiran; sus resultados y capturas siguen siendo evidencia histórica, aunque sus enlaces a EXE ya no sean ejecutables. ${link(folder, audit + '/CleanupReport.md', 'Retención, compresión y verificación')}.\n`;
  write(folder + '/PhaseSummary.md', overview);
  const groups = new Map();
  for (const row of docs) {
    const relative = row.path.slice(folder.length + 1);
    const group = relative.includes('/') ? relative.split('/')[0] : 'Documentos de la fase';
    if (!groups.has(group)) groups.set(group, []);
    groups.get(group).push(row.path);
  }
  let index = `# Índice de Fase ${n} — ${name}\n\n${link(folder, folder + '/PhaseSummary.md', 'Informe principal')} · ${link(folder, 'Docs/PhaseIndex.md', 'Todas las fases')}\n\nInventario documental del 29/11/2026. Se conservan los informes originales, incluso cuando un informe posterior corrige su estado o sus resultados.\n`;
  for (const [group, files] of groups) {
    index += '\n## ' + group + '\n\n' + files.map(p => '- ' + link(folder, p, p.slice(folder.length + 1))).join('\n') + '\n';
  }
  write(folder + '/Index.md', index);
  listings.push({phase: n, title: name, overview: folder + '/PhaseSummary.md', index: folder + '/Index.md', documents: docs.length, recommended: entries});
}
write('Docs/PhaseIndex.md', '# Edrath — documentación por fase\n\n29/11/2026. Índices y síntesis de navegación; los originales y sus evidencias se conservan. El estado autorizado corresponde al [maestro vigente](DevelopmentRoadmap/DefinitiveMasterChecklist.md) y al [estado central](DevelopmentRoadmap/CurrentTaskState.json). No se declara un nuevo cierre de fases.\n\n| Fase | Informe principal | Índice | Informes/galerías conservados |\n|---|---|---|---|\n' + listings.map(r => `| ${r.phase} — ${r.title} | [Resumen](Phase${r.phase}/PhaseSummary.md) | [Índice](Phase${r.phase}/Index.md) | ${r.documents} |`).join('\n') + '\n\n[Informe de limpieza y espacio recuperado](DevelopmentRoadmap/StorageCleanup_20261129_01/CleanupReport.md). Las capturas y comparaciones no se eliminan. La compresión NTFS de registros mantiene rutas, enlaces y contenido.\n');
fs.writeFileSync(path.join(root, audit, 'PhaseNavigation.json'), JSON.stringify({utc: new Date().toISOString(), outputs, phases: listings, phaseStatusChanged: false}, null, 2));
console.log(JSON.stringify({created: outputs.length, phases: listings.map(r => ({phase: r.phase, documents: r.documents}))}));
