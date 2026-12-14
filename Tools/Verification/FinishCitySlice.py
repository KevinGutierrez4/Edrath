"""Write the city-reference delivery from executed receipts, not expected outcomes."""
from pathlib import Path
import datetime
import json
import html

ROOT = Path(__file__).resolve().parents[2]
E = ROOT / "Docs/Phase9/Evidence/CitySlice_20261122_01"
RUNS = ROOT / "Docs/Verification/Phase2Billboard/runs"


def load(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def main():
    gate = load(E / "BuildGate.json")
    tests = [load(ROOT / t["path"]) for t in gate["tests"]]
    assert all(t["success"] and t["failed"] == 0 for t in tests)
    build = load(E / "edrath-f9-cumulative-20261122-03.json")
    assert build["result"] == "Succeeded" and build["errors"] == 0
    natives = {}
    for name in ["Native-Slice-01", "Native-Regional-01", "Native-Regional-Resume-01", "Native-Canonical-01", "Native-Canonical-Resume-01"]:
        r = load(E / name / "result.json")
        assert r["completed"] and r["failed"] == 0 and r["runtimeErrors"] == 0, name
        natives[name] = {"passed": r["passed"], "failed": r["failed"], "runtimeErrors": r["runtimeErrors"]}
    assert all(r["exitCode"] == 0 for r in load(E / "NativeLaunches.json"))
    summary = {"utc": datetime.datetime.now(datetime.timezone.utc).isoformat(), "editMode": tests[0]["passed"], "playMode": tests[1]["passed"], "build": build, "native": natives,
               "phase9Closed": False, "phase10Started": False, "humanArtApproved": False}
    (E / "CurrentVerificationSummary.json").write_text(json.dumps(summary, indent=2), encoding="utf-8")
    rows = "\n".join(f"| {k} | {v['passed']} aprobaciones;0 fallos y0 errores de ejecución |" for k, v in natives.items())
    report = f"""# Veldrath — plaza y dos calles de referencia

22/11/2026. Autorización: «ya hazlo», aceptando la propuesta de pulir una plaza y dos calles antes de extender el criterio. Integración en `Assets/Scenes/VeldrathReference.unity`, primer asentamiento, campaña normal y progreso compartido. **F9 abierta, F2 sin cambios, F10 sin iniciar.**

Se reutilizaron los paquetes gratuitos importados y los sistemas de navegación, inventario y composición de sprites. Sin descargas, dependencias, servicios externos ni APIs pagadas. Se conservaron las builds01 y02.

## Implementación

- Plaza irregular de piedra con borde de mortero/musgo. Dos calles secundarias curvas, de3,1m y2,6m, conectadas al tejido existente. La cuadrícula anterior se retuvo fuera de la zona intervenida mediante una malla nueva; su archivo original sigue conservado. Los caminos principales,40 casas, muros, puentes, agua y alturas físicas permanecen.
- Tres puestos existentes diferenciados: suministros con mesa y productos del kit; artesanía y herrería con sus props funcionales existentes. Carteles con postes apoyados y rótulos legibles, cajas, barriles, bancos y seis grupos de jardín (144 matas/flores adicionales). Los seis IDs y las transacciones existentes se conservan; no hay nueva economía ni recompensas decorativas.
- Tres faroles con luz local cálida, realtime, alcance9m y sin sombras adicionales. Materiales propios; no se editaron URP, niebla global, cámara, Cinemachine ni archivos originales del proveedor. La lectura inicial de luces está en `LightingBefore.txt`.
- Cuatro habitantes ambientales con identidades distintas. Dos recorren rutas, paran y ceden el paso al jugador; dos mantienen una reunión visual en el patio. Se generaron bancos propios usando el compositor y los ciclos originales: ocho vistas, dos poses de reposo y ocho poses reales de marcha. La animación avanza por distancia recorrida, el NavMeshAgent es el único dueño del movimiento y se respetan pausa/reanudación. No se inventaron voces, diálogos canónicos ni animaciones de trabajo; no se modificó al protagonista.

Los residentes se crean una sola vez al entrar en la referencia, bajo el dueño existente de la campaña. No aparecen en mazmorras, no conceden objetos y no alteran guardados. Las rutas incompletas y bloqueos tienen reintentos limitados y no recurren a teletransportes durante su movimiento.

## Pruebas ejecutadas

| Ejecución actual | Resultado |
|---|---|
| EditMode completo, seis ensamblados | **{tests[0]['passed']}/{tests[0]['passed']}**,0 fallos |
| PlayMode acumulativo | **{tests[1]['passed']}/{tests[1]['passed']}**,0 fallos |
| Build Windows x64 Development | {build['result']}, **{build['errors']} errores/{build['warnings']} advertencias**, {build['bytes']:,} bytes |
{rows}

[Resumen real](Evidence/CitySlice_20261122_01/CurrentVerificationSummary.json), [fuentes exactas y recibos previos a la build](Evidence/CitySlice_20261122_01/BuildGate.json). Todas las ejecuciones del EXE terminaron con código0; guardados de prueba aislados, sin activar ventanas del usuario.

Se comprobaron recorrido con el motor real por ambas ciudades y sus salidas, los seis servicios, selección/interacción de los tres puestos de referencia y mouse desbloqueado, movimiento efectivo de ambos paseantes, ciclos por distancia, reunión estable, pausa de posición/sprite/fase, frenado al acercarse el jugador, reanudación y recorrido de ambas calles. Las capturas son renders de cámara fuera de pantalla: no incluyen Canvas superpuestos.

Las regresiones existentes cubren puentes, ocho encuentros exteriores, recursos, muerte/reinicio, recompensas y guardado/Continuar. Se conservan sus límites: los encuentros usan daño letal inyectado como fixture, y la regresión canónica usa el fixture histórico de F7; no equivalen a victorias manuales ni a jugar completas las cuatro mazmorras actuales. Se repitieron los controles visuales activado/desactivado de las cuatro ubicaciones de agua y del césped instanciado. Las ventanas de rendimiento de las salidas urbanas son mediciones absolutas del equipo de desarrollo, sin garantía comparativa de FPS.

## Fallos y correcciones

El primer editor de texto usó la codificación por defecto de la terminal al ampliar el autor. Se restauraron ambos archivos desde su respaldo y se aplicó la edición con UTF-8 explícito antes de continuar. La compilación final usa los archivos restaurados.

Los95 contratos regionales iniciales pasaron. El primer PlayMode fue2/3: la prueba exigía inmovilidad inmediata al comenzar el frenado de un residente. Se adelantó la reacción de ceder el paso a1,8m, con histéresis hasta2,1m, y se verificó frenado limitado (menos de0,4m y dos segundos), espera estable y reanudación. Los resultados iniciales se conservan; la repetición aprobada es la identificada en BuildGate.

La revisión visual detectó carteles flotantes. Se añadieron postes desde el suelo y travesaños a los tres prefabs propios, conservando los archivos de la primera versión en el respaldo, y se corrigieron las tildes. Las advertencias reales de build están en el archivo `.messages.txt` junto al recibo; no se declaran inexistentes.

## Archivos y conservación

Existentes modificados: escena Reference, `F9Settlements.asset`, `CanonicalVeldrathExteriorEncounters.cs` (enganche idempotente de habitantes), `RegionalVeldrathAuthor.cs` (órdenes fijas), `VeldrathWindowsBuilder.cs` (ruta nueva y puerta de pruebas) y ejecutor compartido `PhaseTwoBillboardVerification.cs`. Nuevos: `UrbanLifeDefinition`, `UrbanLifeDirector`, `UrbanResident`, `CitySliceAuthor`, aceptación/ejecutor/contratos y PlayMode de la referencia; carpeta `Data/Phase9Veldrath/CitySlice_v001` y recurso `F9CitySliceLife.asset`. Herramientas de entrega en `Tools/Verification/*CitySlice*`.

Respaldo previo: `.phase-backups/Phase9CitySlice_20261122_01/Manifest.json`, con nueve archivos verificados, e `InitialGenerated` para los carteles iniciales. Registro artístico append-only actualizado como candidato, sin aprobación humana automática. Se conservan los errores históricos del registro global, separados de la validación de los registros de esta tarea. No se borró contenido, se reorganizó Git ni se tocaron perfiles/autenticaciones.

## Prueba manual

[Build03](../../Builds/Windows/edrath-f9-cumulative-20261122-03/Edrath.exe) → campaña normal → **M**, primer asentamiento junto al boticario. **E** interactúa con suministros, artesanía y herrería; **I** abre el inventario. Recorrer la plaza, la calle del mercado hacia el este y la del taller hacia el sur; observar a los paseantes, acercarse para que cedan el paso, pausar y reanudar.

[Galería comparativa](CitySliceReview/index.html). Se diferencian vistas diagnósticas temporales, imágenes reales de cámara del ejecutable y la referencia anterior de build02.

Queda pendiente tu aceptación artística: densidad, escala, contraste, caminar de habitantes, detalle y comodidad. Esta entrega establece un sector de referencia; no extiende el pulido al resto del mapa, no añade interiores ni población narrativa completa y no cierra F9. La naturalidad y diversión no quedan aprobadas solo por superar pruebas técnicas.
"""
    (ROOT / "Docs/Phase9/CityQualitySliceReport.md").write_text(report, encoding="utf-8")
    state_file = ROOT / "Docs/DevelopmentRoadmap/CurrentTaskState.json"
    state = load(state_file)
    state["phase9CityQualitySliceTask"].update(status="Referencia de una plaza y dos calles integrada y verificada técnicamente; pendiente aceptación artística humana antes de extender el criterio", report="Docs/Phase9/CityQualitySliceReport.md", gallery="Docs/Phase9/CitySliceReview/index.html", build=build["output"], verification=summary)
    state_file.write_text(json.dumps(state, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    with (ROOT / "Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md").open("a", encoding="utf-8") as f:
        f.write(f"\n\n## 22/11/2026 — plaza y dos calles F9\n\nAutorización expresa «ya hazlo» sobre una referencia acotada. Aplicadas game-designer (system-design), unity-3d-level (splines-and-decals/collision-proxies), unity-navigation (un dueño del movimiento y rutas), unity-lighting (auditoría inicial, luces locales), art-asset-registry y bucles existentes unity-cli/debug. Sin nuevos paquetes, APIs ni cambios globales de URP/cámara/protagonista. {tests[0]['passed']} EditMode, {tests[1]['passed']} PlayMode aprobadas; build {build['result']} ({build['errors']} errores/{build['warnings']} advertencias), ejecutables con salidas0. Fallos iniciales, límites y evidencia en [CityQualitySliceReport](../../Phase9/CityQualitySliceReport.md). Capturas de cámara offscreen separadas de revisión humana; referencias visuales de conversación, sin inventar voces/animaciones de trabajo. F9 abierta, F2 intacta, F10 no iniciada.\n")
    out = ROOT / "Docs/Phase9/CitySliceReview"
    out.mkdir(exist_ok=True)
    prefix = "../Evidence/CitySlice_20261122_01/Native-Slice-01/Reference/"
    items = [("Plaza-gameplay.png", "Plaza y puestos"), ("MarketLane-gameplay.png", "Calle del mercado"), ("WorkshopLane-gameplay.png", "Calle del taller"), ("Courtyard-neighbours.png", "Reunión del patio"), ("Station-4.png", "Suministros"), ("Station-5.png", "Artesanía"), ("Station-6.png", "Herrería")]
    figures = []
    for name, title in items:
        assert (E / "Native-Slice-01/Reference" / name).is_file()
        url = prefix + name
        figures.append(f'<figure><a href="{url}"><img loading="lazy" src="{url}" alt="{html.escape(title)}"></a><figcaption>{html.escape(title)}</figcaption></figure>')
    document = '''<!doctype html><html lang="es"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Veldrath — plaza de referencia</title><style>body{background:#14201f;color:#e0e3d9;font:17px/1.55 system-ui;margin:0}main{max-width:1300px;margin:auto;padding:28px}h1,h2{color:#e4cc9b}a{color:#b7d5c6}.grid{display:grid;grid-template-columns:repeat(auto-fit,minmax(380px,1fr));gap:18px}figure{margin:0;padding:10px;background:#22332e}img{width:100%;display:block}figcaption{padding:10px}.note{border-left:4px solid #c3a46d;padding:15px}@media(max-width:450px){.grid{grid-template-columns:1fr}main{padding:12px}}</style><main><h1>Una plaza y dos calles de Veldrath</h1><p class="note">Referencia integrada candidata. F9 abierta para aceptación humana; F2 sin cambios y F10 sin iniciar.</p><p><a href="../../../Builds/Windows/edrath-f9-cumulative-20261122-03/Edrath.exe">Build03</a> · <a href="../CityQualitySliceReport.md">Informe y resultados</a></p><p>Campaña normal → M → primer asentamiento. E interactúa; I abre inventario. Renders de cámara real del ejecutable, fuera de pantalla y sin Canvas superpuestos.</p><h2>Referencia anterior de build02</h2><figure><img src="../Evidence/UrbanRevision_20261122_01/Native-Urban-01/City1-arrival.png" alt="Plaza anterior"><figcaption>Cámara de la entrega anterior, sin el nuevo sector.</figcaption></figure><h2>Referencia actual de build03</h2><div class="grid">'''+"".join(figures)+"</div><p>Dos habitantes caminan con ciclos originales y dos mantienen un encuentro visual. La revisión artística humana sigue pendiente; estas capturas no prueban diálogo hablado ni animaciones de oficio.</p></main></html>"
    (out / "index.html").write_text(document, encoding="utf-8")
    print(json.dumps(summary, ensure_ascii=False))


if __name__ == "__main__":
    main()
