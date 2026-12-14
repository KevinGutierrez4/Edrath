from pathlib import Path
import json,hashlib,shutil,sys,copy,html
R=Path('C:/Users/Kevin/EDRARH');W=R/'.phase-work/NivoriaAtlasExpansion_20261207';REL='.phase-evidence/NivoriaBridgeBackdrop_20261207';D=R/REL
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def save(p,o):p.write_text(json.dumps(o,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
def main():
    edit=read(W/'Runs/atlas-expanded-edit-12/Result.json');play=read(W/'Runs/atlas-expanded-play-10/Result.json');build=read(W/'BuildResult.json');native=read(W/'Native/atlas-expanded-native-04/Receipt.json')
    assert all(v['success'] for v in [edit,play,build,native]) and '-04/' in build['path']
    sources=[s for s in read(W/'Runs/atlas-expanded-play-10/SourcesBefore.json') if not s['path'].startswith('Assets/Game/Scripts/Phase11/')];assert all(sha(R/s['path'])==s['sha256'] for s in sources)
    backup=R/'.phase-backups/NivoriaBridgeBackdrop_20261207_01';originals=read(backup/'Manifest.json');assert all(sha(backup/s['path'])==s['sha256'] for s in originals)
    prev=read(R/'.phase-evidence/NivoriaAtlasExpansion_20261207/ChangedFiles.json');layout=next(s for s in prev['files'] if s['path']=='Assets/Game/Scripts/Runtime/Exploration/NivoriaAtlasLayout.cs');assert sha(R/layout['path'])==layout['sha256']
    D.mkdir(exist_ok=False);images=[]
    after=sorted(p.parent for p in (W/'Evidence').glob('*/AtlasExpansion.json'))[-1];mountain=sorted(p.parent for p in (W/'Evidence').glob('Entrances-*/Entrances.json'))[-1]
    for name,source in [('Before',R/'.phase-evidence/NivoriaEntranceScale_20261207/After'),('After',after)]:
        (D/name).mkdir()
        for i in range(4):p=D/name/f'Entrance-{i}.png';shutil.copy2(source/p.name,p);images.append(p)
    (D/'Bridge').mkdir()
    for name,source in [('Before.png',R/'.phase-evidence/NivoriaEntranceScale_20261207/Mountain/Mountain-bridge.png'),('After.png',mountain/'Mountain-bridge.png'),('Overview.png',mountain/'Mountain-overview.png'),('Build.png',W/'Native/atlas-expanded-native-04/Campaign/Ascent-entry-bridge.png')]:
        p=D/'Bridge'/name;shutil.copy2(source,p);images.append(p)
    for name in ['BuildResult.json','BuildMessages.txt','VisualReview.json']:shutil.copy2(W/name,D/name)
    shutil.copy2(W/'Native/atlas-expanded-native-04/Campaign/GeometryBudget.json',D/'GeometryBudget.json')
    previous_geometry=read(W/'Native/atlas-expanded-native-03/Campaign/GeometryBudget.json');geometry=read(D/'GeometryBudget.json')
    changed=[s['path'] for s in originals]+['Assets/Game/Scripts/Phase10/Runtime/NivoriaLandscape.RearScenery.cs'];save(D/'ChangedFiles.json',{'files':[{'path':p,'sha256':sha(R/p)} for p in changed],'backup':backup.relative_to(R).as_posix()})
    save(D/'Integrity.json',{'success':True,'originalBackupFiles':len(originals),'relevantSourcesVerified':len(sources),'atlasLayoutUnchanged':True,'exeSha256':sha(R/build['path'])})
    pairs='<h2>Puente del ascenso</h2><div class="pair"><figure><img src="Bridge/Before.png"><figcaption>Antes: pieza decorativa con torno central</figcaption></figure><figure><img src="Bridge/After.png"><figcaption>Ahora: paso libre y estructura ajustada a la pasarela</figcaption></figure></div>'
    for i,name in enumerate(['Galería de los Náufragos','Observatorio del Cielo Quieto','Fosa del Permafrost','Cripta del Hielo Inmóvil']):
        pairs+='<h2>'+html.escape(name)+'</h2><div class="pair"><figure><img src="Before/Entrance-'+str(i)+'.png"><figcaption>Antes</figcaption></figure><figure><img src="After/Entrance-'+str(i)+'.png"><figcaption>Ahora: fondo con modelos 3D</figcaption></figure></div>'
    gallery='<!doctype html><html lang="es"><meta charset="utf-8"><meta name="viewport" content="width=device-width"><title>Nivoria · puente y fondos 3D</title><style>body{max-width:1500px;margin:25px auto;padding:0 20px;background:#111b25;color:#e1e8ef;font:17px/1.5 system-ui}h1,h2{color:#dfc58f}a{color:#9bdcfa}.pair{display:grid;grid-template-columns:repeat(auto-fit,minmax(min(100%,480px),1fr));gap:20px}figure{margin:0;background:#20333f;padding:10px}img{width:100%;height:auto}figcaption{padding:7px}</style><h1>Puente funcional y fondos con profundidad</h1><p>Capturas reales de Unity y del ejecutable. <a href="Report.md">Informe y pruebas</a>. La escala de las entradas y la distribución ampliada del mapa se conservan.</p>'+pairs+'<h2>Ascenso y vista de la build</h2><figure><img src="Bridge/Overview.png"><figcaption>Fondo montañoso 3D del ascenso.</figcaption></figure><figure><img src="Bridge/Build.png"><figcaption>Acceso al puente en el ejecutable acumulativo nuevo.</figcaption></figure><p>Revisión artística humana pendiente. Fase 10 abierta.</p></html>'
    (D/'Gallery.html').write_text(gallery,encoding='utf8')
    report=f'''# Nivoria — puente transitable y fondos 3D

7 de diciembre de 2026. **Integrado en la campaña acumulativa; Fase 10 abierta y aceptación artística humana pendiente.** [Galería antes/después](Gallery.html), [archivos modificados](ChangedFiles.json), [integridad](Integrity.json), [build silenciosa](../../{Path(build['path']).parent.as_posix()}/Jugar-sin-sonido.cmd).

## Cambios

La pieza importada de puente era una composición corta con un torno en el eje del paso. Su presencia en la entrada exterior y en el acceso al ascenso transmitía un paso cerrado y no correspondía a la pasarela real. Se conserva el recurso original y se retiran únicamente sus instancias de esos accesos. El exterior conserva una puerta abierta y el puente continuo; el ascenso recibe un modelo 3D propio de seis por doce metros, con vigas inferiores, arriostramientos, pilas y anclajes laterales, cables curvos y tirantes. La colisión y los tablones transitables continúan perteneciendo al recorrido existente; no hay torno ni travesaño en el paso central.

Las cuatro entradas reciben fondos con siete macizos montañosos 3D cada una, crestas asimétricas y superficies continuas de roca y nieve. El puerto añade un naufragio secundario; el Observatorio, torres lejanas; la Cripta, restos funerarios; Permafrost, restos de apoyos de expedición. El ascenso tiene diez macizos adicionales detrás y a los lados del recorrido. Se reutilizan modelos y materiales locales y se modelan las montañas y el puente mediante mallas 3D propias. No se utilizaron láminas planas como fondos ni se gastaron créditos de Tripo. Los árboles 2D, modelos originales, cámaras, protagonista, mapa, interiores y progreso se conservan. La ampliación anterior de las entradas ×1,30 permanece.

Los fondos no añaden colisiones ni navegación. [Geometría residente medida en el ejecutable](GeometryBudget.json); estos números no certifican un presupuesto de GPU ni equivalen a perfilado en el equipo objetivo.

## Geometría medida en el mismo recorrido nativo

| Métrica residente | Build anterior 03 | Build nueva 04 |
|---|---:|---:|
| Triángulos instanciados | {previous_geometry['instantiatedTriangles']} | {geometry['instantiatedTriangles']} |
| Vértices instanciados | {previous_geometry['instantiatedVertices']} | {geometry['instantiatedVertices']} |
| Renderizadores activos en la muestra | {previous_geometry['activeRenderers']} | {geometry['activeRenderers']} |
| Luces puntuales residentes | {previous_geometry['pointLights']} | {geometry['pointLights']} |

Incluye objetos residentes de todo Nivoria, incluso sectores inactivos. No equivale a triángulos visibles por fotograma ni a FPS.

## Fallos iniciales y correcciones

La primera pasada obtuvo 76/76 EditMode y 6/7 PlayMode. La prueba de entradas aun exigia Model_Bridge, la pieza retirada por peticion del usuario. Se actualizo ese requisito para exigir su ausencia y comprobar la nueva estructura de suspension, sin retirar los recorridos fisicos ni el control positivo de colision. La primera revision visual tambien rechazo macizos demasiado conicos y franjas de nieve artificiales: se sustituyeron por crestas erosionadas con varios picos y nieve segun altura y pendiente. La pasada intermedia play-08 no certifica la entrega: su comprobacion de numero de renderizadores no contemplaba la consolidacion estatica existente; se retiro ese recuento fragil y se conservaron las pruebas del recorrido real, colision y presencia de apoyos. Sus fuentes cambiaron durante esa ejecucion y esto queda registrado; solo los recibos finales siguientes se certifican. El intento play-09 no llego a ejecutar pruebas por ocupacion simultanea de Unity por Fase 11 y no cuenta como aprobado. Las evidencias y resultados iniciales se conservan.

## Verificación ejecutada

- EditMode: **{edit['counts']['passed']}/{edit['counts']['total']}**, sin omisiones. [Recibo](../../.phase-work/NivoriaAtlasExpansion_20261207/Runs/atlas-expanded-edit-12/Result.json).
- PlayMode: **{play['counts']['passed']}/{play['counts']['total']}**, sin omisiones. Comprueba cuatro fondos, ausencia del modelo decorativo central, caminos con control positivo de bloqueo, ocho rutas recorridas, puente/ascenso/descenso, enemigos aéreos, pausa, muerte y guardado/Continuar. [Recibo](../../.phase-work/NivoriaAtlasExpansion_20261207/Runs/atlas-expanded-play-10/Result.json).
- Windows x64: **{build['result']}**, {build['errors']} errores y {build['warnings']} advertencias. [Build](BuildResult.json), [mensajes](BuildMessages.txt).
- Ejecutable: **{native['campaign']['passed']} comprobaciones aprobadas**, {native['campaign']['failed']} fallidas y {native['campaign']['runtimeErrors']} errores de ejecución; {native['status']['passed']} comprobaciones de estados y {native['repertoire']['patterns']} patrones. [Recibo](../../.phase-work/NivoriaAtlasExpansion_20261207/Native/atlas-expanded-native-04/Receipt.json).

Intentos conservados: [play-07: 6/7](../../.phase-work/NivoriaAtlasExpansion_20261207/Runs/atlas-expanded-play-07/Result.json), [play-08: 6/7 y cambio de fuentes](../../.phase-work/NivoriaAtlasExpansion_20261207/Runs/atlas-expanded-play-08/Result.json), [play-09: no ejecutado por ocupación de Unity](../../.phase-work/NivoriaAtlasExpansion_20261207/Runs/atlas-expanded-play-09/Result.json). No se suman a las aprobaciones finales.

Estas ejecuciones usan partidas aisladas, no la partida personal. No sustituyen el juicio artístico humano. Las advertencias heredadas y cualquier fallo real de estas ejecuciones permanecen en sus logs; no se cuentan pruebas sin ejecución. Se conservan builds e imágenes anteriores y los respaldos SHA256 de los tres archivos originales.

## Cómo probar y límites

Abrir la build silenciosa, viajar a Nivoria y revisar los cuatro accesos. En Permafrost cruzar la puerta, entrar al ascenso y caminar por el centro del primer puente; comprobar sus apoyos laterales y el fondo de las montañas. Comparar las capturas de la galería. Pendientes aceptación artística humana, observación desde ángulos libres y perfilado GPU objetivo. No se cierra Fase 10 ni se modifica Fase 11.
'''
    (D/'Report.md').write_text(report,encoding='utf8')
    sys.path.insert(0,'C:/Users/Kevin/.agents/skills/art-asset-registry/scripts');import registry_ledger as ledger
    lp=R/'ArtDirection/assets.jsonl';latest=ledger.last_by_id(ledger.load(lp));updates=[]
    for ident,old in latest.items():
        if not any(f['path'] in changed for f in old['files']):continue
        row=copy.deepcopy(old);row['ts']=ledger.now_utc();row['status']='candidate';row['note']=REL+'/Report.md; open passage bridge and rear 3D scenery; human acceptance pending'
        for f in row['files']:
            if f['path'] in changed:f['sha256']=sha(R/f['path']);f['bytes']=(R/f['path']).stat().st_size
        assert not ledger.validate(row);ledger.append(lp,row,assign_rev=True,expect_rev=old['rev']);updates.append(ident)
    new=[]
    for ident,kind,files in [('nivoria/bridge-backdrop-models-20261207-v001','mesh',[(changed[-1],'source'),(changed[-1]+'.meta','source')]),('nivoria/bridge-backdrop-review-20261207-v001','qa-sheet',[(p.relative_to(R).as_posix(),'preview') for p in images]+[(REL+'/Gallery.html','preview')])]:
        row={'schema':1,'id':ident,'rev':1,'ts':ledger.now_utc(),'kind':kind,'status':'candidate','source':'authored','parent':['nivoria/bridge-approach-kit-20261207-v001'],'files':[{'path':p,'role':role,'sha256':sha(R/p),'bytes':(R/p).stat().st_size} for p,role in files],'note':REL+'/Report.md; human art acceptance pending'};assert not ledger.validate(row);ledger.append(lp,row,assign_rev=True,expect_rev=0);new.append(ident)
    save(D/'Registry.json',{'updatedIds':updates,'newIds':new})
    p=R/'Docs/DevelopmentRoadmap/CurrentTaskState.json';state=read(p);state['phase10NivoriaBridgeBackdrop']={'dateLocal':'2026-12-07','authority':'Kevin: bridge unusable, fix and add 3D models behind entrances','status':'Integrated and verified; human art review pending','phaseClosed':False,'humanArtApproved':False,'compilationVerified':True,'mapLayoutUnchanged':True,'uniformEntranceScale':1.3,'report':REL+'/Report.md','gallery':REL+'/Gallery.html','build':build['path'],'tests':{'edit':int(edit['counts']['passed']),'play':int(play['counts']['passed']),'native':native['campaign']['passed']},'backup':backup.relative_to(R).as_posix()};tmp=p.with_suffix('.bridge-backdrop.tmp');save(tmp,state);tmp.replace(p)
    with (R/'Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md').open('a',encoding='utf8') as f:f.write('\n\n### 2026-12-07 — Nivoria open bridge and rear 3D scenery\n\nunity-3d-level, unity-debug, unity-3d-models and art-asset-registry consulted/applied for modeled passage, separate route collision, local model reuse, measured geometry, current captures and hashes. No import or external generation; model-audit import pipeline not applicable to runtime authored meshes. Evidence: '+REL+'/Report.md. Existing controllers/camera/map and F11 retained; human art and target GPU evaluation pending.\n')
    save(D/'Delivery.json',{'success':True,'build':build['path'],'edit':int(edit['counts']['passed']),'play':int(play['counts']['passed']),'native':native['campaign']['passed'],'phaseClosed':False,'humanArtApproved':False});print(json.dumps(read(D/'Delivery.json')))
if __name__=='__main__':main()
