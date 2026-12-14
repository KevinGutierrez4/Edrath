import pathlib,json,datetime,shutil,hashlib,re
root=pathlib.Path(__file__).resolve().parents[2];docs=root/'Docs/Phase6';e=docs/'Evidence/ModelIntegration-20261115-01';lane=root/'.phase-tests/Phase5Mandate-20261114-01';build='phase6-inventory-build-20261116-08';target=root/'Builds/Windows'/build
assert (target/'Edrath.exe').exists()
for name in ['context-edit-final-02','context-play-final']:
    data=json.loads((e/(name+'.json')).read_text());assert data['valid'] and data['tests']['failed']=='0'
native=json.loads((e/'context-native-01/result.json').read_text());assert native['completed'] and native['passed']==184 and native['failed']==0 and native['runtimeErrors']==0
assert json.loads((e/'context-native-01/execution.json').read_text())['exitCode']==0
assert json.loads((e/'BuildSourceFingerprint.json').read_text())['match']
shutil.copy2(lane/'Docs/Phase6/Evidence/Implementation-20261115-01'/ (build+'.json'),e/'BuildReceipt.json')
(target/'Abrir-Fase6-Modelos.cmd').write_bytes(b'@echo off\r\nstart "" "%~dp0Edrath.exe" -force-d3d11\r\n')
(target/'LEEME.md').write_text('''# Edrath: El Último Mandato — revisión F6

Abrir `Abrir-Fase6-Modelos.cmd` para usar D3D11, API comprobada en esta entrega. En el menú, elegir **Inventario y progresión · Fase 6**.

WASD mueve; I abre/cierra mochila; E interactúa con la fuente seleccionada. Esc/I cierra el contexto. El cofre tiene depósito y retirada con cantidad; la mesa fabrica; la herrería mejora; el comerciante compra/vende; mineral/planta se agotan y regeneran; el pedestal usa una entrega de ensayo, sin misión narrativa nueva.

**Opciones de ensayo → Guardar / Cargar** persiste el ensayo aislado. No se cambió la partida de campaña. La mesa del descanso original conserva su fabricación contextual.

Verificado: 59 EditMode, 42 PlayMode y 184 comprobaciones del EXE. BuildReport cero errores/advertencias. Capturas reales e informes: `Docs/Phase6/ModelIntegrationGallery.html`, `Phase6ModelIntegrationReport.md`, `Phase6InteractionReport.md`, `Phase6InventoryUIReport.md`.

No se declara aceptación artística ni cierre de F6; no se inicia F7. Builds anteriores y respaldos conservados.
''',encoding='utf-8')
progress=e/'Progress.md'
progress.write_text('''# Estado final — integración F6

16 de noviembre de 2026. Trabajo técnico finalizado para revisión, F6 abierta, sin F7. No reanudar la antigua pausa de F2 por inferencia.

- Fuentes/modelos/materiales integrados, cofre previo conservado; ID y GUID existentes.
- Contratos persistentes extendidos y ventanas contextuales verificadas; mesa del descanso reutiliza fabricación.
- 59/59 EditMode final-02; 42/42 PlayMode final; 184/184 EXE, cero errores runtime y salida 0. Los intentos fallidos quedan conservados.
- Build Windows phase6-inventory-build-20261116-08 publicada con hashes verificados, D3D11. No borrar build07 ni respaldos.
- Galería ModelIntegrationGallery.html con framebuffer Windows real y renders diagnósticos separados. Tres informes requeridos completos; aprobación visual humana pendiente.
- Materiales probados normalizaron solo alias _MainTex/_BaseMap. Backup específico, igualdad de 5.521 entradas de contenido con la copia probada. Sin cambios de combate, cámara, Cartoon FX o C1/C2.
- Documentación central/checklist/GDD no editados; discrepancia de estado de F6 explicada en la auditoría.

Consultar ChangeManifest.json, BuildSourceFingerprint.json, BuildReceipt.json, context-build-publication.json y los recibos de pruebas. Detener el ejecutor de cola con QueuePhase6Verification.py stop context-stop; no continuar otra fase sin la autorización correspondiente.
''',encoding='utf-8')
usage=root/'Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md'
with usage.open('a',encoding='utf-8') as f:f.write('''
## 2026-11-15/16 — F6: modelos aportados e interfaces contextuales

- Autoridad: solicitud SourceInstruction.original.txt en Docs/Phase6/Evidence/ModelIntegration-20261115-01. Checklist Maestro Definitivo/GDD leídos; discrepancia con el estado central documentada sin editarlo. F6 continúa abierta, sin F7.
- Skills usadas y leídas: unity-3d-models (asset-classes, budgets, model-audit, import-and-decimate); unity-interaction (contrato/detección); unity-game-ui → unity-ui-ugui (code-built-ui y comprobaciones de visibilidad/layout); unity-debug (harness-trust, editor-control, cli-harness, visual-checks); art-asset-registry (workflow/schema). Computer-use para intentar actualizar la instancia abierta: el atajo devolvió timeout; la autoría posterior sí quedó confirmada por el recibo del Editor, sin deducir éxito de ese timeout. No se usaron agentes delegados.
- Herramientas reales: PowerShell/Node, Python del Blender portátil ya instalado, Blender 4.5.15 existente, APIs de Unity 6000.5.5f1 y copia aislada existente, Test Runner/BuildPipeline y EXE Windows D3D11. Sin instalaciones, cuentas, APIs externas, descargas ni cambios de paquetes.
- Resultado: seis FBX identificados con renders y mapas PBR exactos; cofre anterior conservado. Root/GUID/IDs preservados, URP Lit, proxies separados, paso central corregido con el motor/cápsula real. Extensión de InventorySession/DTO y vistas específicas, mismo bloqueo de entrada y monedero. Recogida con efecto de escala y reloj P0; entrega de ensayo existente sin canon nuevo.
- Pruebas: 59/59 EditMode final-02, 42/42 PlayMode final, 184/184 nativas con cero errores y salida 0, BuildReport 0/0. Puntero/teclado/mando virtuales y EventSystem, sin equivalencia física/Alt+Tab. Framebuffer Windows 1280×720 revisado; no se atribuye una matriz nueva de cuatro resoluciones. Fallos de compilación/fixtures y bloqueo real entre estaciones preservados y explicados en informes.
- Respaldo .phase-backups/Phase6ModelIntegration_20261115_01, fuentes Downloads/raw iguales a hashes iniciales. Solo alias URP probado _MainTex normalizado en seis materiales, con copia previa. 5.521 entradas de contenido coinciden con la build ejecutada. Ledger append-only: candidatos, sin aprobación humana; check global sigue fallando por 3.290 errores/22 advertencias fuera de los nuevos IDs/modelos.
- Informes: Docs/Phase6/Phase6ModelIntegrationReport.md, Phase6InteractionReport.md, Phase6InventoryUIReport.md y ModelIntegrationGallery.html. Build nueva 08 conservando 07; pendientes: valoración humana, presupuesto de producción/licencia de distribución de modelos no especificados y contenido narrativo futuro autorizado. Sin cambios de protagonista, animaciones, cámara, combate, Cartoon FX o C1/C2.

''')
links=[];broken=[]
for p in [docs/'Phase6ModelIntegrationReport.md',docs/'Phase6InteractionReport.md',docs/'Phase6InventoryUIReport.md']:
    for link in re.findall(r'\]\(([^)]+)\)',p.read_text(encoding='utf-8')):
        if '://' in link:continue
        actual=p.parent/link;links.append(dict(document=p.name,target=link,exists=actual.exists()))
        if not actual.exists():broken.append(str(actual))
(e/'DeliveryValidation.json').write_text(json.dumps(dict(utc=datetime.datetime.now(datetime.timezone.utc).isoformat(),links=links,broken=broken,build=build,visualReview='Technical reading of seven native framebuffer captures and prop/gather renders; no human acceptance'),indent=2),encoding='utf-8')
assert not broken,broken
print(json.dumps(dict(build=build,edit=59,play=42,native=184,links=len(links),broken=broken)),flush=True)
