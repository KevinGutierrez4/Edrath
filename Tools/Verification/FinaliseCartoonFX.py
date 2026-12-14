"""Write the final report only from completed, passing runs and preserved source hashes."""
from pathlib import Path
import hashlib
import json
import statistics
import xml.etree.ElementTree as ET
from datetime import datetime, timezone

ROOT=Path(__file__).resolve().parents[2]
BASE=ROOT/'Docs/Phase4/Evidence/CartoonFXSelection'
EDIT='cfx-edit-20261112-05'
PLAY='cfx-play-20261112-03'
CAPTURE='cfx-capture-20261112-02'
PERF='cfx-measure-20261112-01'

def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def load(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def result(name):
    r=load(BASE/(name+'.json'))
    if r['runId']!=name or not r['success']:raise RuntimeError('Run did not pass: '+name)
    return r
def test(name):
    result(name)
    r=ET.parse(BASE/(name+'.xml')).getroot()
    if r.get('failed')!='0' or int(r.get('passed','0'))==0:raise RuntimeError('Invalid XML: '+name)
    return {k:r.get(k) for k in ('total','passed','failed','skipped','inconclusive','start-time','end-time')}

def main():
    edit,play=test(EDIT),test(PLAY);result(CAPTURE);result(PERF)
    package=load(BASE/'PackageInventory.json');catalogue=load(BASE/'Selection.json');audit=load(BASE/'PrefabAudit.json');metrics=load(BASE/CAPTURE/'Metrics.json');perf=load(BASE/PERF/'Performance.json')
    originals=load(BASE/'ProtectedSnapshot.json');changed=[r['path'] for r in originals if not (ROOT/r['path']).exists() or sha(ROOT/r['path'])!=r['sha256']]
    if changed:raise RuntimeError('Review changed original resources before finalising: '+str(changed))
    vendor=[];metadata=[]
    for row in package['assets']:
        if not row['imported']:continue
        p=ROOT/row['path']
        if row.get('bytes',0)>0:
            if not p.exists() or sha(p)!=row['sha256']:raise RuntimeError('Vendor payload changed: '+row['path'])
            vendor.append(row['path'])
        meta=Path(str(p)+'.meta')
        if not meta.exists():raise RuntimeError('Missing vendor metadata: '+str(meta))
        if sha(meta)!=row['sha256.meta']:metadata.append(row['path']+'.meta')
    known={r['path'] for r in originals};new=[]
    for name in ('Assets','Packages','ProjectSettings'):
        for p in sorted((ROOT/name).rglob('*')):
            if p.is_file() and p.relative_to(ROOT).as_posix() not in known:new.append(p.relative_to(ROOT).as_posix())
    selected=[e for e in catalogue['entries'] if e['selected']];discarded=[e for e in catalogue['entries'] if not e['selected']]
    shots=list((BASE/CAPTURE).glob('*.png'))
    if len(shots)!=161 or len(metrics['effects'])!=65:raise RuntimeError('Incomplete capture evidence')
    if len(perf['windows'])!=12 or any(w['frames']!=90 for w in perf['windows']):raise RuntimeError('Incomplete measurement windows')
    accepted={'utc':datetime.now(timezone.utc).isoformat(),'scope':'F4 sixth improvement, stage 1: isolated review only','unity':'6000.5.5f1','urp':'17.5.0','edition':catalogue['edition'],'packageSha256':package['packageSha256'],'tests':{EDIT:edit,PLAY:play},'captureRun':CAPTURE,'performanceRun':PERF,'captures':len(shots),'catalogue':65,'candidates':24,'notSelected':41,'unchangedOriginalProjectResources':len(originals),'unchangedVendorPayloads':len(vendor),'unchangedVendorPrefabs':65,'vendorMetadataReserialisedByUnity':metadata,'changedOriginalProjectResources':changed,'newProjectFiles':new,'artisticApproval':'pending human review','combatIntegration':False,'phase4':'open','phase2':'unchanged and open','phase5':'not started'}
    accepted['browserQA']=load(BASE/'BrowserFunctionalQA.json')
    if accepted['browserQA']['failed'] or accepted['browserQA']['passed']!=9:raise RuntimeError('Browser checks incomplete')
    accepted['previousBuildDLLsUnchanged']=load(BASE/'PreviousBuildPreservation.json')
    if not all(accepted['previousBuildDLLsUnchanged'].values()):raise RuntimeError('Prior build mismatch')
    (BASE/'Acceptance-01.json').write_text(json.dumps(accepted,ensure_ascii=False,indent=2),encoding='utf-8')
    lines=['# Cartoon FX Remaster — selección y galería de Fase 4', '', '2026-11-12 · Etapa 1 completada técnicamente. **Fase 4 abierta; Fase 2 abierta y sin cambios; Fase 5 sin iniciar. Aceptación artística pendiente.**', '',
           'Instalada la edición **Cartoon FX Remaster Free R 1.5.1**, adquirida y descargada por el usuario desde su cuenta. No es la edición comercial completa. Se inventariaron los 65 prefabs y se prepararon 24 candidatos propios; los otros 41 se conservan y pueden verse en el catálogo completo. Ningún efecto se integra todavía en el combate.', '',
           '## Probar y revisar', '', '1. Abrir [la galería HTML local](CartoonFXGallery/index.html): filtros, cinco momentos por candidato, original/adaptación, parámetros y notas locales exportables. No necesita servidor ni descarga recursos externos.',
           '2. En Unity abrir `Assets/CartoonFXGallery/Scenes/CartoonFXSelectionGallery.unity` y pulsar Play. Seleccionar efectos en el lateral; alternar selección/catálogo completo; pulsar Categoría para recorrer filtros. Usar Pausar/Reanudar, Reiniciar, Bucle y los deslizadores de escala, emisión y RGB.',
           '3. La escala del deslizador multiplica el valor base del candidato; la barra informa la escala relativa resultante. Emisión limita la emisión, no constituye una animación nueva ni una ventana de daño. Los ajustes de la interfaz son temporales y no reescriben prefabs.',
           '4. Las cámaras nuevas pertenecen exclusivamente a la galería: dos vistas con la misma óptica y capas aisladas, y una cámara de pantalla que solo limpia el fondo para abrir la escena por sí sola. Referencia estática del sprite de enemigo existente normalizada a 1,65 m. No se instancia su IA, vida, ataques ni animaciones. No iniciar la demostración de combate para esta revisión.', '',
           '## Paquete, dependencias y licencia', '',
           '- [Ficha oficial gratuita](https://assetstore.unity.com/packages/vfx/particles/cartoon-fx-remaster-free-109565). Versión confirmada también por el readme del archivo descargado, diciembre de 2025. SHA256 del archivo: `'+package['packageSha256']+'`.',
           '- Inventario de archivo: 522 entradas, 65 prefabs, 195 materiales, 160 PNG, 13 FBX, 16 assets, cuatro `.cfxrshader`, cinco includes, 18 scripts y recursos auxiliares. [Listado íntegro con GUID, hashes y exclusiones](Evidence/CartoonFXSelection/PackageInventory.json).',
           '- Se incorporaron 476 entradas del núcleo (926 archivos contando metadatos y directorios). Quedaron fuera 46 entradas: demo del fabricante y Kino Bloom de la demo, bienvenida, comprobador de migración que puede eliminar archivos y paquete legacy anidado. No se expandió legacy ni se añadieron paquetes UPM, programas, cuentas o dependencias externas.',
           '- Componentes de ejecución `CFXRRuntime`, utilidades de editor `CFXREditor` e importador de shaders seleccionan URP automáticamente. Shuriken CPU, mallas/texturas y cuatro shaders propios; no requiere VFX Graph. No se modificó `Packages/manifest.json`, URP, Cinemachine, GraphicsSettings ni shaders originales.',
           '- [Standard Unity Asset Store EULA](https://unity.com/legal/as-terms), apéndice 1 §§2.2–2.3. El readme de Free confirma uso comercial sujeto a esa licencia; gratuito no equivale a dominio público. Se conserva atribución del fabricante. Recursos fuente y variantes son locales; no se publicó la galería ni se distribuyó el paquete como biblioteca independiente. Esta revisión no certifica licencias de otras personas/equipos ni permite redistribuir fuentes por separado.', '',
           '## Selección propuesta', '', 'Escala respecto al prefab fuente; emisión en segundos. Colores, opacidad, vida/densidad y materiales propios contienen el brillo y la saturación. Los candidatos conservan la silueta original; no se ha convertido la biblioteca HD en Pixel Art ni creado animaciones del protagonista.', '',
           '| Candidato / uso | Original | Escala | Emisión |', '|---|---|---:|---:|']
    for e in selected:lines.append(f"| {e['title']} — {e['use']} | {Path(e['sourcePath']).stem} | {e['scale']:.2f} | {e['duration']:.2f} |")
    lines+=['', 'Los detalles exactos RGB/opacidad y referencias están en [Selection.json](Evidence/CartoonFXSelection/Selection.json). Cada variante y sus materiales están separados del fabricante. Se limita cada sistema a 40 partículas, cada ráfaga a 12 y se reduce emisión continua; las vidas constantes se acotan a 0,9 veces la ventana. Los límites totales varían según la cantidad de sistemas del efecto. La galería no es un pool para el combate.', '',
            '## Efectos no seleccionados', '', 'Descarte provisional, no eliminación. [Inventario CSV con materiales, shaders y motivo por prefab](Evidence/CartoonFXSelection/Inventory.csv).', '', '| Prefab | Categoría | Motivo |','|---|---|---|']
    for e in discarded:lines.append(f"| {Path(e['sourcePath']).stem} | {e['category']} | {e['reason']} |")
    lines+=['', '## Pruebas ejecutadas', '', f"- EditMode final **{edit['passed']}/{edit['total']}**, {edit['failed']} fallidas: cuatro comprobaciones nuevas y 15 de regresión de enemigos. [XML]({f'Evidence/CartoonFXSelection/{EDIT}.xml'}).",f"- PlayMode final **{play['passed']}/{play['total']}**, {play['failed']} fallidas: interfaz/selección, pausa real/reanudación/reinicio, emisión de todos los candidatos y liberación de instancias, captura real de la interfaz fuera de pantalla. [XML]({f'Evidence/CartoonFXSelection/{PLAY}.xml'}).",f'- Captura final de **65/65 efectos**, **161 PNG**: cinco momentos por cada uno de los 24 candidatos y uno de los 41 no seleccionados. [Métricas]({f"Evidence/CartoonFXSelection/{CAPTURE}/Metrics.json"}). No es una aprobación estética automática.', '- Se inspeccionaron capturas de la interfaz y comparativas durante el trabajo; la aceptación del aspecto, naturalidad y lectura corresponde al usuario. Las pruebas no activan ni enfocan la ventana de Unity.',
            '- Compatibilidad técnica comprobada en el Editor real Unity6000.5.5f1 y URP17.5.0: instanciación, emisión y renderización de los 65 prefabs; shaders de candidatos soportados y sin errores en la comprobación. No se ejecutó un nuevo recorrido de los cuatro encuentros o del jefe porque esta etapa no se integra en combate. Tampoco se generó una nueva build Windows; builds anteriores conservadas.', '',
            '## Rendimiento y sobreposición', '', 'Instrumento: Editor URP fuera de pantalla, simulación fija 1/60, render de 768×512, escritorio compartido. Se registró catálogo real de contadores. Tres ventanas por situación, 30 iteraciones de calentamiento y 90 medidas por ventana; efectos se reinician periódicamente para mantener actividad. Las imágenes se codifican fuera de estas ventanas. [Datos completos](Evidence/CartoonFXSelection/'+PERF+'/Performance.json) y [carga de procesos](Evidence/CartoonFXSelection/ProcessLoad-before.json).', '',
            '**El cronómetro mide CPU de simulación y envío síncrono de render; no GPU, FPS del juego ni coste aislado en una máquina de destino.** La actividad del escritorio y la variación de ventanas impiden convertir esto en un presupuesto de combate certificado. No se detenieron aplicaciones del usuario.', '', '| Instancias | Mediana de medianas CPU (ms) | Mediana p95 (ms) | Máxima observada (ms) | Pico de partículas |','|---:|---:|---:|---:|---:|']
    for n in (0,1,8,16):
        ws=[w for w in perf['windows'] if w['instances']==n]
        lines.append(f"| {n} | {statistics.median(w['medianMs'] for w in ws):.3f} | {statistics.median(w['p95Ms'] for w in ws):.3f} | {max(w['maxMs'] for w in ws):.3f} | {max(w['peakParticles'] for w in ws)} |")
    lines+=['', 'Sobreposición geométrica: se rasterizaron las partículas adaptadas a los **0,20 s** en un buffer flotante aditivo, sin textura/descartes alfa ni profundidad. Es una presión de relleno potencial: cuenta superficies de la malla, incluyendo regiones transparentes, y no reproduce el coste del shader original. Un cero en esa muestra no demuestra ausencia de coste en otros momentos. [Método y valores](Evidence/CartoonFXSelection/'+CAPTURE+'/Metrics.json).', '',
            '## Fallos encontrados y correcciones', '',
            '- La importación nativa de los dos archivos filtrados emitió eventos de finalización pero no creó recursos. Se conservaron los fallos y se usó extracción verificada del núcleo autorizado, preservando payloads y metadatos, seguida de AssetDatabase.Refresh. No se extrajo todo sin comprobar rutas ni se sobrescribieron assets existentes.',
            '- El constructor inicial no pudo crear una escena aditiva con Untitled sin guardar. El intento de guardado desde preview scene tampoco era válido. Se preservó la escena sin título (Main Camera/Directional Light) como `Assets/CartoonFXGallery/WorkspaceSnapshot/EditorUntitled_beforegallery.unity`; la galería se guardó como escena normal aparte. Las pruebas/capturas posteriores usan su escena o una preview scene sin cambiar escenas originales.',
            '- Dos primeras regresiones EditMode: 18/19 por huecos de materiales no usados (estelas desactivadas y partículas portadoras de tamaño cero). Se corrigió la prueba para exigir materiales a los slots usados; sin rellenar ni alterar los prefabs originales. Final 19/19.',
            '- Primera captura: 120 imágenes de candidatos antes de fallar al entrar en no seleccionados. Un `??` sobre una referencia Unity serializada nula no aplicaba su semántica de null; sustituido por comprobación explícita. Primera evidencia conservada; captura final completa.',
            '- Inspección de imágenes: candidatos demasiado pequeños/tenues. Se aumentó legibilidad de veneno, muerte, bloqueo, chispas, cruce de estoque y presagio; opacidad a 0,90 y multiplicador HDR limitado sin oscurecer materiales que no lo usaban. Corregida doble aplicación del tinte por defecto en la interfaz. Originales intactos y respaldo de candidatos antes del ajuste.', '',
            '## Archivos, respaldo y límites', '',
            '- Nuevos: `Assets/JMO Assets/Cartoon FX Remaster/` (núcleo importado), `Assets/CartoonFXGallery/Runtime`, `Editor`, `Tests`, `Data`, `Variants`, `Materials`, `Scenes` y copia de Untitled. [Listado de recursos nuevos y acta](Evidence/CartoonFXSelection/Acceptance-01.json). Herramientas locales en `Tools/Verification/*CartoonFX*`.',
            '- Documentación: este informe, galería HTML, evidencia, registro de herramientas y apéndice de ImplementationReport.md. Ledger artístico añadido sin aprobar efectos.',
            '- Respaldo previo: `.phase-backups/CartoonFXGallery_Before_20261112_01/Manifest.json`, **2.464 archivos** verificados. Respaldo adicional de candidatos antes del ajuste y copia de la escena de galería en `BeforeLegibilityTuning`.',
            f'- **{len(originals)} recursos originales del proyecto idénticos**, incluidos escenas, armas, protagonista, IA, enemigos, Packages y ProjectSettings. **{len(vendor)} payloads importados idénticos al paquete**, incluidos sus 65 prefabs. Metadatos reserializados automáticamente por Unity: {len(metadata)}; GUID y recursos fuente se conservan. No se retiró contenido existente.',
            '- Para restaurar el trabajo del proyecto, usar los manifiestos y copias verificadas; los recursos de esta etapa son nuevos y sus rutas están en el acta. No ejecutar una restauración masiva sobre ediciones posteriores de otras instancias.',
            '- Pendiente: aceptación artística humana (especialmente formas de calavera/cómic, suavidad HD frente al Pixel Art y brillo), visibilidad con fondos/iluminaciones reales, presupuesto GPU/CPU en build de destino e integración futura autorizada. Esta galería no certifica rendimiento en los cuatro encuentros, sincronización de daño ni balance. No se han integrado efectos en armas, enemigos, jefe o ataques.', '',
            '**Fase 4 permanece abierta. Fase 2 conserva su estado. Fase 5 no se inicia.**','']
    lines+=['## Validación de la revisión HTML y conservación adicional','',
            '- Chrome headless, perfil temporal separado y sin activar ventanas: **9/9 comprobaciones**, catálogo 24/65/41, categoría, búsqueda de los cuatro candidatos de bastón, cambio de momento, URL local de PNG, escritura de notas y presencia del manejador de exportación. No se ensayó la descarga del archivo exportado. [Resultado](Evidence/CartoonFXSelection/BrowserFunctionalQA.json) y [captura inspeccionada](Evidence/CartoonFXSelection/HTML-1600x1400.png).',
            '- El primer ejecutor DOM quedó esperando la decodificación de una imagen lazy y no produjo veredicto; evidencia inicial conservada. La verificación final comprueba la navegación y las rutas, complementada por la captura real de Chrome y las imágenes de Unity; no se presentó esa espera como una prueba aprobada.',
            '- Los tres shaders referenciados por los 65 prefabs son Ubershader, Procedural Ring y Procedural Glow; todos soportados en el ensayo. El cuarto shader importado, Distortion, no está referenciado por estos prefabs y no se certifica un caso que lo use. No se activaron texturas opacas ni postprocesado global para forzarlo.',
            '- Máximo observado por candidato en los cinco momentos: 48 partículas; máxima sobreposición geométrica espacial a 0,20 s: 15 superficies. Son muestras, no máximos temporales garantizados. La prueba sostenida de 16 instancias alcanzó 216 partículas; tiene picos de CPU no atribuidos y no aprueba un presupuesto de FPS.',
            '- Ambos DLL del juego de la build anterior de coordinación coinciden con el acta anterior: Edrath.Enemies y Edrath.Runtime. [Comparación](Evidence/CartoonFXSelection/PreviousBuildPreservation.json).',
            '- Nuevo `.gitignore` limitado a la biblioteca adquirida y sus respaldos de esta etapa, para mantener los recursos de terceros fuera de Git. No se reorganizó el repositorio del directorio personal, ni se tocaron historia, remotos o autenticaciones.',
            '- Registros artísticos nuevos validados al insertar, con hashes y procedencia. Estado candidato/diagnóstico, nunca aprobado automáticamente. Se preserva el historial previo sin reescribirlo.','']
    (ROOT/'Docs/Phase4/CartoonFXRemasterSelectionReport.md').write_text('\n'.join(lines),encoding='utf-8')
    print(json.dumps({'report':'Docs/Phase4/CartoonFXRemasterSelectionReport.md','unchangedOriginals':len(originals),'unchangedVendorPayloads':len(vendor),'newProjectFiles':len(new),'metadataReimported':len(metadata),'edit':edit,'play':play},ensure_ascii=False))

if __name__=='__main__':main()
