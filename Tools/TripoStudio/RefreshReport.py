from pathlib import Path
import datetime,html,json,shutil

ROOT=Path(__file__).resolve().parents[2]
DOC=ROOT/'Docs/Phase9/TripoStudioProduction_20261125_01'
RAW=ROOT/'ArtDirection/raw/3d/VeldrathStudio_v001'

def load(p):return json.loads(p.read_text(encoding='utf-8')) if p.is_file() else None
def main():
    m=load(DOC/'ProductionManifest.json');rows=[];cards=[];generated=0;exported=0;current_credit_reference=0
    imports={}
    for receipt in sorted((DOC/'Unity').glob('*/native-result.json')):
        run=load(receipt)
        if run.get('nativeExitCode')==0 and run.get('receipt',{}).get('success'):
            for row in run['receipt']['items']:imports[row['id']]=row
    for item in m['items']:
        p=RAW/item['id'];op=load(p/'generation-op.json');ex=load(p/'export-op.json');metric=load(p/'source-metrics.json')
        generated_now=bool(op and op.get('task',{}).get('status')=='success')
        exported_now=bool(ex and ex.get('task',{}).get('status')=='success')
        generated+=generated_now;exported+=exported_now
        if generated_now:current_credit_reference+=item['referenceGenerationCredits']
        state='Fuente generada; pendiente QA/importación' if generated_now else 'Pendiente de producción'
        if exported_now:state='Fuente y FBX descargados; pendiente aceptación visual e integración'
        imported=imports.get(item['id'])
        if imported:state='Importado en Unity/URP y capturado; candidata sin aprobación humana ni colocación en campaña'
        if item.get('productionMethod'):state='Derivación local prevista; sin generación redundante'
        count=metric['triangles'] if metric else '—'
        rows.append(f"| {item['id']} | {item['group']} | {item['targetTriangles']:,} | {count} | {state} |")
        image=Path(imported['captures'][0]) if imported else p/'studio-preview.png'
        preview=f'<img loading="lazy" src="../../../{image.relative_to(ROOT).as_posix()}" alt="{html.escape(item["id"])}">' if image.exists() else '<p class="pending">Todavía no generado</p>'
        more=''
        if imported:
            more='<details><summary>Cinco vistas reales del asset importado en Unity</summary>'+''.join(f'<img loading="lazy" src="../../../{Path(v).relative_to(ROOT).as_posix()}">' for v in imported['captures'])+'</details>'
        cards.append(f'<article><h2>{html.escape(item["id"])}</h2>{preview}<p>{html.escape(state)}</p><p>Objetivo: {item["targetTriangles"]:,} triángulos; real: {count}</p><p>{html.escape(item["need"])}</p>{more}</article>')
    rejected=RAW/'BridgeMainTimberSpan'
    page='''<!doctype html><html lang="es"><meta charset="utf-8"><title>Veldrath — producción Tripo Studio</title><style>body{font:16px system-ui;background:#152027;color:#eee7d9;max-width:1550px;margin:auto;padding:28px}a{color:#b5d8ed}.grid{display:grid;grid-template-columns:repeat(auto-fit,minmax(320px,1fr));gap:20px}article{background:#24343b;padding:18px;border-radius:8px}h2{font-size:18px;overflow-wrap:anywhere}img{width:100%;max-height:540px;object-fit:contain}.pending{height:150px;display:grid;place-items:center;background:#172329}.reject{border:2px solid #bc7c67;padding:20px}p{line-height:1.5}</style><h1>Veldrath — producción Tripo Studio</h1>'''
    page+=f'<p>En curso. {generated}/{len(m["items"])} fuentes del catálogo generadas, {exported} exportadas. Sin aprobación artística humana ni reemplazo de la campaña. <a href="ProductionReport.md">Informe y límites reales</a>.</p>'
    page+='<p>La revisión 2 aumenta la densidad y cambia la dirección hacia realismo estilizado profesional. Las vistas Studio no acreditan por sí solas ajuste modular, colisiones o rendimiento.</p>'
    page+='<div class="grid">'+''.join(cards)+'</div>'
    page+='<h2>Histórico rechazado por el usuario</h2><div class="reject"><p>Puente inicial de 15.356 triángulos: rechazado expresamente. Se conserva como evidencia; no usar como referencia ni integrar.</p><img src="../../../ArtDirection/raw/3d/VeldrathStudio_v001/BridgeMainTimberSpan/studio-preview.png"></div></html>'
    (DOC/'Gallery.html').write_text(page,encoding='utf-8')
    now=datetime.datetime.now(datetime.timezone.utc)
    text='# Veldrath — producción autónoma con Tripo Studio\n\n'
    text+=f'Estado: **EN CURSO**, {now.isoformat()}. Catálogo de 28 piezas: {m["generatedSourceCountPlanned"]} fuentes generadas previstas y {m["derivedAssetCountPlanned"]} piezas derivadas de fuentes Tripo relacionadas. Generadas actualmente dentro del catálogo vigente: {generated}; exportadas: {exported}. No se declara terminada la colección ni cerrada Fase 9.\n\n'
    text+='## Estado real y corrección del puente\n\nEl primer puente se generó con 15.356 triángulos y fue rechazado visualmente por el usuario. Fuente y exportación se conservan como `rejected`. La versión v002 mejora forma/tablones/refuerzos y tiene 73.160 triángulos, 45.653 vértices declarados y mapas 4096². El usuario indicó después que esa densidad es excesiva y fijó aproximadamente 20–30 mil para el puente. Por tanto, v002 se conserva solo como maestro de alta resolución; no es la versión jugable. La v003 se prepara con referencia visual de ese maestro, objetivo aproximado 25 mil y límite de 30 mil. Es una nueva generación guiada por imagen, no una promesa de topología o textura idéntica.\n\n'
    if imports:
        text+='Importación real en Unity 6000.5.5f1/D3D11 completada para: '+', '.join(imports)+'. El maestro v002 mantiene 73.160 triángulos; su FBX importado materializa 50.036 vértices por separación de atributos. UV/normales completos, cero triángulos degenerados, material URP y cinco renders aislados revisados. Ese resultado no convierte al maestro en candidato de campaña tras la revisión del presupuesto. Lectura/escritura del modelo queda desactivada después de medir. No son capturas de campaña ni pruebas de navegación.\n\n'
    text+='## Mapa y alcance\n\nSeis cruces existentes de 6 m de ancho, longitudes 38/27,5/20/27/22,5/26,5 m, río de 8 m, caminos y dos recintos existentes. Frontera visual de Veldrath en la costa/relieve del G2; sin implementar Nivoria, nuevo canon, misiones o mecánicas. No se sustituyen automáticamente apoyos, colisiones, navegación ni IDs de campaña. Las piezas de la biblioteca son candidatas hasta probar su colocación en el escenario acumulativo.\n\n'
    text+='## Geometría, texturas y coste\n\nEl usuario fija 20–30 mil triángulos para el puente principal. Las piezas grandes restantes se limitan a 30 mil y las pequeñas/repetidas usan objetivos inferiores. La calidad se prioriza en silueta, construcción y materiales, no en aumentar indiscriminadamente el conteo. El poligonaje se mide realmente después de descargar y tras importar; un máximo solicitado no garantiza ese conteo. Se conservan albedo, normales y metallic/roughness; para URP se prepara la conversión de rugosidad a suavidad, sin alterar fuentes.\n\n'
    text+=f'Referencia del catálogo revisado: **{m["generationReferenceCredits"]} créditos de generación**, incluidos 40 para el puente v003 HD/4K/PBR y 30 para cada fuente HD/2K/PBR restante. Seis piezas se derivan de fuentes relacionadas sin una generación adicional. Referencia de las fuentes actuales ya generadas: {current_credit_reference}; los maestros históricos y el puente rechazado suman 130 de referencia aparte del catálogo vigente. No se presentan esos valores como cargos verificados: Studio MCP no expone saldo ni libro de facturación. Exportaciones sujetas a permisos/cuotas propios, no asumidos por tener una sesión autorizada.\n\n'
    text+='## Inventario\n\n| Pieza | Familia | Objetivo de triángulos | Triángulos fuente reales | Estado |\n|---|---|---:|---:|---|\n'+'\n'.join(rows)+'\n\n'
    text+='## Evidencia, organización y conservación\n\nFuentes y mapas originales: `ArtDirection/raw/3d/VeldrathStudio_v001/<pieza>`. Cada operación conserva su herramienta, clave estable, tarea, resultado y hashes; los enlaces temporales y credenciales no se publican. `ArtDirection/assets.jsonl` es append-only. El manifiesto inicial se conserva como `ProductionManifest_v001_preserved.json`; la corrección humana está en `HumanBridgeRejection_v001.json`. Respaldos anteriores: `.phase-backups/Phase9TripoProductionBefore_20261125_01/Manifest.json`.\n\n'
    text+='La comprobación Unity usa importaciones y renders aislados, sin guardar la escena canónica ni tocar cámara/controlador. Sus recibos se guardan por ejecución fresca en `Unity/`; un log o compilación no acreditan por sí solos resultado visual. No se instalaron paquetes Unity ni herramientas adicionales.\n\n'
    text+='## Pendientes de esta producción\n\nComprobar fuente, FBX y vistas de la candidata v003 dentro del rango; completar las fuentes restantes con el presupuesto corregido; inspeccionar cada silueta, UV, mapas y orientación; preparar seis piezas derivadas y variantes; registrar auditoría de importación y pruebas de encaje. La colocación y aceptación en la campaña, los colliders ajustados a cada cruce y los LOD/perfilado no se dan por hechos. La aceptación artística humana y el cierre de F9 continúan abiertos.\n'
    report=DOC/'ProductionReport.md'
    if report.exists():
        history=DOC/'ReportHistory';history.mkdir(exist_ok=True)
        shutil.copy2(report,history/(now.strftime('%Y%m%dT%H%M%S%fZ')+'.md'))
    report.write_text(text,encoding='utf-8')
    print(json.dumps({'generatedActive':generated,'exportedActive':exported,'cataloguePieces':len(m['items']),'report':str(report),'gallery':str(DOC/'Gallery.html')}))

if __name__=='__main__':
    # Preserve draft history; the completed delivery has a stricter receipt-driven writer.
    inventory=load(DOC/'ProductionInventory.json')
    if inventory and inventory.get('productionComplete'):
        from CompleteProduction import main as complete
        complete()
    else:main()
