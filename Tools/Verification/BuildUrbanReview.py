"""Local review gallery: distinguish diagnostic art views from actual player camera renders."""
from pathlib import Path
import html
import json

ROOT = Path(__file__).resolve().parents[2]
E = ROOT / "Docs/Phase9/Evidence/UrbanRevision_20261122_01"
OUT = ROOT / "Docs/Phase9/UrbanRevisionReview"
assert json.loads((E / "Native-Urban-01/result.json").read_text())["completed"]
OUT.mkdir(exist_ok=True)
prefix = "../Evidence/UrbanRevision_20261122_01/"
groups = [
    ("Cámara real del ejecutable nuevo", "Renders de la cámara de juego en la build02, con la niebla y presentación normales. Son capturas offscreen; no incluyen Canvas superpuesto.", [
        ("Native-Urban-01/City1-arrival.png", "Primera ciudad: llegada"), ("Native-Urban-01/City2-arrival.png", "Segunda ciudad: llegada"),
        ("Native-Urban-01/City1-gate.png", "Primera ciudad: salida recorrida con el motor real"), ("Native-Urban-01/City2-gate.png", "Segunda ciudad: salida recorrida con el motor real"),
        ("Native-Urban-01/City1-service6.png", "Herrero de la primera ciudad"), ("Native-Urban-01/City2-service4.png", "Comerciante de la segunda ciudad")]),
    ("Geometría de la escena integrada", "Cámara temporal de inspección, niebla desactivada solo en memoria y vegetación visible a160m. No cambia ni representa la cámara de juego.", [
        ("City1-overview03.png", "Primera ciudad:20 edificios y muros"), ("City2-overview03.png", "Segunda ciudad:20 edificios y muros"),
        ("City1-street03.png", "Casas y calles"), ("StoreWaterAndGrass03.png", "Río y puente conservado")]),
    ("NPC: bancos de sprites reales", "Hoja de píxeles point-scaled, no screenshot de juego. Filas: comerciante1, herrero1, comerciante2, herrero2. Ocho columnas corresponden a las vistas existentes. Silueta y ropa independientes; sin usar el banco del boticario.", [
        ("NpcEightDirections03.png", "Cuatro perfiles, ocho direcciones")]),
    ("Controles positivos y negativos en el ejecutable", "Misma cámara diagnóstica y tiempo escalado congelado; fotogramas distintos con el elemento activado/desactivado. Estas comparaciones prueban contribución visible, no aprobación artística.", [
        ("Native-Urban-01/VisualControls/Grass-on.png", "Césped activado"), ("Native-Urban-01/VisualControls/Grass-off.png", "Césped desactivado"),
        ("Native-Urban-01/VisualControls/Water1-on.png", "Agua activada, ubicación1"), ("Native-Urban-01/VisualControls/Water1-off.png", "Agua desactivada, ubicación1")]),
]
content = []
for title, scope, figures in groups:
    rows = []
    for path, caption in figures:
        assert (E / path).is_file(), path
        url = prefix + path
        rows.append(f'<figure><a href="{html.escape(url)}"><img loading="lazy" src="{html.escape(url)}" alt="{html.escape(caption)}"></a><figcaption>{html.escape(caption)}</figcaption></figure>')
    content.append(f'<section><h2>{html.escape(title)}</h2><p>{html.escape(scope)}</p><div class="grid">{"".join(rows)}</div></section>')
document = '''<!doctype html><html lang="es"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Veldrath — revisión urbana</title><style>
body{margin:0;background:#111b1b;color:#dce2d9;font:17px/1.55 system-ui,sans-serif}main{max-width:1300px;margin:auto;padding:28px}h1,h2{color:#ead7a8}a{color:#b8d8cb}p{max-width:1000px}section{margin-top:42px;border-top:1px solid #40534a;padding-top:18px}.grid{display:grid;grid-template-columns:repeat(auto-fit,minmax(430px,1fr));gap:18px}figure{margin:0;background:#1a2827;padding:10px}img{width:100%;height:auto;display:block}figcaption{padding:10px 3px}.notice{border-left:4px solid #b7a06e;padding:12px 20px;background:#24312a}@media(max-width:520px){.grid{grid-template-columns:1fr}main{padding:14px}}
</style><main><h1>Veldrath: ciudades, vegetación, agua y NPC</h1><p>Revisión autorizada del22/11/2026. Recursos gratuitos de Asset Store integrados en la campaña existente.</p><p class="notice">Candidato para revisión humana. F9 abierta, F2 sin cambios y F10 sin iniciar. Las pruebas técnicas no aprueban automáticamente la dirección artística.</p><p><a href="../../../Builds/Windows/edrath-f9-cumulative-20261122-02/Edrath.exe">Abrir build02</a> · <a href="../UrbanRevisionReport.md">Informe</a> · <a href="../Evidence/UrbanRevision_20261122_01/CurrentVerificationSummary.json">Resultados reales</a></p><p>En el juego: campaña normal → <b>M</b> para el mapa → asentamientos. <b>E</b> para interactuar, <b>I</b> para inventario. Revisar también los seis servicios, el mouse, las salidas y los puentes.</p>'''+"".join(content)+"</main></html>"
(OUT / "index.html").write_text(document, encoding="utf-8")
print("Gallery created:", OUT / "index.html")
