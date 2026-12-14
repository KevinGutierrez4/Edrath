"""Publish local, factual delivery evidence only after actual build/native runs exist."""
from pathlib import Path
import datetime
import html
import json

ROOT = Path(__file__).resolve().parents[2]
E = ROOT / "Docs/Phase9/Evidence/UrbanRevision_20261122_01"
RUNS = ROOT / "Docs/Verification/Phase2Billboard/runs"


def load(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def main():
    build = load(E / "edrath-f9-cumulative-20261122-02.json")
    assert build["result"] == "Succeeded" and build["errors"] == 0
    edit = load(RUNS / "phase9-urban-full-edit-20261122-01.json")
    play = load(RUNS / "phase9-urban-play-20261122-02.json")
    assert edit["success"] and play["success"]
    natives = {}
    for name in ["Native-Urban-01", "Native-Regional-01", "Native-Regional-Resume-01"]:
        result = load(E / name / "result.json")
        assert result["completed"] and result["failed"] == 0 and result["runtimeErrors"] == 0, name
        natives[name] = {"passed": result["passed"], "failed": result["failed"], "runtimeErrors": result["runtimeErrors"]}
    for name in ["Native-Canonical-01", "Native-Canonical-Resume-01"]:
        path = E / name / "result.json"
        if path.exists():
            result = load(path)
            assert result.get("failed", 0) == 0 and result.get("runtimeErrors", 0) == 0 and result.get("completed", False)
            natives[name] = {"passed": result["passed"], "failed": result["failed"], "runtimeErrors": result.get("runtimeErrors", 0)}
    launches = load(E / "NativeLaunches.json")
    assert all(p["exitCode"] == 0 for p in launches)
    summary = {"utc": datetime.datetime.now(datetime.timezone.utc).isoformat(), "editMode": {"passed": edit["passed"], "failed": edit["failed"], "assemblies": 6},
               "playMode": {"passed": play["passed"], "failed": play["failed"]}, "build": build, "native": natives,
               "humanArtApproved": False, "phase9Closed": False, "phase10Started": False}
    (E / "CurrentVerificationSummary.json").write_text(json.dumps(summary, ensure_ascii=False, indent=2), encoding="utf-8")
    native_rows = "\n".join(f"| {key} | {r['passed']} aprobaciones, {r['failed']} fallos, {r['runtimeErrors']} errores de ejecución |" for key, r in natives.items())
    report = f"""# Veldrath — revisión urbana con recursos gratuitos

22/11/2026. Integrada en `Assets/Scenes/VeldrathReference.unity` y en la campaña acumulativa. **F9 abierta para revisión humana, F2 sin cambios y F10 sin iniciar.** Esta revisión responde al pedido de arquitectura/muros, césped y agua gratuitos de Asset Store y NPC diferentes del boticario.

Se conservaron la build anterior `edrath-f9-cumulative-20261122-01`, los sistemas, servicios, identificadores persistentes, cuatro mazmorras, seis puentes, encuentros, armas y controles. No se editaron el protagonista, Cinemachine, el GDD ni las configuraciones globales de URP. La comparación de las 7.818 fuentes de la entrega anterior encontró nueve archivos existentes cambiados, todos del alcance, y ninguno eliminado; el detalle está en [SourceProtectionDiff01.json](Evidence/UrbanRevision_20261122_01/SourceProtectionDiff01.json).

## Resultado integrado

- **Dos núcleos urbanos de 20 edificios cada uno**, con casas del kit, calles secundarias, plazas,122 tramos de muro, torres, bancos y barriles. Las aberturas respetan los caminos;22 tramos se omitieron cerca de vías (no significa22 puertas distintas). Las casas se presentan como exteriores; esta revisión no añade40 interiores ni nuevos NPC narrativos.
- Los modelos mantienen LOD y usan materiales derivados propios compatibles con URP. Se conservó inactiva la geometría anterior en `VeldrathSettlements_PreStore_Preserved` y se conservaron sus archivos.
- **67.473 matas adicionales**, en1.379 grupos espaciales mediante el renderizador instanciado existente, distancia42m y sin un GameObject/collider por mata. Textura del paquete Grass Flowers. Suelo regional con textura del paquete y calles con textura Mud del kit.
- Se preservaron los3.500 árboles y11.821 plantas anteriores. Para despejar los barrios se reubicaron67 árboles y307 plantas, conservando familias, mallas, materiales y colisiones.
- Los **cuatro brazos del río** usan una adaptación del shader descargado. Se conservaron alturas del cauce, soporte físico y puentes; las nuevas cintas visuales comparten vértices en curvas para eliminar grietas.
- **Cuatro bancos de NPC independientes**: comerciante/herrero por ciudad, ocho vistas y dos poses de reposo por perfil. Cambian cabello, rostro, ropa y silueta mediante el compositor existente, con renderer blanco. El boticario original permanece intacto; no se usó su banco como sustituto tintado.
- Los seis servicios conservan inventario/transacciones y sus IDs. Las pruebas verifican apertura, suspensión del control, mouse visible/desbloqueado y devolución del control.

## Procedencia y conservación

| Recurso gratuito | Uso |
|---|---|
| [Slavic Medieval Village Free — EmaceArt,167010](https://assetstore.unity.com/packages/167010) | Casas, muros, torres, bancos, barriles, paleta y textura Mud |
| [Grass Flowers Pack Free — Objective Environment,138810](https://assetstore.unity.com/packages/138810) | Textura de césped y suelo |
| [Simple Water Shader URP — IgniteCoders,191449](https://assetstore.unity.com/packages/191449) | Shader Graph y normales animadas, con variante local compatible |

Los originales descargados quedaron respaldados y verificados por SHA256: [ArchiveBackupVerification.json](Evidence/UrbanRevision_20261122_01/ArchiveBackupVerification.json). La edición de agua realmente descargada es la de IgniteCoders191449. Licencia: Unity Asset Store Standard EULA; adquisición gratuita autorizada, sin dependencias UPM ni programas nuevos.

Importación selectiva de1.152 archivos: se excluyeron scripts/editoriales del proveedor, demos, configuraciones y un paquete anidado. Cinco colisiones de GUID de archivos informativos se evitaron. [Inspección de archivos](Evidence/UrbanRevision_20261122_01/StorePackageInspection.json), [lista exacta importada](Evidence/UrbanRevision_20261122_01/VerifiedPayload.json), [inspección real en Unity](Evidence/UrbanRevision_20261122_01/StoreImport02.json). Se inspeccionaron238 prefabs;237 tienen LOD. Los conteos de triángulos del inventario incluyen todos los LOD y reutilizaciones, no son triángulos visibles por fotograma ni un presupuesto artístico aprobado.

No se editaron manualmente materiales/shaders originales. Unity reserializó automáticamente13 materiales al importar; las diferencias están en [PostImportVendorDiff.json](Evidence/UrbanRevision_20261122_01/PostImportVendorDiff.json). Los archivos originales siguen en los archivos `.unitypackage` verificados. La variante de agua y todos los ajustes artísticos viven en carpetas propias. Los paquetes y el código derivado del shader quedan excluidos de Git mediante el `.gitignore` local del proyecto, conservando el repositorio personal y perfiles de cuentas.

## Verificación ejecutada

| Ejecución actual | Resultado |
|---|---|
| EditMode completo, seis ensamblados | **{edit['passed']}/{edit['passed']}**,0 fallos |
| PlayMode acumulativo | **{play['passed']}/{play['passed']}**,0 fallos: boticario/recursos/guardado, puentes/servicios/ocho encuentros y ciudades/NPC/recorridos/controles visuales |
| Windows x64 Development | **{build['result']}**, {build['errors']} errores, {build['warnings']} advertencias; {build['bytes']:,} bytes |
{native_rows}

Las ejecuciones nativas terminaron con código0; se usaron guardados aislados. Los recuentos de comprobaciones del ejecutable no se suman como casos NUnit. [Resumen verificable](Evidence/UrbanRevision_20261122_01/CurrentVerificationSummary.json), [huellas de las9.060 fuentes y recibos de pruebas antes de compilar](Evidence/UrbanRevision_20261122_01/BuildGate.json), [resultado de compilación](Evidence/UrbanRevision_20261122_01/edrath-f9-cumulative-20261122-02.json).

Las pruebas urbanas siguen rutas reales con el motor del protagonista, recorren ambas ciudades y sus salidas y abren los seis servicios. La prueba de visibilidad compara, en fotogramas separados y con tiempo escalado congelado, agua/césped activos contra desactivados: exige contribución visible de píxeles en las cuatro ubicaciones del río y del césped instanciado. Las pruebas de encuentros inyectan daño letal como fixture: verifican integración/recompensas, no certifican balance humano ni ocho victorias manuales.

Se registraron ventanas de rendimiento de30 fotogramas de calentamiento y3×90 en cada salida urbana, con mediana/p95/peor y llamadas de dibujo disponibles. Son mediciones absolutas de esta máquina con el Editor abierto, sin comparación equivalente anterior ni garantía de FPS en otros equipos. Véanse `Native-Urban-01/PerformanceCity1` y `PerformanceCity2`.

## Fallos iniciales y correcciones

1. El importador nativo devolvió callbacks de éxito sin archivos reales: se conservó el recibo vacío y se corrigió con extracción selectiva, comprobación de hashes/GUID y refresco real. El éxito válido es StoreImport02.
2. Las primeras vistas de NPC salieron vacías y el visor no aceptó una escena Untitled: se conservaron los intentos y se generó una hoja de píxeles de los bancos reales. No se considera captura de juego.
3. Unity no permite guardar una preview scene. Tras el fallo se restauraron los dos recursos compartidos desde el respaldo y se ejecutó una versión nueva en escena normal. Se guardó únicamente la sesión Untitled vacía y sin cambios como respaldo técnico; no se descartó contenido del usuario ni se activó la ventana de Unity.
4. Se corrigieron errores de compilación del instrumental: API obsoleta GetInstanceID, llamada de ventana sin argumento y nombre incorrecto de Open del panel. No se ocultaron los fallos.
5. Los LOD originales ocultaban muros a distancias de inspección; se ajustaron solo instancias propias. Se sustituyeron variantes sobre pilares demasiado altos por casas apoyadas y se corrigió la orientación tangencial de los muros.
6. El agua quedaba enterrada porque el grafo reemplazaba Y por ruido. La variante conserva alturas y evita depender de texturas de profundidad/color de cámara, mantiene normales animadas y desactiva reflexión experimental. Se documentó en [WaterGraphAdaptation.json](Evidence/UrbanRevision_20261122_01/WaterGraphAdaptation.json).
7. La primera regresión regional fue62/63: el contrato anterior exigía como máximo seis renderers de los edificios procedimentales. Se actualizó para exigir colisión efectiva, LOD y materiales soportados del kit; se añadieron contratos específicos de arquitectura, servicios, vegetación y agua. La revisión regional posterior pasó90/90 y la completa{edit['passed']}/{edit['passed']}.
8. El primer PlayMode fue2/3: un recorrido intentó pasar por una casa porque la nueva raíz estaba fuera de la jerarquía que recoge el NavMesh existente. Se integró bajo esa raíz, se horneó otra versión y se reservaron las huellas de los seis mostradores que aparecen en runtime. La repetición completa pasó3/3. El jugador sigue siendo movido exclusivamente por su motor existente.

Los recibos iniciales, XML, logs y repeticiones se conservaron. Las advertencias reales de build se detallan en el archivo `.messages.txt` junto al recibo, sin declararlas inexistentes.

## Archivos y respaldos

Archivos existentes modificados: escena Reference; `Resources/F9Settlements.asset` y `F9RegionalForest.asset`; `CanonicalVeldrathExteriorEncounters.cs`; `RegionalServiceKeeperView.cs`; `RegionalVeldrathAuthor.cs`; `VeldrathWindowsBuilder.cs`; `RegionalImplementationContracts.cs`; y el ejecutor compartido `PhaseTwoBillboardVerification.cs` (nuevas órdenes, sin activar la ventana para las pruebas urbanas).

Nuevos archivos propios: `RegionalUrbanNpcCatalogue.cs`, autores `RegionalUrbanNpcAuthor.cs`, `RegionalUrbanStoreImporter.cs` y `RegionalUrbanRevisionAuthor.cs`; aceptación/ejecutor/render proof urbanos; contratos y PlayMode urbanos; `Data/Phase9Veldrath/UrbanNpcs_v001`, `UrbanRevision_v002` y `Resources/F9UrbanNpcCatalogue.asset`; herramientas verificables de importación y registro en `Tools/Verification`. Los archivos exactos de proveedores están en VerifiedPayload. `UrbanRevision_v001` se conserva como intento sin uso.

Respaldos: `.phase-backups/Phase9UrbanRevision_20261122_01`, `Phase9UrbanLiveAuthor_20261122_01`, `Phase9UrbanStoreArchives_20261122_01`, `Phase9UrbanIntegration_20261122_01`, `Phase9UrbanRefinement_20261122_01` y `Phase9UrbanBuild_20261122_01`. Los manifiestos conservan hashes; la escena vacía original se conservó en `Assets/Game/Diagnostics/EditorSessionBackups/Untitled_20261122_01.unity`, fuera del flujo de campaña y de la lista de escenas de build.

## Prueba manual y límites

Abrir [Edrath.exe](../../Builds/Windows/edrath-f9-cumulative-20261122-02/Edrath.exe), usar la campaña normal con nueva partida o Continuar, abrir el mapa con **M** y dirigirse a los dos asentamientos. **E** interactúa con los mostradores; **I** abre el inventario. Revisar calles, salidas, muros, cada comerciante/herrero y el boticario original; caminar fuera de las ciudades y observar césped y río desde los puentes.

[Galería de revisión](UrbanRevisionReview/index.html). Distingue hoja de sprites, vistas de geometría temporales y cámara real del ejecutable. Las capturas de cámara fuera de pantalla no incluyen Canvas superpuestos; la apertura de interfaces y el cursor se comprobaron mediante el estado real, y conviene revisarlos manualmente en la build.

Queda pendiente la aceptación artística humana: densidad, escala, aspecto de las calles/orillas, coherencia de los modelos con los sprites y comodidad del recorrido. El agua está adaptada sin reflexión experimental ni dependencia de depth/opaque de cámara; no se presenta como simulación avanzada. No se añadieron interiores, población ambiental completa ni narración nueva. No se cierra F9 por superar pruebas técnicas.
"""
    (ROOT / "Docs/Phase9/UrbanRevisionReport.md").write_text(report, encoding="utf-8")
    state_path = ROOT / "Docs/DevelopmentRoadmap/CurrentTaskState.json"
    state = load(state_path)
    state["phase9UrbanStoreRevisionTask"] = {"dateLocal": "2026-11-22", "authority": "Usuario: ciudades/estructuras/muros, césped y agua gratuitos de Asset Store, NPC diferentes; descargas confirmadas y continuar", "status": "Integración acumulativa candidata y verificación ejecutadas; pendiente aceptación artística humana", "report": "Docs/Phase9/UrbanRevisionReport.md", "gallery": "Docs/Phase9/UrbanRevisionReview/index.html", "build": build["output"], "scene": "Assets/Scenes/VeldrathReference.unity", "budgetUSD": 0, "assetStorePackages": [167010, 138810, 191449], "upmDependenciesAdded": 0, "houses": [20, 20], "wallSegments": 122, "additionalGrassInstances": 67473, "serviceNpcIdentities": 4, "verification": summary, "phaseClosed": False, "humanReviewPending": True, "phase10Started": False}
    state_path.write_text(json.dumps(state, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    usage = ROOT / "Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md"
    with usage.open("a", encoding="utf-8") as f:
        f.write(f"\n\n## 22/11/2026 — revisión urbana F9 autorizada\n\nAplicadas unity-3d-models (asset-classes, budgets y model-audit), unity-3d-level (terrain, prefab-architecture), unity-package-management, unity-cli, unity-debug, game-designer, art-asset-registry (schema/workflow) y unity-navigation (recogida de fuentes, recipes). Reutilizados NavMesh, instancias de vegetación, compositor2D, Boot/guardado y puente local de ejecución. Tres paquetes gratuitos descargados por el usuario e importación filtrada verificable; sin UPM, APIs pagadas ni software nuevo. Editor sin Pipeline disponible: refresco nativo de menú sin activar ventana, ejecución fija por el puente existente.\n\nResultado actual: {edit['passed']}/{edit['passed']} EditMode en seis ensamblados,3/3 PlayMode, build {build['result']} ({build['errors']} errores/{build['warnings']} advertencias) y pruebas nativas con salidas0. Evidencia/limitaciones: [UrbanRevisionReport](../../Phase9/UrbanRevisionReport.md), [resumen](../../Phase9/Evidence/UrbanRevision_20261122_01/CurrentVerificationSummary.json). Fallos iniciales conservados, incluida navegación que omitía la nueva raíz, corregida y repetida. La hoja de NPC es una composición de píxeles de assets, las vistas diagnósticas no alteran cámara y las de ejecutable son renders offscreen. Sin presupuesto3D humano calibrado ni aceptación artística automática. F9 abierta, F2 intacta, F10 no iniciada.\n")
    previous = ROOT / "Docs/Phase9/FreeAssetImplementationReport.md"
    backup = ROOT / ".phase-backups/Phase9UrbanIntegration_20261122_01/FreeAssetImplementationReport.before.md"
    if not backup.exists():
        backup.write_bytes(previous.read_bytes())
    with previous.open("a", encoding="utf-8") as f:
        f.write("\n\nActualización22/11/2026: el usuario solicitó reemplazar la presentación de asentamientos por recursos gratuitos de Asset Store, más césped/agua y NPC distintos. La revisión posterior, sus resultados actuales y la nueva build02 están en [UrbanRevisionReport.md](UrbanRevisionReport.md). Los contadores y la build01 de este informe quedan como evidencia histórica, no acreditan por sí solos la revisión nueva.\n")
    print(json.dumps(summary, ensure_ascii=False))


if __name__ == "__main__":
    main()
