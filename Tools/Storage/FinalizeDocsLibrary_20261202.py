"""Publish the completed relocation report; does not retire project content."""
import json,hashlib,shutil,time,os
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2];USB=Path('D:/EdrathLibrary');OP=USB/'Operations/docs-builds-transfer-20261202-02';DOCS=ROOT/'Docs';PACK=USB/'Packs/project-docs-live-20261202-02'
def load(p):return json.loads(Path(p).read_text(encoding='utf-8-sig'))
def save(p,j):Path(p).write_text(json.dumps(j,ensure_ascii=False,indent=2),encoding='utf-8')
def sha(p):
 h=hashlib.sha256()
 with Path(p).open('rb') as s:
  for b in iter(lambda:s.read(1048576),b''):h.update(b)
 return h.hexdigest()
retire=load(OP/'RetirementResult.json');protected=load(OP/'ProtectedAfter.json');assert retire['success'] and protected['success']
assert not (OP/'FinalVerification.json').exists(),'Finalization already published'
plan=load(OP/'Plan.json');m=load(PACK/'Manifest.json');bm=load(USB/'Packs/old-builds-transfer-20261202-02/Manifest.json')
shutil.copyfile(PACK/'Manifest.json',OP/'DocsManifest.AtRetirement.json')
mutable=['Docs/DevelopmentRoadmap/CurrentTaskState.json','Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md','Docs/ExternalLibrary/README.md','Docs/ExternalLibrary/index.html','Docs/ExternalLibrary/Catalog.json','Docs/ExternalLibrary/FullFileIndex.json.gz']
snapshots=[]
for row in m['files']:
 if row['originalPath'] not in mutable or row['storage']!='file':continue
 src=USB/row['usbPath'];dest=OP/'BeforeFinalMetadata'/row['originalPath'];dest.parent.mkdir(parents=True,exist_ok=True);assert not dest.exists()
 shutil.copyfile(src,dest);assert sha(dest)==row['sha256'],'Control snapshot mismatch'
 row['liveUsbPath']='Project/'+row['originalPath'];row['usbPath']=dest.relative_to(USB).as_posix();row['kind']='pre-transfer-control-snapshot';snapshots.append(row['originalPath'])
m['controlSnapshotsPreservedUtc']=time.strftime('%Y-%m-%dT%H:%M:%SZ',time.gmtime());save(PACK/'Manifest.json',m)
reportdir=DOCS/'ExternalLibrary/Transfer_20261202_02';reportdir.mkdir(exist_ok=True)
latest=ROOT/'Builds/Windows'/plan['keepBuild']/'Edrath.exe';assert latest.is_file()
remaining=[p.name for p in (ROOT/'Builds/Windows').iterdir() if p.is_dir()];assert remaining==[plan['keepBuild']]
assert not (ROOT/'Docs.local-retirement-20261202-02').exists()
gdd=[]
for row in m['files']:
 if 'GDD' in row['originalPath'] and row['originalPath'].endswith('readonly.txt') or row['originalPath'].endswith('DefinitiveMasterChecklist.md') or row['originalPath'].endswith('Checklist_Maestro_Definitivo_20261108.original.txt'):
  if row['storage']=='file' and (ROOT/row['originalPath']).exists():assert sha(ROOT/row['originalPath'])==row['sha256'];gdd.append(row['originalPath'])
copied=[]
for source,target in [('ServeExternalLibrary.py','ServeExternalLibrary.py'),('PortableLibraryLauncher.ps1','OpenLibrary.ps1'),('StopExternalLibrary.ps1','StopLibrary.ps1')]:
 src=ROOT/'Tools/Storage'/source;dest=USB/target
 if dest.exists():assert sha(dest)==sha(src),'Existing library tool differs'
 else:shutil.copyfile(src,dest)
 copied.append(target)
