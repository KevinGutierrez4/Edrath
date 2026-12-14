import copy,datetime,hashlib,html,json,shutil,sys
from pathlib import Path
R=Path('C:/Users/Kevin/EDRARH');REL='.phase-evidence/NivoriaDungeonExpansion_20261208';D=R/REL;CANON=R/'Docs/Phase10/FourDungeonInteriors_20261208'
def read(p):return json.loads(Path(p).read_text(encoding='utf-8-sig'))
def save(p,v):Path(p).write_text(json.dumps(v,ensure_ascii=False,indent=2)+'\n',encoding='utf8')
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
    edit,play,nativeId=sys.argv[1:4];ed=read(D/'Runs'/edit/'Result.json');pl=read(D/'Runs'/play/'Result.json');na=read(D/'Native'/nativeId/'Receipt.json');build=read(D/'BuildResult.json')
    assert all(x['success'] for x in [ed,pl,na,build]);assert ed['fresh'] and pl['fresh'] and na['fresh'];assert not int(ed['counts']['skipped']) and not int(pl['counts']['skipped']);assert read(D/'VisualReview.json')['readyForBuild']
    sources=read(D/'Runs'/play/'SourcesBefore.json');stable=[s for s in sources if not s['path'].startswith('Assets/Game/Scripts/Phase11/')]
    for s in stable:assert sha(R/s['path'])==s['sha256'],s['path']
    backup=R/'.phase-backups/NivoriaDungeonExpansion_20261208_01';manifest=read(backup/'Manifest.json')
    for s in manifest['files']:assert sha(backup/s['path'])==s['sha256'],s['path']
    for i in range(16):
        source=R/'ArtDirection/derived/3d/NivoriaDungeonExpansion_20261208'/('Prop%02d.fbx'%i);shipped=R/'Assets/Game/Art/NivoriaDungeonExpansion/Models'/source.name;assert sha(source)==sha(shipped)
        oldMeta=(backup/'BeforeResourceRepair'/(source.name+'.meta')).read_text(encoding='utf8');newMeta=Path(str(shipped)+'.meta').read_text(encoding='utf8');assert next(x for x in oldMeta.splitlines() if x.startswith('guid:'))==next(x for x in newMeta.splitlines() if x.startswith('guid:'))
    journey=Path(read(D/'VisualReview.json')['journey']);assert journey.is_dir() and read(journey/'Result.json')['success'];images=sorted(journey.glob('Dungeon*-Room*.png'));assert len(images)==12
    exe=R/build['path'];assert exe.is_file();launcher=exe.parent/'Jugar-sin-sonido.cmd';launcher.write_bytes('@echo off\r\ncd /d "%~dp0"\r\nstart "" "%~dp0Edrath.exe" --edrath-quiet\r\n'.encode('ascii'))
    existing=[s['path'] for s in manifest['files'] if s['path'].startswith('Assets/')];new=[]
    for folder in ['Assets/Game/Art/NivoriaDungeonExpansion','Assets/Game/Resources/Nivoria/DungeonExpansion']:
        new.extend(p.relative_to(R).as_posix() for p in (R/folder).rglob('*') if p.is_file())
    for p in (R/'Assets/Game/Scripts/Phase10').rglob('*Dungeon*.cs*'):new.append(p.relative_to(R).as_posix())
    for file in ['NivoriaNativeVerification.Expeditions.cs','NivoriaNativeVerification.Expeditions.cs.meta']:
        p=R/'Assets/Game/Scripts/Phase10/Runtime'/file
        if p.exists():new.append(p.relative_to(R).as_posix())
    changed=sorted(set(existing+new));save(D/'ChangedFiles.json',{'existingModified':[p for p in existing if sha(R/p)!=next(s['sha256'] for s in manifest['files'] if s['path']==p)],'files':[{'path':p,'sha256':sha(R/p),'bytes':(R/p).stat().st_size} for p in changed],'tools':[p.relative_to(R).as_posix() for p in (R/'Tools/Phase10').glob('*Dungeon*')]})
    save(D/'Integrity.json',{'success':True,'backupFilesVerified':len(manifest['files']),'testedSourcesVerified':len(stable),'movedSourceMeshesVerified':16,'exeSha256':sha(exe),'phase11Scope':'Concurrent sources retained; not certified here'})
    names=['Galería de los Náufragos','Observatorio del Cielo Quieto','Fosa del Permafrost','Cripta del Hielo Inmóvil'];roomNames=[['Bodega de carga','Cámara de sentinas','Dependencias del capitán'],['Sala del planetario','Lente glacial','Archivo astronómico'],['Galería de cadenas','Santuario de las corrientes','Anclaje del abismo'],['Primer portador','Nombre borrado','Memoria del sepulcro']]
    parts=['<!doctype html><html lang="es"><meta charset="utf-8"><meta name="viewport" content="width=device-width"><title>Edrath · cuatro interiores de Nivoria</title><style>body{margin:32px auto;max-width:1500px;background:#101a23;color:#e2edf1;font:17px system-ui;padding:0 20px}a{color:#9dddf1}section{margin:34px 0}.grid{display:grid;grid-template-columns:repeat(auto-fit,minmax(350px,1fr));gap:18px}figure{margin:0;background:#1d2b36;padding:10px;border-radius:9px}img{width:100%;height:auto}figcaption{padding:8px 0}h1{color:#bde4ec}small{color:#abbec7}</style><h1>Nivoria · cuatro interiores ampliados</h1><p>Capturas reales del juego. Doce salas nuevas; dieciséis modelos de un lote Tripo. Revisión técnica completada; aceptación artística humana pendiente.</p><p><a href="Report.md">Informe y límites</a> · <a href="ChangedFiles.json">Archivos</a> · <a href="AttemptHistory.md">Intentos y fallos conservados</a> · <a href="Integrity.json">Integridad</a></p>']
    for id in range(4):
        parts.append('<section><h2>'+names[id]+'</h2><div class="grid">')
        for room in range(3):
            image=journey/('Dungeon%d-Room%d.png'%(id,room));relative=image.relative_to(D).as_posix();parts.append('<figure><a href="'+relative+'"><img loading="lazy" src="'+relative+'"></a><figcaption>'+roomNames[id][room]+'</figcaption></figure>')
        parts.append('</div></section>')
    parts.append('<section><h2>Lote de producción</h2><div class="grid"><figure><img src="../../ArtDirection/Generated/NivoriaDungeonExpansion_20261208/CombinedKit.png"><figcaption>Una lámina conjunta de dieciséis piezas.</figcaption></figure><figure><img src="../../ArtDirection/raw/3d/NivoriaDungeonExpansion_20261208/CombinedKit.glb.preview.png"><figcaption>Resultado Studio antes de separar e integrar.</figcaption></figure></div></section><p><small>La duración humana y el balance no se certifican por el tamaño ni por una prueba automatizada. Fase 10 permanece abierta.</small></p></html>')
    (D/'Gallery.html').write_text('\n'.join(parts),encoding='utf8')
    history=(D/'AttemptHistory.md').read_text(encoding='utf8');campaign=na['campaign'];status=na['status'];repertoire=na['repertoire'];broad=read(D/'Runs/dungeon-play-05/Result.json');regional=read(D/'Runs/dungeon-play-06/Result.json')
    report=f'''# Nivoria — ampliación de las cuatro mazmorras

8 de diciembre de 2026. Integrado en la campaña acumulativa de `Assets/Scenes/VeldrathReference.unity`. **Fase 10 abierta; aceptación artística humana pendiente.** [Galería](Gallery.html), [archivos y SHA256](ChangedFiles.json), [integridad](Integrity.json), [build silenciosa](../../{launcher.relative_to(R).as_posix()}).

## Resultado jugable

Cada mazmorra conserva su recorrido principal, requisitos, mecanismos, guardianes, núcleo y recompensas originales. Se añade un ala de exploración de tres cámaras amplias, unidas mediante galerías con portales curvos de ocho metros de paso y una rampa de tres metros hasta la sala superior. Son doce salas nuevas en total. Las alas se conectan lateralmente desde el primer sector del interior; amplían la exploración y no sustituyen los sellos, espejos, plataformas ni encuentros originales.

- **Galería:** bodega, cabrestante, sentina y dependencias del capitán. La estación de bombeo retira agua del mecanismo real existente. La inundación solo daña dentro de su superficie: las cámaras laterales secas quedan exentas. Se conservan deshielo, drenajes y retorno elevado tras el Capitán.
- **Observatorio:** planetario, lente y archivo astronómico; instrumentos móviles con su geometría conservada, órbitas y haces con volumen. Se mantiene el puzzle original de orientación de espejos y la Astrónoma Ciega.
- **Permafrost:** cadenas de descenso, santuario de corrientes y anclaje profundo, con activación térmica temporizada. Conserva la subida exterior por puente/montaña, plataformas congelables y el Gusano.
- **Cripta:** tres memorias funerarias entre sepulcros, columnata, trono y altar. Conserva los Caballeros que protegen los sellos, la Reina y el Núcleo de Escarcha, con sus requisitos de acceso.

Hay dos encuentros adicionales por ala, con los perfiles, navegación, percepción, ataques y coordinación regional ya existentes. Los mecanismos requieren despejar su cámara y seguir la secuencia. Cada ala concede una sola vez 500 XP, tres materiales regionales, 50 monedas y un tónico; si falta espacio puede reintentarse sin perder el depósito. Los cofres quedan abiertos. Un brasero adicional por ala permite recuperar calor, descansar y guardar el avance; Continuar conserva el punto de entrada interior establecido por la campaña.

El guardado mantiene la versión uno y añade tres máscaras de enteros: estaciones, encuentros y depósitos. Sus rangos y secuencias se validan; partidas antiguas empiezan sin recompensas nuevas concedidas. La presentación consume estos hechos y se detiene con pausa, menús y muerte. No sustituye el combate, el movimiento ni el guardado.

## Producción visual

Una lámina creada con la herramienta integrada `image_gen` y una única generación conjunta Tripo Studio HD3.5. [Referencia](../../ArtDirection/Generated/NivoriaDungeonExpansion_20261208/CombinedKit.png), [especificación](../../ArtDirection/Generated/NivoriaDungeonExpansion_20261208/Prompt.txt), [hechos y límites](ProductionFacts.json), [separación medida](Tripo/Separation.json). Objetivo: 1.000.000 triángulos para el conjunto; resultado: **980.066**, separados localmente en dieciséis piezas sin decimar ni perder UV/triángulos. Material compartido con basecolor, normales y metal/rugosidad a 2K. Se preservan GLB, FBX y fuente Blender.

El GLB usa EXT_meshopt_compression no admitido por este importador Blender: se utilizó la conversión FBX oficial de Studio, sin regenerar modelos. Se consumió la generación autorizada y se solicitó esa conversión; las respuestas no informan el importe exacto de créditos, por lo que no se inventa una cifra. No hubo generaciones individuales ni rerolls pagados.

Agua, gotas, cristales, órbitas, corrientes de frío y memorias se construyen con mallas tridimensionales y shaders locales. Se añadieron materiales PBR, cubiertas, portales curvos, soporte de hielo para el casco, luces locales con sombras suaves y menor bruma interior a través del dueño climático existente. No se modificaron archivos de paquetes, shaders originales de terceros, ajustes globales URP, cámara, protagonista, árboles 2D o controles.

## Verificación ejecutada

| Comprobación | Resultado real |
|---|---|
| Importación y reparación de recursos | 16/16 prefabs PBR; GUID de los 16 FBX conservado |
| EditMode final `{edit}` | {ed['counts']['passed']}/{ed['counts']['total']}; cero omitidas |
| PlayMode final `{play}` | {pl['counts']['passed']}/{pl['counts']['total']}; cero omitidas |
| Regresión regional/atlas posterior a luz y colocación, previa únicamente al cierre alto posterior | {regional['counts']['passed']}/{regional['counts']['total']} |
| Regresión amplia `dungeon-play-05`, anterior al último ajuste de luz/colocación | {broad['counts']['passed']}/{broad['counts']['total']} |
| Windows x64 acumulativo | {build['result']}; {build['errors']} errores, {build['warnings']} advertencias |
| Ejecutable `{nativeId}` | {campaign['passed']} aprobaciones, {campaign['failed']} fallos, {campaign['runtimeErrors']} errores de ejecución |
| Autocomprobación de estados | {status['passed']} aprobaciones |
| Patrones de ataques | {repertoire['patterns']} patrones comprobados |

[EditMode](Runs/{edit}/Result.json), [PlayMode](Runs/{play}/Result.json), [native](Native/{nativeId}/Receipt.json), [build](BuildResult.json), [mensajes](BuildMessages.txt), [revisión visual técnica](VisualReview.json). No se suman intentos repetidos ni fallidos como nuevas pruebas aprobadas.

Las pruebas recorren físicamente las alas y rampas con el controlador existente; verifican las estaciones, encuentros protegidos, daño de inundación fuera/dentro de su zona, bombeo, descanso, depósitos únicos, pausa, muerte y guardado/Continuar. La fixture de salas establece requisitos previos válidos y utiliza bajas controladas para aislar el recorrido; no equivale a vencer todos los jefes con una habilidad humana. La regresión regional/nativa gana los mecanismos originales y comprueba ataques, fases y cancelación al morir; el ejecutable también incluye las nuevas alas. Las partidas de prueba están aisladas y el audio se silencia durante la automatización.

## Fallos iniciales y correcciones

{history}

Los registros originales permanecen conservados. La corrección importante de importación separa ahora los FBX fuente, en `Assets/Game/Art/NivoriaDungeonExpansion/Models`, de los prefabs jugables, en `Assets/Game/Resources/Nivoria/DungeonExpansion/Models`, evitando claves duplicadas de Resources.

## Alcance y revisión humana

No se certifican 15–20 minutos de duración, balance humano ni FPS por contar metros, triángulos o aserciones. Quedan la valoración artística y una partida humana de exploración/combatir/recompensas; no se cierra Fase 10. Las modificaciones concurrentes de Fase 11 se conservan y se identifican en los recibos, pero esta entrega no las certifica ni inicia otra fase. Las builds anteriores no se sobrescriben.

Respaldo verificable: `.phase-backups/NivoriaDungeonExpansion_20261208_01/Manifest.json`, más el estado anterior a mover recursos en `BeforeResourceRepair/Manifest.json`. Los fuentes concretos y modelos originales están conservados; no se utiliza Git.

## Cómo probarlo

Abrir la build nueva y entrar por Boot/Continuar en la campaña habitual. Viajar a Nivoria y entrar a cualquiera de las cuatro mazmorras. Desde la primera sala, tomar el pasaje lateral izquierdo que lleva al ala de expedición; despejar sus cámaras e interactuar con los tres mecanismos, subir la rampa, recuperar el depósito y regresar. El paso de Permafrost sigue por el puente y la cumbre antes de entrar; la Cripta conserva el requisito de liberar las otras mazmorras. Descansar, volver al menú y Continuar para comprobar el avance. La galería de esta entrega muestra cámaras de diagnóstico; el juego conserva su cámara normal.
'''
    (D/'Report.md').write_text(report,encoding='utf8');CANON.mkdir(parents=True,exist_ok=True)
    (CANON/'Gallery.html').write_text('<!doctype html><meta charset="utf-8"><title>Nivoria · interiores</title><meta http-equiv="refresh" content="0;url=file:///C:/Users/Kevin/EDRARH/'+REL+'/Gallery.html"><a href="file:///C:/Users/Kevin/EDRARH/'+REL+'/Gallery.html">Abrir galería de las cuatro mazmorras</a>',encoding='utf8')
    (CANON/'Report.md').write_text('# Cuatro interiores de Nivoria\n\n8 de diciembre de 2026. [Informe completo y resultados](../../../'+REL+'/Report.md), [galería](Gallery.html), [archivos modificados](../../../'+REL+'/ChangedFiles.json).\n\nFase 10 abierta; aceptación visual y balance humanos pendientes.\n',encoding='utf8')
    sys.path.insert(0,'C:/Users/Kevin/.agents/skills/art-asset-registry/scripts');import registry_ledger as ledger
    lp=R/'ArtDirection/assets.jsonl';latest=ledger.last_by_id(ledger.load(lp));owned=set();updated=[]
    for ident,old in latest.items():
        for f in old.get('files',[]):owned.add(f['path'])
        touched=[f for f in old.get('files',[]) if f['path'] in existing and sha(R/f['path'])!=f['sha256']]
        if not touched:continue
        entry=copy.deepcopy(old);entry['ts']=ledger.now_utc();entry['status']='candidate';entry['note']=REL+'/Report.md; updated task-owned source only; human art pending.'
        for f in entry['files']:
            if f['path'] in existing:f['sha256']=sha(R/f['path']);f['bytes']=(R/f['path']).stat().st_size
        assert not ledger.validate(entry);ledger.append(lp,entry,assign_rev=True,expect_rev=old['rev']);updated.append(ident)
    files=[p for p in changed if p not in owned]
    record={'schema':1,'id':'nivoria/four-dungeon-interiors-20261208','rev':1,'ts':ledger.now_utc(),'kind':'other','status':'candidate','source':'authored','parent':['nivoria/dungeon-expansion-reference-20261208','nivoria/dungeon-expansion-batch-20261208'],'files':[{'path':p,'role':'shipped','sha256':sha(R/p),'bytes':(R/p).stat().st_size} for p in files],'note':REL+'/Report.md; sixteen generated meshes integrated with authored spaces and 3D effects. Human art acceptance pending.'};assert not ledger.validate(record);ledger.append(lp,record,assign_rev=True,expect_rev=0)
    previews=images+[D/'Review-FacingFinal.png',D/'Gallery.html'];qa={'schema':1,'id':'nivoria/four-dungeon-review-20261208','rev':1,'ts':ledger.now_utc(),'kind':'qa-sheet','status':'candidate','source':'authored','parent':[record['id']],'files':[{'path':p.relative_to(R).as_posix(),'role':'preview','sha256':sha(p),'bytes':p.stat().st_size} for p in previews],'note':REL+'/VisualReview.json; real current captures, technical review only. Human art acceptance pending.'};assert not ledger.validate(qa);ledger.append(lp,qa,assign_rev=True,expect_rev=0);save(D/'Registry.json',{'updated':updated,'created':[record['id'],qa['id']]})
    task=R/'Docs/DevelopmentRoadmap/CurrentTaskState.json';state=read(task);entry=state.get('phase10DungeonExpeditionTask',{});entry.update({'updatedUtc':datetime.datetime.now(datetime.timezone.utc).isoformat(),'status':'Four expanded dungeon interiors integrated and technically verified; human art/balance pending','phaseClosed':False,'humanArtApproved':False,'report':'Docs/Phase10/FourDungeonInteriors_20261208/Report.md','gallery':'Docs/Phase10/FourDungeonInteriors_20261208/Gallery.html','build':build['path'],'verification':{'edit':int(ed['counts']['passed']),'play':int(pl['counts']['passed']),'regionalBeforeEndClosure':int(regional['counts']['passed']),'broadBeforeFinalLighting':int(broad['counts']['passed']),'native':campaign['passed'],'status':status['passed'],'patterns':repertoire['patterns']},'pending':['Human art acceptance','Human balance and play-time review','Target-device performance is not certified']});state['phase10DungeonExpeditionTask']=entry;tmp=task.with_suffix('.dungeon.tmp');save(tmp,state);tmp.replace(task)
    with (R/'Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md').open('a',encoding='utf8') as f:f.write('\n\nCierre técnico del encargo Nivoria, 2026-12-08: '+REL+'/Report.md. Verificación final: '+str(ed['counts']['passed'])+' EditMode, '+str(pl['counts']['passed'])+' PlayMode, '+str(campaign['passed'])+' comprobaciones nativas; regresión amplia previa12/12 conservada. Capturas reales examinadas; recursos y GUID comprobados. Fase10 abierta, sin certificación artística humana ni FPS.\n')
    save(D/'Delivery.json',{'success':True,'edit':ed['counts']['passed'],'play':pl['counts']['passed'],'native':campaign['passed'],'build':build['path'],'phaseClosed':False,'humanArtApproved':False});print(json.dumps(read(D/'Delivery.json')))
if __name__=='__main__':main()
