const fs = require('node:fs'), path = require('node:path'), crypto = require('node:crypto');
const root = path.resolve(__dirname, '../..');
const folder = 'Docs/DevelopmentRoadmap/SafeCleanup_20261202_01';
const audit = path.join(root, folder);
const verificationPath = 'Docs/DevelopmentRoadmap/EvidenceDedup_20261202_02/Verification.json';
const v = JSON.parse(fs.readFileSync(path.join(root, verificationPath), 'utf8'));
if (!v.passed || v.consolidated !== 616 || v.missing.length || v.changedProtected.length)
  throw Error('Verified consolidation required');
const backup = '.phase-backups/SafeCleanupBefore_20261202_01';
const log = 'Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md';
const saved = path.join(root, backup, log);
if (fs.existsSync(saved) || fs.existsSync(path.join(audit,'CleanupReport.md')))
  throw Error('Preserve previous finalization');
fs.mkdirSync(path.dirname(saved), {recursive:true});
fs.copyFileSync(path.join(root, log), saved);
const hash = p => crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
fs.writeFileSync(path.join(root, backup, 'Manifest.json'), JSON.stringify({
  scope:'Usage log before append; no game/asset/build/backup payload changes',
  files:[{path:log, sha256:hash(saved)}]
},null,2), {flag:'wx'});
const result = {
  dateLocal:'2026-12-02', originalPathsRemoved:0, imagesConsolidated:v.consolidated,
  redundantIndependentBodiesBytes:v.redundantBodiesBytes, verifiedCanonicalGroups:v.canonicalGroupsChecked,
  allPathsRetained:v.allOriginalPathsRetained, hashVerificationPassed:v.passed,
  freeBytesObserved:fs.statfsSync(root).bavail * fs.statfsSync(root).bsize,
  failedInitialRun:{consolidated:0,skipped:616,cause:'Python and Node report different NTFS device identifiers; unchanged guard rejected all candidates.',
    evidence:'Docs/DevelopmentRoadmap/EvidenceDedup_20261202_01/Journal.jsonl'},
  blockedRemoval:{path:'.phase-tools/blender-4.5.15-windows-x64.zip',bytes:398649826,removed:false,
    reason:'Automatic review rejected PowerShell Remove-Item before CreateProcess: blocked by policy. No alternate deletion attempted.',
    verification:'5524 extracted files matched ZIP sizes/CRC32; Blender executable retained.'},
  excluded:'All 298 previously blocked image deletion targets; all builds, backups, source assets, editable documents and images modified within 48 hours.',
  gameTests:'Not run; identical historical evidence content only. Unity/gameplay changes remain pending.',
  skill:'art-asset-registry; SKILL.md, ledger-schema.md and workflow.md read. Registry paths/hashes/content preserved, no new art or approval.',
  verification:verificationPath
};
fs.writeFileSync(path.join(audit,'Result.json'), JSON.stringify(result,null,2), {flag:'wx'});
const report = `# Limpieza segura — 2 de diciembre de 2026

Se retiraron **597.931.401 bytes de cuerpos duplicados** correspondientes a **616 imágenes históricas**, conservando cada ruta y su contenido mediante enlaces físicos NTFS. No se eliminaron rutas de documentos, imágenes ni recursos del juego. No confundir bytes redundantes con ahorro físico neto: la compresión y actividad simultánea de Windows afectan la medición. Espacio libre observado al finalizar: **${(result.freeBytesObserved/1e9).toFixed(3)} GB**.

## Verificación ejecutada

- Survey: 29.852 archivos considerados, 4.638 cuerpos comprobados, 857 grupos duplicados (875.332.370 bytes extra lógicos antes de filtros).
- Selección final: PNG históricos de Docs con más de 48 horas, cuerpos independientes de un enlace, descartando los 298 destinos bloqueados anteriormente. No se ejecutó un nuevo borrado de esos destinos.
- Primera aplicación: 0 consolidados / 616 omitidos. Python reporta un identificador de volumen distinto al de Node; las guardas rechazaron el plan antes de cambiar archivos. Se conserva el diario original.
- Plan corregido a la representación del ejecutor existente; la obligación de SHA256 no cambia. Repetición: 616 consolidados / 0 omitidos.
- Verificación independiente posterior: 514 grupos canónicos por SHA256, identidad de volumen/inode y todas las rutas. 0 fallos, 0 ausentes, 0 archivos protegidos alterados. Se comprobó GDD, maestro, estado, UsageLog anterior, AGENTS y ledger antes del cierre documental.
- No se ejecutaron pruebas Unity: no se cambiaron Assets, escenas, comportamiento ni contenido visual. La tarea de ropa, agarres, animaciones, audio final y voces sigue pendiente.

## Borrado bloqueado

Se comprobó el ZIP de Blender contra los 5.524 archivos extraídos: tamaños y CRC32 coincidentes, cero archivos ausentes o distintos. Su borrado mediante Remove-Item fue rechazado por la revisión automática con «blocked by policy», antes de iniciar PowerShell. **El ZIP permanece presente; 0 bytes retirados por ese borrado.** No se intentó otra herramienta para eliminarlo.

Si el usuario decide retirarlo manualmente, el único archivo identificado en esta operación es:

~~~text
C:\\Users\\Kevin\\EDRARH\\.phase-tools\\blender-4.5.15-windows-x64.zip
~~~

Conservar la carpeta extraída del mismo nombre. Ese ZIP ocupa 398.649.826 bytes lógicos. No se retiraron builds, respaldos, GDD, resultados únicos, recursos aprobados ni archivos personales fuera del proyecto.

## Edición futura y recuperación

El contenido histórico sigue accesible en todas sus rutas. Antes de editar una imagen enlazada, separarla con la herramienta existente:

~~~powershell
node Tools/Storage/DetachHistoricalEvidence.cjs 'Docs/ruta/de/la/imagen.png'
~~~

La separación necesita espacio para la copia. Las nuevas pruebas deben continuar usando identificadores y rutas nuevos. No se considera este ahorro suficiente para una nueva build de Unity.

## Evidencias y herramientas

- [Resultado](Result.json), [survey](DuplicateSurvey.json), [rechazo de borrado](BlockedInstallerRemoval.json).
- [Plan/ejecución verificada](../EvidenceDedup_20261202_02/Verification.json), [fallo inicial](../EvidenceDedup_20261202_01/Execution.json).
- Tools/Storage/ScanSafeCleanup_20261202.py (solo inventario), PrepareSafeConsolidation_20261202.py (plan), NormalizeSafePlan_20261202.cjs (adaptación de metadatos), FinishSafeCleanup_20261202.cjs (cierre). Reutilizado ConsolidateHistoricalEvidence.cjs sin modificar.
- Skill art-asset-registry aplicada para conservar referencias, hashes e identidad del registro; no se generó ni aprobó arte. Respaldo del UsageLog previo: ${backup}/Manifest.json. El estado de fases no cambia.
`;
fs.writeFileSync(path.join(audit,'CleanupReport.md'),report,{flag:'wx'});
fs.appendFileSync(path.join(root,log),`\n\n## 2026-12-02 — Limpieza segura de duplicados históricos\n\nSolicitud: retirar documentos/imágenes innecesarios. Skill art-asset-registry aplicada; leídos SKILL.md, ledger-schema.md y workflow.md. Reutilizado ejecutor local de consolidación: 616 cuerpos PNG idénticos retirados (597.931.401 bytes redundantes), todas las rutas conservadas; verificación SHA256/identidad de 514 grupos, cero ausencias/cambios protegidos. Fallo inicial de representación de volumen (0 cambios/616 omitidos), corregido y repetido sin debilitar hash. Borrado del ZIP Blender rechazado por revisión automática; no se reintentó por otra herramienta. Excluidos los 298 destinos bloqueados previos, recursos, builds, respaldos y archivos recientes/editables. Sin pruebas Unity por contenido histórico idéntico; no cierre/inicio de fases. [Informe](../SafeCleanup_20261202_01/CleanupReport.md). Respaldo del log: ${backup}/Manifest.json.\n`);
console.log(JSON.stringify({report:folder+'/CleanupReport.md',...result}));