(USB/'AbrirBiblioteca.cmd').write_text('@echo off\r\npowershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0OpenLibrary.ps1"\r\n',encoding='ascii')
(USB/'CerrarBiblioteca.cmd').write_text('@echo off\r\npowershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0StopLibrary.ps1"\r\n',encoding='ascii')
statepath=DOCS/'DevelopmentRoadmap/CurrentTaskState.json';state=load(statepath)
state['externalLibrary20261202_02']=dict(dateLocal='2026-12-02',status='Documentation externally relocated; historical builds archived and verified; local originals retired',libraryId='2d561e7f-6452-4464-bb90-c9f63cf8a0e1',libraryRoot='D:/EdrathLibrary',docsRoot='D:/EdrathLibrary/Project/Docs',workspaceDocs='Docs is a junction to the external documentation tree; ZIP evidence is read through the local viewer or individually restored into the external tree',docsFiles=len(m['files']),buildFiles=len(bm['files']),retiredFiles=retire['removed'],logicalBytesRetired=retire['logicalBytes'],retainedBuild='Builds/Windows/'+plan['keepBuild'],docsPack=m['id'],buildPack=bm['id'],viewer='D:/EdrathLibrary/AbrirBiblioteca.cmd',reconnect='Tools/Storage/ReconnectExternalDocs.ps1',report='Docs/ExternalLibrary/Transfer_20261202_02/ArchiveReport.md',verification='Docs/ExternalLibrary/Transfer_20261202_02/FinalVerification.json',phaseClosed=False)
if 'cumulativeScenarioDirective' in state:
 state['cumulativeScenarioDirective']['acceptedProtectedBuildStorage']=dict(status='Archived externally by explicit user instruction to retain only the latest local build',pack=bm['id'],originalPath=state['cumulativeScenarioDirective'].get('acceptedProtectedBuild'),localRetainedBuild='Builds/Windows/'+plan['keepBuild'],restoreTool='Tools/Storage/ExternalLibrary.cjs restore-folder')
