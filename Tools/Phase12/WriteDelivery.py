"""Build the task report from retained receipts; never invent a passed result."""
from pathlib import Path
import json, os, html, hashlib

root = Path(__file__).resolve().parents[2]
evidence = root / '.phase-evidence/IgnarothStart_20261208'
docs = root / 'Docs/Phase12/IgnarothStart_20261208'
docs.mkdir(parents=True, exist_ok=True)

def link(path):
    return os.path.relpath(path, docs).replace('\\', '/')

rows = []
for file in sorted((evidence/'Runs').glob('*/Result.json')):
    r = json.loads(file.read_text(encoding='utf-8-sig'))
    c = r.get('counts') or {}
    rows.append(f"| [{r['id']}]({link(file)}) | {r['mode']} | {c.get('passed','—')} | {c.get('failed','—')} | {'Válido' if r['success'] else 'No aprobado'} |")

built = json.loads((evidence/'BuildResult.json').read_text()) if (evidence/'BuildResult.json').exists() else None
native_file = max((evidence/'Native').glob('*/Receipt.json'), default=evidence/'Native/spatial-native-01/Receipt.json')
native = json.loads(native_file.read_text()) if native_file.exists() else None
build_text = f"Windows x64: **{built['result']}**, {built['errors']} errores, {built['warnings']} advertencias. [Ejecutable]({link(root/built['path'])})." if built else 'Compilación pendiente; no se declara ejecutada.'
native_text = f"Ejecutable: **{'aprobado' if native['success'] else 'fallido'}**, {native.get('campaign',{}).get('checks',0)} comprobaciones de campaña. [Recibo]({link(native_file)})." if native else 'Prueba del ejecutable pendiente; no se declara aprobada.'

