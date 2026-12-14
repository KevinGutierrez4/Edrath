from pathlib import Path
import json, hashlib, html, copy, sys, datetime

ROOT=Path('C:/Users/Kevin/EDRARH')
E=ROOT/'.phase-evidence/NivoriaScaleClimate_20261208'
BASE=E/'Review-20261208T062652342'
def read(p): return json.loads(p.read_text(encoding='utf-8-sig'))
def write(p,x): p.parent.mkdir(parents=True,exist_ok=True);p.write_text(json.dumps(x,ensure_ascii=False,indent=2),encoding='utf8')
def digest(p): return hashlib.sha256(p.read_bytes()).hexdigest()

def publish(play_id):
    run=read(E/'Runs'/play_id/'Result.json')
    assert run['success'] and run['fresh']
    folders=sorted(p for p in E.glob('Review-*') if (p/'Measures.json').exists())
    final=folders[-1];assert final!=BASE
    measured=read(final/'Measures.json');assert len(measured['enemies'])==10 and len(measured['props'])==16
    names=['Galería de los Náufragos','Observatorio del Cielo Quieto','Fosa del Permafrost','Cripta del Hielo Inmóvil']
    page=['<!doctype html><meta charset="utf-8"><title>Nivoria — escalas y materiales</title><style>body{background:#111c23;color:#e5edf0;font:17px system-ui;max-width:1500px;margin:30px auto}figure{margin:0}img{width:100%}.pair{display:grid;grid-template-columns:1fr 1fr;gap:12px;margin:12px 0 30px}a{color:#9adbe8}small{color:#afc2cc}h2{margin-top:45px}</style><h1>Nivoria — escalas y materiales locales</h1><p>Izquierda: estado anterior medido. Derecha: estado corregido. Capturas de la campaña real con cámaras de evidencia; no cambian la cámara del juego.</p>']
    for id,name in enumerate(names):
        page.append('<h2>'+html.escape(name)+'</h2>')
        for room in range(3):
            page.append('<h3>Cámara '+str(room+1)+'</h3><div class="pair">')
            for folder,label in [(BASE,'Antes'),(final,'Ahora')]:
                src=folder.name+f'/Dungeon{id}-Room{room}.png';page.append(f'<figure><a href="{src}"><img loading="lazy" src="{src}"></a><figcaption>{label}</figcaption></figure>')
            page.append('</div>')
    for kind,item in enumerate(measured['enemies']):
        page.append('<h2>'+html.escape(item['name'])+'</h2><div class="pair">')
        for folder,label in [(BASE,'Antes'),(final,'Ahora')]:
            src=folder.name+f'/Enemy{kind}.png';page.append(f'<figure><a href="{src}"><img loading="lazy" src="{src}"></a><figcaption>{label}</figcaption></figure>')
        page.append('</div>')
    (E/'Gallery.html').write_text('\n'.join(page),encoding='utf8')
    docs=ROOT/'Docs/Phase10/ScaleClimate_20261208';docs.mkdir(parents=True,exist_ok=True)
    (docs/'Gallery.html').write_text('<!doctype html><meta charset="utf-8"><meta http-equiv="refresh" content="0;url=../../../.phase-evidence/NivoriaScaleClimate_20261208/Gallery.html"><a href="../../../.phase-evidence/NivoriaScaleClimate_20261208/Gallery.html">Abrir comparación antes/después</a>',encoding='utf8')
    result=read(E/'BuildResult.json') if (E/'BuildResult.json').exists() else None
    native=read(E/'Native/scale-native-01/Receipt.json') if (E/'Native/scale-native-01/Receipt.json').exists() else None
    edits=[read(p) for p in (E/'Runs').glob('scale-edit-*/Result.json')];edit=next(x for x in reversed(edits) if x['success'])
    report='''# Nivoria — escalas y materiales locales

8 de diciembre de 2026. Integración acumulativa en VeldrathReference. Fase 10 abierta; aceptación artística humana pendiente.

## Implementación

Los dieciséis objetos mantienen geometría, UV, orientación, pivotes y mapas PBR originales. Ahora usan medidas uniformes por pieza, en vez de compartir casi todos una dimensión máxima de ocho o nueve metros: bombas, cabrestantes, archivos, tronos y altares son menores que arcos y escaleras. Se conserva el apoyo en el suelo y los pasillos de acceso.

Material PBR local con escarcha fragmentada por posición, contacto con el suelo y orientación de la superficie. La Galería recupera madera y bronce, el Observatorio conserva metal y piedra más neutros, Permafrost recibe mayor cobertura helada y la Cripta tonos fríos ligeramente violáceos. Se preservan albedo, normales y metal/rugosidad. Se clonan materiales de las superficies del ala por zona; no se modifican originales de terceros ni ajustes globales URP.

Se amplían seis familias y cuatro jefes mediante la escala original de sus sprites y sus perfiles, conservando las ocho direcciones, máscaras por silueta y anclajes de pies. El lobo y el gusano siguen siendo criaturas bajas; no se estiran hasta adoptar proporciones humanas. El protagonista y la cámara permanecen sin cambios.

## Verificación actual

'''
    report+=f'- EditMode `{edit["id"]}`: {edit["counts"]["passed"]}/{edit["counts"]["total"]}, sin omitidas.\n- PlayMode `{play_id}`: {run["counts"]["passed"]}/{run["counts"]["total"]}, sin omitidas.\n'
    report+='- Comparación real: diez enemigos y dieciséis objetos medidos; doce cámaras y diez comparaciones de enemigos. La altura del protagonista se mide sobre píxeles opacos, separada del lienzo transparente. [Medidas]('+final.name+'/Measures.json).\n'
    report+='- La regresión incluye las cuatro expediciones con recorridos físicos, rampas, encuentros, recompensas únicas, pausa, muerte y Continuar, además de los mecanismos regionales incluidos en el filtro ejecutado. Los encuentros usan bajas controladas para aislar el recorrido; no certifican balance humano.\n'
    if result: report+=f'- Build Windows x64: {result["result"]}; {result["errors"]} errores, {result["warnings"]} advertencias. Ejecutable: `{result["path"]}`.\n'
    else: report+='- Build y prueba del ejecutable: pendientes.\n'
    if native: report+=f'- Ejecutable: {native["campaign"]["passed"]} comprobaciones aprobadas, {native["campaign"]["failed"]} fallidas; errores de ejecución: {native["campaign"]["runtimeErrors"]}. Resultado global: {native["success"]}.\n'
    if result and result['warnings']: report+='- Las dos advertencias CS0618 proceden de `CanonicalVeldrathGrove.cs`, Fase 7: sobrecargas obsoletas de búsqueda de objetos. Se conservan documentadas en [BuildMessages.txt](BuildMessages.txt); no se modificó ese sistema.\n'
    report+='\n## Escalas visibles medidas\n\n| Enemigo | Altura visible (m) |\n|---|---:|\n'
    for enemy in measured['enemies']: report+=f'| {enemy["name"]} | {enemy["height"]:.2f} |\n'
    report+=f'\nProtagonista: {measured["playerHeight"]:.2f} m de silueta opaca en esta captura; controlador de {measured["playerSettingsHeight"]:.2f} m, sin modificación. La presentación existente ajusta píxeles a la cámara; no se confunde el tamaño del lienzo transparente con el cuerpo visible.\n'
    report+='''
## Intentos iniciales y correcciones

- `scale-baseline-01`: interrupción de nuestro diagnóstico durante el arranque para retirar WaitForEndOfFrame del arnés por lotes. No se cuenta como prueba aprobada.
- `scale-baseline-02`: falló la preparación de la fixture al interactuar con el portal sin restaurar antes el foco de aplicación. Se corrigió el arnés, conservando el control y la pausa reales.
- `scale-baseline-03`: Unity ocupado por una build de Fase 11; no se ejecutaron pruebas.
- `scale-baseline-04`: comparación anterior ejecutada y aprobada antes de modificar el comportamiento visual.
- `scale-edit-01`: 103/104; la comprobación del Coloso incluía el borde transparente en su altura. Se corrigió la medición para usar los componentes opacos reales sin modificar los recortes ni ampliar la tolerancia. La repetición figura arriba.
- `scale-play-01`: 6/6 sobre escalas y materiales. La revisión posterior detectó carga que ocultaba objetos reducidos; se acercaron los objetos pequeños hacia la parte interior de sus alcobas y se ajustó solo el entarimado de las nuevas alas para recuperar un tono de madera. La verificación final indicada arriba incluye esta colocación.

Los logs, XML, fechas y huellas de fuentes permanecen en Runs. No se suman intentos repetidos como casos nuevos. Las pruebas esperan el turno de Unity y no interrumpen otras instancias. Capturas realizadas en silencio y sin llevar ventanas al frente.

## Límites y revisión humana

Pendientes: aceptación visual de proporciones y tonos, balance jugado y rendimiento en el equipo objetivo. Se conserva el alias de líneas del entarimado a distancia y el aviso de reducción de resolución de sombras locales del montaje anterior; no se alteró URP global. No se certifican FPS ni tiempos de recorrido. No hubo nuevas generaciones Tripo, compras, paquetes externos ni consumo de créditos. No se cierra Fase 10.

[Galería antes/después](Gallery.html). [Respaldo verificado](../../.phase-backups/NivoriaScaleClimate_20261208_01/Manifest.json). [Archivos modificados](ChangedFiles.json).
'''
    (E/'Report.md').write_text(report,encoding='utf8')
    (docs/'Report.md').write_text('# Nivoria — escalas y materiales\n\n[Informe completo](../../../.phase-evidence/NivoriaScaleClimate_20261208/Report.md) · [Galería comparativa](Gallery.html).\n',encoding='utf8')
    print(json.dumps({'gallery':str(docs/'Gallery.html'),'finalCapture':str(final),'play':run['counts']}))

if __name__=='__main__': publish(sys.argv[1])