save(statepath,state)
guide='''# Biblioteca externa de Edrath

2 de diciembre de 2026. La documentación vive en `D:/EdrathLibrary/Project/Docs`. `Docs` en el proyecto es un enlace de directorio; no es otra copia local. Se conserva localmente una sola build completa, `edrath-f9-cumulative-20261201-04`.

Abrir `D:/EdrathLibrary/AbrirBiblioteca.cmd` para buscar y leer documentos y galerías. El visor solo lee, escucha en `127.0.0.1:8766` y sirve las imágenes directamente desde los ZIP verificados. Reutiliza Python ya instalado; no instala paquetes ni utiliza servicios externos. El HTML abierto como archivo puede carecer de imágenes empaquetadas: usar el visor para las galerías.

Los archivos ZIP conservan bytes originales, rutas, miembros y SHA-256. Los duplicados idénticos comparten almacenamiento, conservando sus rutas independientes de recuperación. Los documentos de texto y páginas de consulta están disponibles directamente en el árbol externo. La evidencia binaria no siempre existe como archivo suelto.

Codex puede usar `node Tools/Storage/ExternalLibrary.cjs search palabra` y `node Tools/Storage/ExternalLibrary.cjs read project-docs-live-20261202-02 Docs/ruta/documento.json`. Para materializar un archivo concreto: `node Tools/Storage/ExternalLibrary.cjs restore project-docs-live-20261202-02 Docs/ruta/imagen.png`. Mediante el enlace Docs, se extrae en el pendrive, no en C. Las builds se recuperan con `restore-folder old-builds-transfer-20261202-02 Builds/Windows/nombre`; esa restauración sí ocupa espacio local y rechaza archivos distintos existentes.

Conectar el pendrive antes de consultar documentación o ejecutar herramientas que lean evidencias. Si cambia su letra, ejecutar `pwsh -NoProfile -File Tools/Storage/ReconnectExternalDocs.ps1`; verifica el UUID antes de reparar exclusivamente el enlace. El juego y su última build siguen en C. Antes de expulsar la unidad, cerrar el visor con `CerrarBiblioteca.cmd` y usar la expulsión de Windows. La biblioteca es la ubicación principal de estos documentos; no representa una segunda copia de seguridad.

Informe y recibos: `D:/EdrathLibrary/Operations/docs-builds-transfer-20261202-02`. No se modificaron Assets, paquetes, ajustes, mecánicas, partidas ni el canon. No se cerró ninguna fase.
'''
(DOCS/'ExternalLibrary/README.md').write_text(guide,encoding='utf-8');(USB/'README.md').write_text(guide,encoding='utf-8')
usage=DOCS/'DevelopmentRoadmap/ToolsLibrary/UsageLog.md'
with usage.open('a',encoding='utf-8') as f:f.write('\n\n## 2026-12-02 — Documentación externa y archivo de builds\n\nAutorización: trasladar toda la documentación y las builds antiguas al pendrive, conservar la última y retirar originales solo después de verificar. Consultados estado, maestro y matriz. Skill art-asset-registry: SKILL.md, ledger-schema.md y workflow.md, exclusivamente para conservar identidad, hashes y procedencia; sin nuevas generaciones, aprobaciones ni cambios del ledger. Copia, deduplicación exacta SHA-256, ZIP compatibles con FAT32, verificación de miembros y contenedores, retirada con PowerShell por archivo y enlace Docs al árbol externo. Visor Python de solo lectura en loopback y búsqueda/restauración existentes ampliadas. Evidencia: Docs/ExternalLibrary/Transfer_20261202_02/ArchiveReport.md; recibos completos en la carpeta Operations de la biblioteca. Los binarios empaquetados se leen por el visor o se materializan en el pendrive antes de usar herramientas que exijan archivos sueltos. Sin pruebas Unity, nueva build, cierre de fase ni aprobación visual.\n')
report=f'''# Traslado de documentación y builds históricas

2 de diciembre de 2026, America/La_Paz. Autorización: trasladar Docs y builds viejas al pendrive, conservar la última y borrar copias locales tras verificar.

## Resultado

- {len(m['files']):,} archivos de Docs, {sum(r['bytes'] for r in m['files']):,} bytes lógicos, incluida Phase9 completa.
- {len(bm['files']):,} archivos de distribuciones históricas, {sum(r['bytes'] for r in bm['files']):,} bytes lógicos. Incluye cinco builds completas anteriores y restos/documentos de {len(plan['oldBuilds'])} colecciones históricas; no son {len(plan['oldBuilds'])} builds completas nuevas.
- {retire['removed']:,} originales locales retirados; {retire['logicalBytes']:,} bytes lógicos. El espacio físico libre se registra por separado en RetirementResult.json.
- Única distribución local: Builds/Windows/{plan['keepBuild']}/Edrath.exe.
- Docs es ahora un enlace hacia D:/EdrathLibrary/Project/Docs. No queda el directorio temporal de retirada. Se conservaron el GDD y el checklist originales con sus hashes; su ubicación física es externa.

## Consulta y recuperación

Abrir AbrirBiblioteca.cmd en la raíz del pendrive. El servidor solo escucha localmente y no modifica documentos. Resuelve las imágenes y evidencias ZIP de las galerías conservando rutas virtuales. README.md documenta búsqueda, lectura directa, extracción individual al árbol externo y restauración de builds. Cerrar el visor antes de expulsar. Un pendrive único no es otra copia de seguridad de los datos retirados.

## Verificación

Plan.json fija cada ruta y tamaño. SourceHashes.jsonl registra hashes originales; las verificaciones verify-docs-Result.json y verify-builds-Result.json comprueban archivos y miembros ZIP, incluidos datos reutilizados. Antes de retirar, PowerShell vuelve a comprobar las copias externas/contendedores y los originales locales. RetireJournal-*.jsonl identifica cada retirada. No hubo borrado recursivo. ProtectedAfter.json confirma {protected['files']:,} archivos de Assets, Packages, ProjectSettings, ArtDirection y la última build sin cambios. El registro de arte no se editó ni se cambió una aprobación. La evidencia binaria empaquetada requiere el visor o extracción puntual para herramientas que exijan una ruta física.

## Reanudaciones y límites

La escritura de miles de archivos sueltos en esta unidad fue lenta; se conservó lo ya copiado y se empaquetó el resto. Una colisión del archivo temporal de progreso interrumpió una copia de build; se corrigieron los registros por proceso y se reutilizaron las partes completas. También se corrigieron la normalización UTC de fechas de PowerShell, que solo causaba comprobaciones redundantes, y la compatibilidad con manifiestos antiguos sin campo storage. Los ZIP incompletos de esos intentos se conservan en Operations/InterruptedArchives y no se publican como paquetes válidos. La deduplicación solo comparte contenidos con SHA-256 idéntico; no recomprime imágenes cambiando sus bytes. No hubo instalaciones, servicios externos, cambios de Unity, nuevas pruebas del juego, builds, cierre de fase ni aprobación artística. Caché de Unity, respaldos del proyecto, herramientas y fuentes del juego permanecen locales. Los controles y el motor no dependen de Docs durante el flujo normal, según la búsqueda de referencias en scripts de ejecución.

Los catálogos y documentos de control actualizados después de la retirada conservan sus versiones previas en BeforeFinalMetadata. DocsManifest.AtRetirement.json mantiene el manifiesto exacto usado al retirar; el manifiesto público posterior apunta a esos snapshots para conservar sus bytes originales. Los textos de trabajo actuales siguen en Project/Docs.
'''
(OP/'ArchiveReport.md').write_text(report,encoding='utf-8');(reportdir/'ArchiveReport.md').write_text(report,encoding='utf-8')
(ROOT/'BIBLIOTECA_EDRATH.md').write_text('# Biblioteca externa\n\nLa documentación está en el pendrive, mediante el enlace Docs. Abrir D:/EdrathLibrary/AbrirBiblioteca.cmd. Si cambia la letra: pwsh -NoProfile -File Tools/Storage/ReconnectExternalDocs.ps1. La última build está en Builds/Windows/'+plan['keepBuild']+'/Edrath.exe. Informe: Docs/ExternalLibrary/Transfer_20261202_02/ArchiveReport.md.\n',encoding='utf-8')
result=dict(success=True,utc=time.strftime('%Y-%m-%dT%H:%M:%SZ',time.gmtime()),retirement=retire,protected=protected,authoritativeDocumentsUnchanged=gdd,metadataSnapshots=snapshots,docsManifestAtRetirementSha256=sha(OP/'DocsManifest.AtRetirement.json'),publicDocsManifestSha256=sha(PACK/'Manifest.json'),remainingBuildDirectories=remaining,gameTestsRun=False,phaseClosed=False)
save(OP/'FinalVerification.json',result);save(reportdir/'FinalVerification.json',result)
notes=USB/'Packs/library-operation-notes-20261202-02';notes.mkdir(exist_ok=False)
noteFiles=[]
for p in [reportdir/'ArchiveReport.md',reportdir/'FinalVerification.json',DOCS/'ExternalLibrary/README.md']:
 text=p.read_text(encoding='utf-8') if p.suffix=='.md' else ''
 noteFiles.append(dict(originalPath=p.relative_to(ROOT).as_posix(),usbPath=p.resolve().relative_to(USB).as_posix(),storage='file',bytes=p.stat().st_size,sha256=sha(p),title=p.stem,text=text,kind='library-operation-report'))
save(notes/'Manifest.json',dict(schema=2,id=notes.name,format='verified-files-and-zip',archives=[],files=noteFiles,sourceFolder='External library operation notes',verifiedUtc=result['utc'],localOriginalsRetained=False))
rootReport=USB/'ArchiveReport.md'
if rootReport.exists():shutil.copyfile(rootReport,OP/'RootArchiveReport.before.md')
rootReport.write_text('# Biblioteca externa actual\n\n[Informe del traslado de Docs y builds](Operations/docs-builds-transfer-20261202-02/ArchiveReport.md). Abrir AbrirBiblioteca.cmd para consultar galerías con imágenes empaquetadas.\n',encoding='utf-8')
print(json.dumps(dict(success=True,retired=retire['removed'],logicalBytes=retire['logicalBytes'],retainedBuild=plan['keepBuild'])),flush=True)