review = max((f.parent for f in evidence.glob('Review-*/Result.json') if json.loads(f.read_text())['success']), default=None)
checks = json.loads((review/'Result.json').read_text())['checks'] if review else 0
report = f"""# Ignaroth — inicio acumulativo de Fase 12

Fecha local: 08/12/2026. Fase 12 **abierta**. Inicio paralelo autorizado expresamente por el usuario; no cierra Fases 10/11 ni inicia Fase 13.

Implementado un primer exterior jugable de unos 400 × 480 m, recortado por la costa del atlas. Siete recorridos conectan el punto de llegada, el refugio y los cuatro accesos canónicos. Es una primera composición geométrica, **no el continente ni el arte terminados**.

## Integración real

- Se instala sobre el protagonista del escenario acumulativo `Assets/Scenes/VeldrathReference.unity` al entrar mediante Boot. No hay una demo separada ni una escena nueva por fase.
- Viaje desde el poblado de Xal’Kora, condicionado al Núcleo de Germinación ganado y a los hechos existentes. Regreso con el mismo inventario y progreso.
- Terreno volcánico, ceniza, senderos, basalto irregular, obsidiana y lava con shader propio URP. Tres fumarolas visibles acumulan calor; el contacto próximo y el sobrecalentamiento dañan. Alejarse enfría y el refugio recupera recursos.
- Cuatro accesos examinables según las posiciones ya presentes en WorldAtlasG2: Minas del Carbón Vivo, Bastión de Obsidiana, Forja de los Juramentos y Corazón de la Caldera. No conceden victorias, recompensas ni acceso a interiores inexistentes.
- Pausa y muerte detienen el calor, el daño y el reloj de las superficies animadas. Recuperación al caer fuera del terreno, navegación propia y liberación de mallas/materiales/NavMesh al descargar.
- Guardado v3 opcional, con validación del único propietario regional. Cargas v1/v2 migran en memoria sin reescribir el archivo. El primer guardado explícito conserva el anterior mediante la copia atómica existente. Las builds antiguas rechazan v3 para evitar perder Ignaroth silenciosamente; para volver a ellas hace falta restaurar deliberadamente una copia compatible.

## Verificación ejecutada

| Ejecución | Modo | Aprobadas | Fallidas | Recibo final |
|---|---|---:|---:|---|
{chr(10).join(rows)}

La última prueba específica aprobada en PlayMode ejecutó **{checks} comprobaciones**. Probó el bloqueo sin núcleo, la entrada válida, siete rutas con el motor real, cuatro interacciones, calor y daño, pausa, muerte, refugio, carga por Continuar, regreso y revisita. Los requisitos de continentes anteriores se prepararon en una partida aislada. Las victorias de sus jefes quedan fuera de esta prueba.

{build_text}

{native_text}

## Fallos iniciales y correcciones

La tanda completa inicial ejecutó 851 pruebas: **807 aprobadas y 44 fallidas**. Se conserva íntegra. Tres fallos eran expectativas que fijaban el número 2 tras la migración a v3: se actualizaron para comprobar `SaveData.CurrentVersion`, conservando las aserciones de integridad y copia exacta del guardado antiguo. Las **41 restantes siguen pendientes**, fuera del cambio de Ignaroth; no se afirma una regresión global limpia.

[Listado íntegro de fallos y mensajes]({link(evidence/'InitialFailures.json')}). Incluye evidencias de animación/registro ausentes, expectativas antiguas de navegación/materiales de Veldrath, una referencia de icono de armadura, diferencias de píxeles y una huella histórica de UnityConnectSettings. No se modificó protagonista, ropa, cámara, materiales regionales anteriores ni configuración global para hacer pasar estas pruebas.

La primera prueba jugable falló realmente: los rieles decorativos de la mina bloqueaban la última aproximación aunque NavMesh la consideraba transitable. Se rebajaron y retiró su colisión, conservando el terreno como superficie sólida. La repetición recorrió las siete rutas. También se corrigió la oscuridad excesiva del material y se sustituyeron afloramientos elipsoidales por geometría irregular propia. Los recibos iniciales conservan además la detección de `.meta` generados durante la primera importación; las ejecuciones finales exigen fuentes estables.

## Evidencia visual y límites

[Galería de capturas reales](Gallery.html). Capturas de la cámara normal mediante render fuera de pantalla, sin forzar ventanas al frente y con pruebas silenciosas. No son capturas completas de HUD/menús ni una certificación del aspecto final. La revisión técnica observó accesos transitables y materiales presentes; la composición sigue simple, dispersa y repetitiva. **Aceptación artística humana pendiente**. No se certifica rendimiento ni balance humano.

## Archivos y conservación

Nuevos: `Assets/Game/Scripts/Phase12/` (estado/reglas, disposición, terreno, integración, verificación optativa, pruebas y compilador), `Assets/Game/Resources/Ignaroth/VolcanicSurface.shader` y sus metadatos; `Tools/Phase12/`.

Modificados: `Runtime/Save/SaveData.cs`, `Runtime/Save/SaveStore.cs`, `Assets/Game/Tests/EditMode/NivoriaStartTests.cs`, `Phase7/Tests/EditMode/CanonicalSaveContracts.cs`; estado y checklist vigentes, UsageLog y registro artístico append-only. El manifiesto final enumera archivos y hashes.

[Respaldo previo verificable]({link(root/'.phase-backups/IgnarothStart_20261208_01/Manifest.json')}). [Manifiesto final]({link(evidence/'DeliveryManifest.json')}). Builds anteriores conservadas. Sin Git, nuevas dependencias, importaciones externas, Tripo ni créditos consumidos. GDD, atlas, controles, cámara, protagonista y sistemas anteriores conservados.

## Cómo probarlo

Abrir la build acumulativa indicada arriba y usar la campaña normal. Con el Núcleo de Germinación obtenido en Xal’Kora, buscar el cartel IGNAROTH en el poblado portuario (posición regional aproximada x20, z8), acercarse y pulsar **E**. Seguir los senderos, examinar los cuatro accesos con E y descansar/guardar en el refugio. Probar pausa junto a una fumarola y volver mediante E en el punto de llegada. **Continuar** devuelve al refugio guardado. Una campaña sin el núcleo muestra el requisito y conserva el bloqueo.

## Lo que falta en Fase 12

Arte definitivo y referencias visibles a larga distancia; asentamiento/NPC/misiones; seis familias regionales con sus recursos y animaciones; cuatro interiores, mecanismos y guardianes; Azhakar y Núcleo de la Llama Primordial; recompensas, curva de nivel 31–40, revisión humana y pruebas completas de esos sistemas. El calentamiento actual es la primera mecánica ambiental, no el sistema completo de peligros volcánicos. No se marca ningún continente terminado.
"""
(docs/'Report.md').write_text(report, encoding='utf-8')

