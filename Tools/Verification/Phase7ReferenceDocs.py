"""Record the supplied reference and supersede the earlier unavailable-file note."""
import pathlib, json, shutil
root=pathlib.Path(__file__).resolve().parents[2]
docs=root/'Docs/Phase7'; evidence=docs/'Evidence/20261116-01'
old=docs/'VideoReferenceAnalysis.md'; archive=evidence/'VideoReferenceAnalysis.initial-unavailable.md'
if not archive.exists():shutil.copy2(old,archive)
metadata=json.loads((evidence/'VideoReference/Metadata.json').read_text(encoding='utf-8'))
old.write_text('''# Referencia de video — análisis visual y adaptación

16 de noviembre de 2026. La búsqueda inicial por el título no encontró el tutorial. El usuario aportó posteriormente «WhatsApp Video 2026-11-16 at 01.04.43 (1).mp4»; esta inspección sustituye aquella limitación. Se conserva el informe inicial en Evidence.

Fuente local: C:/Users/Kevin/Downloads/WhatsApp Video 2026-11-16 at 01.04.43 (1).mp4.
SHA256: `'''+metadata['sha256']+'''`. Vídeo 1280×720, 29,97 fps; contenedor de 449,502041 segundos. El intervalo de fotogramas decodificados por Blender mide 449,34936 segundos. Inspección visual por fotogramas indexados, sin transcripción ni afirmación de haber escuchado la narración completa. [Metadatos y fotogramas](Evidence/20261116-01/VideoReference/Metadata.json). Se añadió una imagen final a 446 s mediante ffmpeg ya instalado.

| Tiempo aproximado | Observación directa | Adaptación a Edrath |
|---|---|---|
| 00:10–00:40 | Proyecto Universal 3D, Unity 6000.1.10f1 y recursos Nature Free; aparecen AllSky y controlador en primera persona | Conservar proyecto existente, Unity 6000.5.5f1, URP 17.5.0 y Cinemachine 3.1.7. No instalar esos recursos |
| 01:00–01:20 | Terrain gris y pincel elevar/bajar | Terrain real de 96×112 m con colinas, depresión y corredores transitables; escala de trabajo, no canon |
| 01:40–02:00 | Capas de hierba y tierra, mezcla mediante pinceles | Cuatro capas de senda, suelo forestal, musgo y piedra; composición ligada a rutas/pendientes |
| 02:25–03:15 | Prototipo de hierba, ancho/alto variables y pintura de parches | Vegetación Pixel Art transparente nueva y densidad por familia; no copiar verde brillante ni Terrain de 1000×1000×600 |
| 03:40–04:55 | Selección y distribución de árboles, hierba y flores | Árboles secos/retorcidos, bordes de senda, claros y agrupaciones; recorte alfa URP propio |
| 06:10–07:00 | Cielo nublado, profundidad ambiental, rocas e hito central | Ambiente oscuro legible e hitos naturales; no copiar piedra rúnica ni inventar significado narrativo |
| 07:26 | Cierre del presentador | Sin procedimiento adicional atribuido |

En varios fotogramas aparece un aviso de Nature/Soft Occlusion para árboles/hongos. No se trasladará ese shader a URP: se probarán SpriteRenderer, profundidad 3D y recorte alfa, con orientación según familia. Tampoco se reemplazarán los controles por el controlador de primera persona del tutorial.

La referencia aporta un proceso de construcción, no pruebas de navegación, rendimiento o persistencia para Edrath. Se verificarán por separado en Unity y en Windows, manteniendo la aceptación artística humana pendiente.
''',encoding='utf-8')
p=docs/'InitialAuditAndPlan.md';s=p.read_text(encoding='utf-8');s+='\nActualización de referencia: el usuario aportó después el archivo local de WhatsApp. Se inspeccionaron fotogramas reales y se actualizó [VideoReferenceAnalysis.md](VideoReferenceAnalysis.md); la indisponibilidad anterior es histórica y ya no bloquea el análisis.\n';p.write_text(s,encoding='utf-8')
(docs/'Progress.md').write_text('''# Fase 7 — estado de trabajo

2026-11-16. Encargo: primer escenario de referencia de Veldrath; no cierre automático ni F8.

- Etapa 1: auditoría/plan y respaldo previo verificado de 5.902 archivos. Video aportado posteriormente e inspeccionado por fotogramas; análisis actualizado.
- Etapa 2: en preparación. Terrain real, rutas y navegación; recorrido con el motor existente antes de decorar.
- Etapas 3–7: pendientes. No se presentan sprites, pruebas ni build nuevos como terminados.

Preservar protagonista, paleta, ocho direcciones, controles, Cinemachine, combate/P0, Cartoon FX y C1/C2. GDD, maestro y estado central sin editar. Dependencias narrativas de la slice completa pendientes, sin inventar canon.
''',encoding='utf-8')
p=root/'Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md'
with p.open('a',encoding='utf-8') as f:f.write('''\n## 2026-11-16 — F7, auditoría, referencia y comienzo de terreno

- Autoridad: encargo F7 aportado por el usuario, idéntico en adjuntos d2d29ca0/8a07aaa7. Estado central/maestro y GDD consultados; discrepancias de cierres documentadas, sin editar esas fuentes. No se inicia F8 ni se concede aceptación artística.
- Skills: unity-game-brief, unity-3d-level (terrain), unity-cli; unity-navigation, unity-lighting y unity-profiling consultadas para el plan. imagegen y art-asset-registry preparadas para la biblioteca, aún sin generación nueva. Computer-use leído para actualizar la instancia existente cuando corresponda; no agentes delegados.
- Herramientas reales hasta esta entrada: PowerShell, Python/Blender 4.5.15 existente y ffmpeg/ffprobe ya instalados para fotogramas y metadatos locales. Sin instalación de paquetes ni servicios externos. Referencia visual indexada; no transcripción de audio.
- Respaldo previo Phase7Before_20261116_01: 5.902 archivos cotejados. Plan de Terrain 96×112 m derivado del motor, cuatro capas/rutas; pruebas y build de F7 todavía pendientes. Evidencia en Docs/Phase7/Evidence/20261116-01.
''')
print('Reference analysis, progress and usage recorded.')
