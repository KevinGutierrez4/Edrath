"""Final reconcile only after native library inspection, without closing the phase."""
from pathlib import Path
import datetime,hashlib,html,json,os,shutil
ROOT=Path(__file__).resolve().parents[2]
DOC=ROOT/'Docs/Phase9/TripoStudioProduction_20261125_01'
RAW=ROOT/'ArtDirection/raw/3d/VeldrathStudio_v001'
def load(p):return json.loads(p.read_text(encoding='utf-8'))
def rel(p):return Path(os.path.relpath(Path(p),DOC)).as_posix()
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
    manifest=load(DOC/'ProductionManifest.json');pointer=load(DOC/'FinalLibraryInspection.json');inspection=load(ROOT/pointer['receiptPath'])
    assert inspection['nativeExitCode']==0 and inspection['receiptRunMatches'] and inspection['receipt']['success']
    audit={r['id']:r for r in inspection['receipt']['items']};imports={}
    for p in sorted((DOC/'Unity').glob('*/native-result.json')):
        r=load(p)
        if r.get('nativeExitCode')==0 and r.get('receiptRunMatches') and r.get('receipt',{}).get('success'):
            for row in r['receipt']['items']:
                if 'source' in row:imports[row['id']]=row
    inventory=[];table=[];cards=[];sources=derived=0
    for i in manifest['items']:
        name=i['id'];row=imports[name];a=audit[name];raw=RAW/name
        if i.get('derivedFrom'):derived+=1;source_count=None
        else:
            assert load(raw/'generation-op.json')['task']['status']=='success'
            assert load(raw/'export-op.json')['task']['status']=='success'
            source_count=load(raw/'source-metrics.json')['triangles'];sources+=1
            if name in ['BridgeMainTimberSpan_v003','BridgeSecondaryStoneSpan_v002']:assert source_count==a['triangles']
        count=a['triangles'];assert 0<count<=30000
        size=' × '.join(f'{a["size"][k]:.3f}' for k in ['x','y','z'])
        table.append(f'| {name} | {i["group"]} | {source_count if source_count is not None else "local"} | {count:,} | {size} |')
        images=row['captures'];preview=f'<img loading="lazy" src="{html.escape(rel(images[0]))}" alt="{html.escape(name)}">'
        views='<details><summary>Cinco vistas Unity</summary>'+''.join(f'<img loading="lazy" src="{html.escape(rel(p))}" alt="{html.escape(name)}">' for p in images)+'</details>'
        cards.append(f'<article><h2>{html.escape(name)}</h2>{preview}<p><b>{count:,} triángulos</b> · {size} m</p><p>{html.escape(i["need"])}</p>{views}</article>')
        inventory.append({'id':name,'sourceTriangles':source_count,'unityTriangles':count,'size':a['size'],'prefab':a['prefab'],
            'derivedFrom':i.get('derivedFrom'),'cutGraphWarnings':row.get('cutGraphWarnings',0),'captures':images,'status':'candidate','humanApproved':False})
    assert sources==21 and derived==6 and len(audit)==27
    now=datetime.datetime.now(datetime.timezone.utc).isoformat()
    text=f'''# Veldrath — producción con Tripo Studio

Actualizado: {now}. **21 fuentes generadas/exportadas y seis derivados locales; 27 prefabs importados y auditados en Unity 6000.5.5f1.** Preparación de biblioteca completada. Son candidatas fuera de campaña; no se cierra Fase 9 ni se inicia Fase 10. [Galería](Gallery.html), [inventario](ProductionInventory.json), [manifiesto vigente](ProductionManifest.json).

## Puente dentro del presupuesto solicitado

El puente principal v003 tiene **25.350 triángulos reales**, tanto en GLB como en el FBX importado; 18.322 vértices importados, UV/normales completos y cero triángulos degenerados. El secundario tiene **26.218**. Ambos cumplen los 20–30 mil solicitados. El principal se generó con referencia visual del maestro, sin simplificar después los mapas normales horneados sobre otra topología.

El inicial de 15.356 fue rechazado por el usuario. v002, con 73.160 y mapas 4096², se conserva como referencia de alta resolución `unused`; no es el candidato de campaña. También se conservan las versiones anteriores del puente de piedra, acantilado y primer tablero. No se borró ningún original ni respaldo. El presupuesto es por modelo; no acredita FPS ni un número ilimitado de instancias.

## Cobertura del mapa y preparación

Se leyeron estado real, maestro, matriz, GDD v3 y métricas de la red de río/caminos. Existen seis cruces de 6 m de ancho y longitudes 38/27,5/20/27/22,5/26,5 m, río de 8 m y dos recintos. La colección cubre puentes, apoyo de ribera, baranda, pilar; muros recto/roto/portada, esquina/pilar/coronación/contrafuerte; cuatro acantilados; cuatro conjuntos de roca/raíces; tres siluetas de montaña; dos ruinas monumentales y dos elementos visuales del lado de Veldrath para su futura frontera. No introduce nombres canónicos, misiones ni acceso al siguiente continente.

Raíz de prefab a escala unidad, normalización bajo `Model`. Los muros y derivados registran medidas métricas; naturales mantienen proporción uniforme y base-centro. Las caras de corte nuevas son de unión y deben ocultarse en los encuentros. Las seis piezas locales comparten texturas/materiales de sus padres, sin generaciones remotas adicionales.

## Geometría, materiales y texturas

Todas las fuentes vigentes tienen menos de 30.000 triángulos. Se conservan GLB originales, tres mapas PBR por fuente y FBX exportados por Studio; los derivados locales se entregan como OBJ/MTL y prefabs con receta/procedencia. CliffSlope declara 21.292 en GLB y materializa 21.290 en el FBX importado: se registra esa diferencia de dos triángulos, sin inventar su causa. Su importación mantiene UV/normales y cero degenerados. UV y normales de superficies conservadas se mantienen o interpolan; las tapas nuevas tienen un material sencillo. Dos contornos ramificados de muro requirieron tapa convexa de respaldo y conservan su aviso: no se certifica una malla globalmente manifold ni un recurso de impresión.

URP/Lit usa albedo, normal y metallic/smoothness: B del empaquetado original para metálico, 1−G para suavidad. El principal conserva fuente 4096² y máximo de importación 2048; restantes fuentes 2048². Mipmaps, filtrado y Read/Write desactivado comprobados. [Auditoría final]({rel(ROOT/pointer['receiptPath'])}) incluye tamaños/formatos/residencia de texturas realmente leídos, materiales, geometría, pivotes y dependencias. No se añadieron paquetes ni programas. No se crearon MeshColliders densos ni se reemplazaron los apoyos físicos existentes.

## Inventario medido

Dimensiones X × Y × Z en metros. Unity incluye las tapas añadidas cuando corresponde.

| Pieza | Familia | Triángulos fuente | Triángulos Unity | Tamaño preparado |
|---|---|---:|---:|---|
'''+ '\n'.join(table)+f'''

## Pruebas ejecutadas y revisión

Se generaron y descargaron realmente 21 fuentes vigentes y se exportaron 21 FBX, con cabecera/atributos/hashes comprobados. Se ejecutaron importación nativa, conteo, finitud, UV, normales, material URP y cinco renders por pieza; los resultados frescos están en `Unity/*/native-result.json`. Se revisaron frente/contrafrente/cenital mediante hojas de evidencia. Son renders aislados, no capturas del juego ni aprobación artística humana.

La primera extracción local dejó caras planas y una baranda incompleta; el contrafuerte falló además su medida. Se conserva la salida nativa 2 y todas las imágenes, sin contarlas como aprobadas. La revisión siguiente pasó los derivados revisados y el autocontrol del algoritmo de corte: volumen de medio cubo, bucle de tapa y normales exteriores. Se conservaron superficies completas en pilares/contrafuerte y se corrigió la región de extracción de baranda. Dos avisos de contorno usan el respaldo convexo citado; no se borraron para aparentar cero incidencias. El tramo repetible de puente se intentó en tres revisiones locales; los extremos de los apoyos generados no permiten un encuentro visual limpio. Se conserva descartado y no se cuenta entre las 27 candidatas. Se entregan los puentes completos dentro del presupuesto; no se promete un kit de tablero repetible listo para colocar.

La auditoría final ejecutada en Editor verifica 27/27 entradas, límites, materiales/atributos, lectura/escritura desactivada, escala de raíz y ausencia de referencias de candidatos en Veldrath. Ejecutó además dos ensambles temporales: tres módulos de baranda de 4 m (extensión exterior real 12 × 0,35 m) y una unión de esquina/muros/pilares. No se guardaron en la escena ni se presentaron como campaña. Capturas en la galería y el recibo final.

No se ejecutaron nuevas suites completas EditMode/PlayMode, build Windows ni recorrido de campaña para esta biblioteca. No se declaran aprobados. La compilación/importación/render del Editor sí se ejecutó; las regresiones amplias pendientes del encargo F9 anterior continúan pendientes.

## Coste y cuenta

Solo se usó `tripo-studio`, con OAuth Studio ya autorizado. La conexión comercial anterior se conserva sin usarla para esta producción. Referencia documental del catálogo vigente: **640 créditos**; fuentes históricas: **160 de referencia** adicionales. Los seis derivados se prepararon localmente. **No son cargos ni saldo verificados:** Studio MCP no expone su libro ni balance. No se afirma un saldo restante calculado. La caja de ensayo previa queda fuera de este catálogo.

## Organización y conservación

Fuentes/mapas: `ArtDirection/raw/3d/VeldrathStudio_v001`. Prefabs/modelos/materiales: `Assets/Game/Art/Phase9TripoStudioCandidates_v001`. Registro append-only: `ArtDirection/assets.jsonl`. Herramientas: `Tools/TripoStudio` y `Assets/Tools/TripoStudio/Editor`. Se conservaron tareas, claves de operación, resultados y descartes; no se publican credenciales ni enlaces temporales. Respaldo inicial: `.phase-backups/Phase9TripoProductionBefore_20261125_01/Manifest.json`; también se conservan respaldos de herramientas previas a estas modificaciones.

Integridad final: [resultado](IntegrityFinal.json). Escena canónica, paquetes y ajustes contrastados con el respaldo. El ledger conserva su prefijo original byte por byte. Los registros nuevos se comprueban por ámbito; no se afirma que las incidencias históricas ajenas del ledger estén corregidas.

## Pendientes de integración reales

Adaptar cada cruce al ancho libre entre barandas, pendientes y apoyos. Un ancho exterior de 6 m no certifica 6 m transitables. Revisar encuentros y caras ocultas de unión, tapar las bases naturales con terreno y comprobar brillo de roca/raíces bajo la luz real. Las montañas no se sustituyen por filas regulares de monolitos. Mantener el perfil físico actual hasta probar proxies, navegación, colisiones y cámara en la campaña acumulativa. Definir LOD/culling y densidad de instancias con mediciones; después, regresión completa y build de campaña.

Esta entrega prepara la colección, sin colocarla automáticamente, sin aprobar arte en nombre del usuario y sin cerrar F9. No se cambiaron protagonista, paleta, animaciones, controles, cámara, combate o guardado. La corrección costera y otras tareas F9 anteriores siguen abiertas.
'''
    page='''<!doctype html><html lang="es"><meta charset="utf-8"><title>Veldrath — biblioteca Tripo Studio</title><style>body{font:16px system-ui;background:#152027;color:#eee7d9;max-width:1550px;margin:auto;padding:28px}a{color:#b5d8ed}.grid{display:grid;grid-template-columns:repeat(auto-fit,minmax(360px,1fr));gap:20px}article{background:#24343b;padding:18px;border-radius:8px}h2{font-size:18px;overflow-wrap:anywhere}img{width:100%;height:auto}p{line-height:1.5}.notice{padding:18px;background:#354131}</style><h1>Veldrath — biblioteca Tripo Studio</h1><p class="notice">Puente principal: <b>25.350 triángulos</b>. Secundario: <b>26.218</b>. 21 fuentes + seis derivados, importados y auditados. Candidatos fuera de campaña: integración, rendimiento y aprobación artística pendientes.</p><p><a href="ProductionReport.md">Informe y límites</a> · <a href="ProductionInventory.json">Inventario real</a>. Cinco vistas aisladas por pieza, no capturas del juego.</p><div class="grid">'''+''.join(cards)+'</div><h2>Ensambles temporales</h2>'
    for a in inspection['receipt']['assemblies']:
        page+='<h3>'+html.escape(a['id'])+'</h3>'+''.join(f'<img loading="lazy" src="{html.escape(rel(p))}">' for p in a['captures'][::2])
    page+='<h2>Historial preservado</h2><p>Puente inicial rechazado; maestro de 73.160 solo como referencia. Primeros recortes locales descartados tras la revisión visual. Se conservan todas las fuentes y resultados fallidos.</p></html>'
    report=DOC/'ProductionReport.md';history=DOC/'ReportHistory';history.mkdir(exist_ok=True)
    if report.exists():shutil.copy2(report,history/(datetime.datetime.now(datetime.timezone.utc).strftime('%Y%m%dT%H%M%S%fZ')+'.md'))
    report.write_text(text,encoding='utf-8');(DOC/'Gallery.html').write_text(page,encoding='utf-8')
    (DOC/'ProductionInventory.json').write_text(json.dumps({'utc':now,'productionComplete':True,'humanArtApproved':False,'phaseClosed':False,'items':inventory},ensure_ascii=False,indent=2),encoding='utf-8')
    s=load(DOC/'ProductionState.json');s.update({'updatedUtc':now,'status':'Candidate collection production and native import complete; campaign integration/human approval pending','collectionProductionComplete':True,'phaseClosed':False,'closed':False,'activeSourceCount':sources,'derivedCount':derived,'nativeAuditedCount':27,'creditsAreActual':False});(DOC/'ProductionState.json').write_text(json.dumps(s,ensure_ascii=False,indent=2),encoding='utf-8')
    print(json.dumps({'sources':sources,'localDerived':derived,'audited':27,'report':str(report)}))
if __name__=='__main__':main()