groups = [('Editor — prueba específica aprobada', review)] if review else []
if native and native.get('success'):
    groups.append(('Ejecutable Windows — comprobación acumulativa', native_file.parent/'Campaign'))
sections=[]
for title, folder in groups:
    cards=[]
    for p in sorted(folder.glob('*.png')):
        src=html.escape(link(p));caption=html.escape(p.stem)
        cards.append(f'<figure><a href="{src}"><img loading="lazy" src="{src}" alt="{caption}"></a><figcaption>{caption}</figcaption></figure>')
    sections.append(f'<h2>{html.escape(title)}</h2><div class="grid">'+''.join(cards)+'</div>')
page='''<!doctype html><html lang="es"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Edrath · Ignaroth, primer exterior</title><style>body{margin:0;background:#151719;color:#eee2cf;font:17px system-ui}main{max-width:1600px;margin:auto;padding:28px}a{color:#ffbd81}.note{padding:18px;background:#33281f;border-left:4px solid #ef8d39}.grid{display:grid;grid-template-columns:repeat(auto-fit,minmax(460px,1fr));gap:18px}figure{margin:0;background:#242729;border:1px solid #555}img{display:block;width:100%;height:auto}figcaption{padding:10px}h2{margin-top:40px}@media(max-width:500px){.grid{display:block}figure{margin-bottom:18px}}</style><main><h1>Ignaroth · primer exterior acumulativo</h1><p class="note">Fase 12 abierta. Composición inicial jugable: estas estructuras son una base geométrica, no el arte definitivo. Las cuatro mazmorras aún no tienen interiores implementados. Imágenes reales de la cámara del juego; la captura fuera de pantalla no incluye todos los elementos del HUD.</p><p><a href="Report.md">Informe y resultados reales</a> · Pulsa una captura para verla completa.</p>'''+''.join(sections)+'</main></html>'
(docs/'Gallery.html').write_text(page,encoding='utf-8')
backup_dir = root/'.phase-backups/IgnarothStart_20261208_01'
originals = json.loads((backup_dir/'Manifest.json').read_text(encoding='utf-8-sig'))['files']
def digest(file):
    return hashlib.sha256(file.read_bytes()).hexdigest()
for original in originals:
    if digest(backup_dir/original['path']) != original['sha256']:
        raise ValueError(f"Copia previa modificada: {original['path']}")
owned = {root/item['path'] for item in originals}
for folder in [docs,root/'Tools/Phase12',root/'Assets/Game/Scripts/Phase12',root/'Assets/Game/Resources/Ignaroth']:
    owned.update(p for p in folder.rglob('*') if p.is_file() and '__pycache__' not in p.parts)
owned.update([root/'Assets/Game/Scripts/Phase12.meta',root/'Assets/Game/Resources/Ignaroth.meta'])
files = [{'path':p.relative_to(root).as_posix(),'sha256':digest(p)} for p in sorted(owned)]
(evidence/'DeliveryManifest.json').write_text(json.dumps({'verifiedOriginals':len(originals),'files':files},indent=2),encoding='utf-8')
print(json.dumps({'report':str(docs/'Report.md'),'gallery':str(docs/'Gallery.html')}))
