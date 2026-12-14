from pathlib import Path
import json,hashlib,datetime,html,copy,sys
ROOT=Path('C:/Users/Kevin/EDRARH');REL='.phase-evidence/NivoriaEntranceExpansion_20261207';DOC=ROOT/REL
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def digest(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def save(p,v):p.write_text(json.dumps(v,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
def main():
    edit=read(DOC/'Runs/expansion-edit-04/Result.json');play=read(DOC/'Runs/expansion-play-04/Result.json');build=read(DOC/'CandidateArtifact.json');native=read(DOC/'Native/expansion-native-candidate-02/Receipt.json')
    assert all(r['success'] for r in [edit,play,native]) and build['artifactExists'] and not build['compilationVerified'],'Required real verification failed'
    protected=read(DOC/'ProtectedSources.json');concurrent=read(DOC/'ConcurrentDocumentChange.json')
    for row in protected:
        if row['path']==concurrent['path']:
            assert row['sha256']==concurrent['initialSha256'] and digest(ROOT/row['path'])==concurrent['reviewedCurrentSha256']
        else:assert digest(ROOT/row['path'])==row['sha256'],'Protected source changed: '+row['path']
    back=ROOT/'.phase-backups/NivoriaEntranceExpansion_20261207_01';backup=read(back/'Manifest.json');assert all(digest(back/r['path'])==r['sha256'] for r in backup['files'])
    clampback=ROOT/'.phase-backups/NivoriaExpansionShaderClamp_20261207_01';clampmanifest=read(clampback/'Manifest.json');assert all(digest(clampback/r['path'])==r['sha256'] for r in clampmanifest['files'])
    relocation=read(DOC/'EditorOutputRelocation.json')
    sources=read(DOC/'Runs/expansion-play-04/SourcesBefore.json')
    for row in sources:
        if row['path']==relocation['path']:
            assert row['sha256']==relocation['beforeSha256'];row['sha256']=relocation['afterSha256']
    relevant=[r for r in sources if not r['path'].startswith('Assets/Game/Scripts/Phase11/')];assert all(digest(ROOT/r['path'])==r['sha256'] for r in relevant),'Nivoria/shared source changed since verification'
    save(DOC/'DeliverySources.json',{'success':True,'verifiedRelevantSources':len(relevant),'protectedSources':protected,'concurrentDocumentChange':concurrent,'backupVerified':True,'backupFiles':len(backup['files']),'exeSha256':digest(ROOT/build['path']),'phase11ExcludedFromCertification':True})
    evidence=sorted(p.parent for p in (DOC/'Evidence').glob('Campaign-*/Entrances.json'))[-1]
    cards=[('Entrance-0','01 · Galería de los Náufragos · primer cruce, oeste'),('Naufragos-detail','Estructuras de salvamento y glaciar'),('Entrance-1','02 · Observatorio · primer cruce, este'),('Observatory-detail','Arcadas, contrafuertes y terraza astronómica'),('Entrance-2','03 · Permafrost · segundo cruce, oeste'),('Mountain-bridge','Pórtico y puente de expedición'),('Mountain-aerial-combat','Ascenso y enemigos voladores'),('Mountain-overview','Decoración de la montaña y ruinas'),('Mountain-summit','Grieta de la cumbre y VFX 3D'),('Entrance-3','04 · Cripta · segundo cruce, este'),('Crypt-detail','Recinto funerario, nichos y sepulcros')]
    figures=''.join('<figure><a href="'+p.relative_to(DOC).as_posix()+'"><img loading="lazy" src="'+p.relative_to(DOC).as_posix()+'" alt="'+html.escape(c)+'"></a><figcaption>'+html.escape(c)+'</figcaption></figure>' for name,c in cards for p in [evidence/(name+'.png')] if p.exists())
    diagram='<div class="map"><div>03 · PERMAFROST<br><small>Oeste · segundo cruce</small></div><div class="road">NORTE ↑<br>│<br>├───┼───┤<br>│</div><div>04 · CRIPTA<br><small>Este · segundo cruce</small></div><div>01 · GALERÍA<br><small>Oeste · primer cruce</small></div><div class="road">│<br>├───┼───┤<br>│<br>ASENTAMIENTO</div><div>02 · OBSERVATORIO<br><small>Este · primer cruce</small></div></div>'
    page='<!doctype html><html lang="es"><meta charset="utf-8"><meta name="viewport" content="width=device-width"><title>Nivoria · construcción y Permafrost</title><style>body{max-width:1500px;margin:30px auto;padding:0 20px;background:#111b25;color:#e1e9ef;font:17px/1.55 system-ui}h1{color:#dfc08d}a{color:#9cdbff}.grid{display:grid;grid-template-columns:repeat(auto-fit,minmax(min(100%,430px),1fr));gap:20px}figure{margin:0;background:#1b2a37;padding:9px}img{width:100%;height:auto}figcaption{padding:7px}.map{display:grid;grid-template-columns:1fr 1fr 1fr;gap:10px;text-align:center;background:#1b2a37;padding:25px;margin:24px 0}.road{color:#97c6de;white-space:pre;line-height:1.35}small{color:#b4c6d1}</style><h1>Nivoria · entradas y decoración ampliadas</h1><p>Orden y posiciones del mapa conservados. La Cripta mantiene su requisito de los otros tres guardianes; este esquema no impone una nueva progresión lineal.</p><p><a href="Report.md">Informe y pruebas</a> · <a href="ArcticSurfacePrompt.txt">Textura propia</a> · <a href="'+(evidence/'Map-order.png').relative_to(DOC).as_posix()+'">Captura superior real del mapa</a></p>'+diagram+'<div class="grid">'+figures+'</div><p>Capturas reales de Unity. VFX hechos con mallas 3D, sin billboards ni sprites de partículas. Cámara auxiliar solo para documentación; cámara del juego conservada. Galería sin audio y sin reproducción automática.</p></html>'
    (DOC/'Gallery.html').write_text(page,encoding='utf8')
    changed=[r['path'] for r in backup['files'] if digest(ROOT/r['path'])!=r['sha256']]
    new_scripts=['Assets/Game/Scripts/Phase10/Runtime/NivoriaLandscape.EntranceConstruction.cs','Assets/Game/Scripts/Phase10/Runtime/NivoriaEntranceVolume.cs','Assets/Game/Scripts/Phase10/Editor/NivoriaEntranceExpansionAuthor.cs','Assets/Game/Scripts/Phase10/Editor/NivoriaEntranceExpansionBuild.cs','Assets/Game/Scripts/Phase10/Tests/EditMode/NivoriaExpansionKitTests.cs']
    resources=[p.relative_to(ROOT).as_posix() for p in (ROOT/'Assets/Game/Resources/Nivoria/EntranceExpansion').rglob('*') if p.is_file()]
    save(DOC/'ChangeManifest.json',{'modifiedBackedUpFiles':changed,'newScripts':new_scripts,'newResources':resources,'protectedFilesUnchanged':[r['path'] for r in protected if r['path']!=concurrent['path']],'concurrentDocumentChange':concurrent,'backup':'.phase-backups/NivoriaEntranceExpansion_20261207_01/Manifest.json'})
    runrows=[]
    for p in sorted((DOC/'Runs').glob('*/Result.json')):
        r=read(p);c=r.get('counts');counts=(f"{c['passed']}/{c['total']}, fallidas {c['failed']}" if c else 'operación de autoría/compilación, no prueba de juego');runrows.append(f"| [{r['id']}](Runs/{r['id']}/Result.json) | {counts} | {'Correcto' if r['success'] else 'Rechazado; no aprobado'} |")
    report=f'''# Nivoria — construcción ampliada y decoración del Permafrost

7 de diciembre de 2026. **Integrado en la campaña acumulativa; Fase10 abierta. Revisión artística humana pendiente.** [Galería real](Gallery.html), [build Windows](../../{build['path']}), [archivos modificados](ChangeManifest.json), [integridad y respaldo](DeliverySources.json).

## Orden del mapa respetado

| ID | Mazmorra | Cruce y lado | Marcador relativo a Nivoria |
|---|---|---|---|
| 0 | Galería de los Náufragos | Primero, oeste | (-25,70) |
| 1 | Observatorio del Cielo Quieto | Primero, este | (25,70) |
| 2 | Fosa del Permafrost | Segundo, oeste | (-25,145) |
| 3 | Cripta del Hielo Inmóvil | Segundo, este | (25,145) |

Se conservaron los marcadores, orientaciones, puntos de interacción y requisito de la Cripta. Galería, Observatorio y Permafrost conservan la libertad de recorrido existente. Los modelos principales aprobados como base no fueron desplazados ni sustituidos. Referencias: GDDv3 líneas197–201 y código RouteMarker/CanEnterCrypt vigente.

## Implementación real

- Galería: muelles/estructuras de salvamento, costillas, cabrestantes, cables, iluminación y marco glaciar.
- Observatorio: arcadas curvas laterales, contrafuertes, columnas, terraza con instrumentos y estandartes.
- Cripta: recinto funerario, nichos con ofrendas de hielo, pilares, muros y procesión de acceso; sepulcros existentes visibles.
- Permafrost: pórticos en el acceso y puente, paredes glaciares cerradas con textura propia, tres estaciones de expedición en ruinas y plataformas físicas laterales, anclajes/cables en la cumbre, nieve adaptada al relieve y efectos luminosos de malla3D frente a la grieta. Se mantuvieron los siete puntos del recorrido y sus alturas, los tres espectros, la conexión con la Fosa y el guardado compartido.

Una textura propia nueva, con cuatro superficies: hielo azul, nieve compacta, granito helado y hielo profundo. Se creó con imagegen y se guardó sin modificar los recursos originales. Los VFX usan poliedros cerrados y shader animado por un reloj escalado local; **ninguna partícula usa billboard o sprite2D**. Los relojes se detienen en pausa y se limpian al desactivar sus objetos. No agregan daño, audio, sacudidas ni cambian Time.timeScale. Los árboles2D, protagonista, armas, ataques, cámara, paquetes y URP global se conservaron.

**Cero generaciones nuevas de Tripo en esta ampliación.** Se reutilizan los cuatro modelos del lote anterior. La primera extracción local de hielo dejó superficies abiertas/restos del barco: se rechazó visualmente y se sustituyó por volúmenes cerrados texturizados. Los fragmentos y sus resultados se conservan como diagnóstico y no se usan para vestir el mapa definitivo. No se afirma un coste de Tripo distinto del registrado anteriormente.

## Pruebas y resultados reales

- EditMode final: **{edit['counts']['passed']}/{edit['counts']['total']}**.
- PlayMode final: **{play['counts']['passed']}/{play['counts']['total']}**, recorridos físicos/obstáculos, cuatro accesos, representación visible de colisiones, pausa/reanudación del nuevo VFX, tres enemigos aéreos, muerte/cancelación, caída, retorno, servicios, guardado y Continuar.
- Ejecutable: **{native['campaign']['passed']} comprobaciones aprobadas**, {native['campaign']['failed']} fallidas y {native['campaign']['runtimeErrors']} errores de ejecución; {native['status']['passed']} comprobaciones de estados y {native['repertoire']['patterns']} patrones de ataque. [Recibo nativo](Native/expansion-native-candidate-02/Receipt.json).
- Compilación Windows x64: **certificación pendiente**. El ejecutable real pasó la regresión nativa indicada arriba, pero D: se llenó al escribir el resumen de compilación. No se infieren totales de errores o advertencias ausentes. [Recibo del artefacto](CandidateArtifact.json). La recompilación limpia espera a que la otra instancia libere Unity, según la respuesta del usuario.

Los tres recorridos se repitieron tras sustituir el hielo abierto y después de colocar el efecto de la cima delante del hielo, porque quedaba oculto. No se suman repeticiones como pruebas únicas. Los dos casos nuevos de EditMode verifican la transformación/UV del material de diagnóstico conservado; la construcción definitiva se comprueba en PlayMode y en el ejecutable, no se atribuye esa validación a fragmentos que ya no se dibujan.

## Fallos y límites documentados

La build01 compiló y completó su regresión nativa, pero emitió una advertencia nueva del shader de malla3D: la base de pow podía ser negativa por precisión numérica en el cálculo del borde. Se conservó esa build y se limitó la base a [0,1] mediante saturate; después se repitieron EditMode, PlayMode, compilación y ejecutable. Respaldo adicional: .phase-backups/NivoriaExpansionShaderClamp_20261207_01/Manifest.json.

La extracción inicial omitió la transformación del prefab; la corrección redujo sus límites de unos14m a menos8m y mantuvo los UV, pero las capturas mostraron cortes abiertos. Se preservó y descartó para el entorno. El segundo ejecutor de autoría registró un cambio de su fuente durante el inicio y rechazó la estabilidad del lote: no se cuenta como aprobado. Las pruebas posteriores usan fuentes estables y assets reales. La selección de hielo se reemplazó por geometría cerrada propia y nieve que sigue su superficie. El efecto de la grieta se movió al frente y se reforzó tras comprobar que quedaba tapado por el hielo.

Los cambios paralelos de Fase11 se registran por separado y no se modifican ni se certifican. La puerta de aprobación de compilación exige estabilidad de Nivoria y sistemas compartidos. No se declara aprobación artística por superar pruebas técnicas. Quedan evaluación artística humana, balance humano y perfilado GPU objetivo; las mallas3D y las luces adicionales no se presentan como una garantía de FPS.

| Ejecución | Resultado | Estado |
|---|---|---|
'''+ '\n'.join(runrows)+f'''

## Cómo probar

Ejecutar `Builds/Windows/edrath-f10-entrance-expansion-20261207-02/Jugar-sin-sonido.cmd`, continuar la campaña y viajar a Nivoria por el desbloqueo normal. Revisar el primer cruce (Galería/Observatorio) y el segundo (Permafrost/Cripta). En Permafrost, usar el acceso al puente, subir por las pasarelas y los descansos, llegar a la grieta, entrar a la Fosa y regresar. Probar pausa y guardado en el descanso. Las pruebas usaron persistencia aislada y no modificaron la partida personal. La build anterior de entradas04 está conservada.
'''
    (DOC/'Report.md').write_text(report,encoding='utf8')
    with (DOC/'Report.md').open('a',encoding='utf8') as stream:
        stream.write('''\n\n## Incidencias de automatización y almacenamiento\n\nLa build01 compiló y completó su regresión nativa, pero una advertencia nueva del shader impidió aprobarla como entrega definitiva. El cálculo de pow se corrigió y volvió a pasar 51/51 EditMode y 3/3 PlayMode. El intento expansion-build-02 salió sin generar artefacto mientras Fase11 ocupaba Unity. El siguiente intento generó el ejecutable de la carpeta02, pero D: llegó a cero espacio libre al guardar BuildResult02.json; ese resumen quedó vacío y no se certifica el resultado de compilación.\n\nSe conservaron los registros y archivos generados. La segunda automatización también se detuvo por una lectura de UTF-8 con la codificación predeterminada de Windows; se corrigió sin sobrescribir evidencia. Se trasladaron 532 archivos de esta tarea a C: verificando cada SHA-256. D: es FAT32 y no admite junctions: la ruta documental original mantiene accesos al informe y a la galería. El único cambio de fuente después de EditMode04/PlayMode04 fue la ruta de salida de la herramienta del Editor, registrada en EditorOutputRelocation.json. El código y los recursos runtime permanecieron idénticos.\n\nEl usuario indicó que Fase11 todavía necesita Unity. Se canceló nuestra espera automática de compilación para dejarlo disponible y se verificó el ejecutable existente en segundo plano. La recompilación limpia queda pendiente; no hay una build nueva certificada ni un resumen final de advertencias. La API obsoleta de CanonicalVeldrathGrove.cs pertenece a Fase7 y no se cambió en esta tarea. El respaldo adicional del shader se verificó por SHA-256, dos archivos.\n''')
    with (DOC/'Report.md').open('a',encoding='utf8') as stream:
        stream.write('\n\nEl checklist maestro cambió durante el trabajo paralelo. Se leyeron las secciones vigentes de F10/F11 y se conservaron; esta tarea no lo editó. Las dos huellas quedan en ConcurrentDocumentChange.json. GDD, escena principal, paquetes y configuración global de gráficos conservan sus huellas iniciales. No se certifican las modificaciones de F11.\n')
    # Append-only art records, including a fresh revision of the base kit whose two hooks changed.
    sys.path.insert(0,'C:/Users/Kevin/.agents/skills/art-asset-registry/scripts');import registry_ledger as ledger
    ledgerpath=ROOT/'ArtDirection/assets.jsonl';latest=ledger.last_by_id(ledger.load(ledgerpath));base=copy.deepcopy(latest['nivoria/entrance-runtime-kit-20261207-v001']);oldrev=base['rev'];base['ts']=ledger.now_utc();base['status']='candidate';base['note']='Base hero resources preserved; hooks extended for map-ordered construction and 3D atmosphere. Expansion report '+REL+'/Report.md'
    for f in base['files']:f['sha256']=digest(ROOT/f['path']);f['bytes']=(ROOT/f['path']).stat().st_size
    assert not ledger.validate(base);ledger.append(ledgerpath,base,assign_rev=True,expect_rev=oldrev)
    def record(ident,kind,files,status,note):
        r={'schema':1,'id':ident,'rev':1,'ts':ledger.now_utc(),'kind':kind,'status':status,'source':'authored','parent':['nivoria/entrance-runtime-kit-20261207-v001','nivoria/arctic-construction-atlas-20261207-v001'],'files':[{'path':p,'role':role,'sha256':digest(ROOT/p),'bytes':(ROOT/p).stat().st_size} for p,role in files],'note':note};assert not ledger.validate(r);current=ledger.last_by_id(ledger.load(ledgerpath)).get(ident);ledger.append(ledgerpath,r,assign_rev=True,expect_rev=current['rev'] if current else 0)
    owned=[(p,'source') for p in new_scripts[:2]]+[(p,'shipped') for p in resources if not p.endswith('ArcticSurfaceAtlas.png') and 'GlacierLeft' not in p and 'GlacierRight' not in p]
    record('nivoria/entrance-construction-expansion-20261207-v001','mesh',owned,'candidate','Closed glacier volumes, preserved map order, construction and genuine 3D mesh particles. Human art/GPU review pending.')
    diagnostic=[(p,'source') for p in resources if 'GlacierLeft' in p or 'GlacierRight' in p]+[(p.relative_to(ROOT).as_posix(),'source') for p in (DOC/'Stage').glob('*.asset')]
    record('nivoria/glacier-extraction-diagnostic-20261207-v001','mesh',diagnostic,'unused','Rejected open fragment experiment, preserved for evidence; not used by final runtime dressing.')
    record('nivoria/entrance-expansion-review-20261207-v001','qa-sheet',[(p.relative_to(ROOT).as_posix(),'preview') for p in evidence.glob('*.png')]+[(REL+'/Gallery.html','preview')],'candidate','Actual map-ordered Unity captures. Human approval pending; no screenshot generated as evidence.')
    latest=ledger.last_by_id(ledger.load(ledgerpath));ids=['nivoria/entrance-runtime-kit-20261207-v001','nivoria/entrance-construction-expansion-20261207-v001','nivoria/glacier-extraction-diagnostic-20261207-v001','nivoria/entrance-expansion-review-20261207-v001','nivoria/arctic-construction-atlas-20261207-v001'];verified=0
    for ident in ids:
        for f in latest[ident]['files']:assert digest(ROOT/f['path'])==f['sha256'];verified+=1
    save(DOC/'RegistryVerification.json',{'success':True,'filesVerified':verified,'ids':ids})
    p=ROOT/'Docs/DevelopmentRoadmap/CurrentTaskState.json';state=read(p);state['phase10NivoriaEntranceExpansion']={'dateLocal':'2026-12-07','authority':'Kevin approved the previous gallery as base, requested original map order, larger construction and abundant Permafrost decoration/3D VFX','status':'Integrated and candidate native verified; clean rebuild deferred while another instance needs Unity; human artistic review pending','compilationVerified':False,'rebuildPending':True,'phaseClosed':False,'humanArtApproved':False,'report':REL+'/Report.md','gallery':REL+'/Gallery.html','build':build['path'],'tests':{'edit':int(edit['counts']['passed']),'play':int(play['counts']['passed']),'native':native['campaign']['passed']},'mapOrder':['Galeria west crossing1','Observatorio east crossing1','Permafrost west crossing2','Cripta east crossing2'],'newTripoGenerations':0,'newGeneratedTextureAtlases':1};save(p,state)
    with (ROOT/'Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md').open('a',encoding='utf8') as stream:stream.write('\n\n### 2026-12-07 — Nivoria map-ordered construction expansion\n\nunity-3d-level (modular kit/collision proxies), unity-3d-models (source-space/UV inspection), unity-debug (fresh harness/results/actual captures), unity-cli adapted to existing project runners, imagegen built-in (one private arctic surface atlas), art-asset-registry (new candidates, rejected diagnostic and base-hook revision). unity-render-urp and unity-game-feel consulted for compatibility and scaled timing; no new global volume, camera, audio/time-scale controller or replacement feedback system. Real tests/build/native receipts and failures: '+REL+'/Report.md. No new Tripo generation, dependency, Git or phase closure. Human art/balance/GPU assessment pending.\n')
    save(DOC/'PendingDeliveryStatus.json',{'implementationIntegrated':True,'editPassed':int(edit['counts']['passed']),'playPassed':int(play['counts']['passed']),'candidateNativeVerified':native['success'],'compilationVerified':False,'rebuildPending':True,'queuedUnityBuildCancelled':True,'humanArtApproved':False,'phaseClosed':False})
    print(json.dumps({'complete':True,'report':REL+'/Report.md','gallery':REL+'/Gallery.html','edit':edit['counts']['passed'],'play':play['counts']['passed'],'native':native['campaign']['passed'],'registryFiles':verified}))
if __name__=='__main__':main()
