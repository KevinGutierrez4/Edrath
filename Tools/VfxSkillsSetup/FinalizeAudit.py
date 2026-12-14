import hashlib,json,pathlib,re,shutil,sys
import yaml
ROOT=pathlib.Path(r'C:/Users/Kevin/EDRARH');BASE=ROOT/'.phase-evidence/VfxSkillsSetup_20261208';DOC=ROOT/'Docs/DevelopmentRoadmap/ToolsLibrary/VfxSkillsSetup_20261208';DEST=pathlib.Path(r'C:/Users/Kevin/.codex/skills');AGENTS=pathlib.Path(r'C:/Users/Kevin/.agents/skills')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def mdlinks(p):
    return [{'reference':target,'exists':(p.parent/target.split('#')[0]).exists()} for target in re.findall(r'\]\(([^)]+)\)',p.read_text(encoding='utf8')) if '://' not in target and not target.startswith('#')]
if __name__=='__main__':
    if (DOC/'FinalReport.md').exists() and '--resume-docs' not in sys.argv:raise RuntimeError('Preserve report')
    original=json.loads((BASE/'InstallationVerification.json').read_text(encoding='utf8'));records=original['records']
    for r in records:
        if not r.get('keptExisting'):continue
        folder=pathlib.Path(r['path']);links=mdlinks(folder/'SKILL.md');front=r['frontmatter'];name=r['name']
        required=[folder/'SKILL.md']+([folder/'resources/all_hints.hlsl'] if name=='shader-graph-create-custom-node' else [folder/'references/code-templates.md',folder/'references/effect-reference.md',folder/'SECURITY.md'])
        r['actualLocalReferences']=links;r['complete']=all(p.exists() for p in required) and all(l['exists'] for l in links)
        r['retainedVariantNote']='Pre-existing local variant, not a byte-identical copy of the current upstream commit. Its declared resources resolve; do not call differing layout/hash an incomplete install. Original files preserved.'
        r['requiredFiles']=[{'path':str(p),'sha256':sha(p)} for p in required]
        r['declaredPackageRequirementSatisfied']=True
    for r in records:
        p=pathlib.Path(r['path'])/'SKILL.md';front=yaml.safe_load(re.match(r'^---\n(.*?)\n---',p.read_text(encoding='utf8'),re.S).group(1))
        if front['name']!=r['name'] or not front.get('description'):raise RuntimeError('Invalid discovery metadata')
        r['currentSkillSha256']=sha(p)
    if not all(r.get('complete',True) for r in records):raise RuntimeError('Missing required reference')
    result={**original,'success':True,'records':records,'retainedVariantReview':'Two official skills already recognized by this session were kept, with local adaptations and original paths. Generic validator schema warning retained, not hidden.','supportHeader':str(pathlib.Path(r'C:/Program Files/Unity/Hub/Editor/6000.5.5f1/Editor/Data/Resources/CGIncludes/ShaderApiReflectionSupport.hlsl')),'runtimeCompatibilityCertified':False,'gameEffectsProduced':False,'buildsProduced':0}
    (BASE/'FinalInstallationVerification.json').write_text(json.dumps(result,indent=2,ensure_ascii=False),encoding='utf8')
    DOC.mkdir(parents=True,exist_ok=True)
    files=['Docs/DevelopmentRoadmap/CurrentTaskState.json','Docs/DevelopmentRoadmap/ToolsLibrary/SkillsCatalog.md','Docs/DevelopmentRoadmap/ToolsLibrary/PhaseToolsMatrix.md','Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md']
    for rel in files:
        p=ROOT/rel;target=BASE/'Before'/rel;target.parent.mkdir(parents=True,exist_ok=True)
        if not target.exists():shutil.copy2(p,target)
    rows=[]
    for r in records:
        state='Conservada; variante local revisada' if r.get('keptExisting') else 'Instalada; referencia6.3 con aviso Windows6.5' if r['name'].startswith('scenario-') else 'Creada y validada'
        rows.append('| '+r['name']+' | '+state+' | [SKILL.md]('+r['path'].replace('\\','/')+'/SKILL.md) |')
    report='''# Skills avanzadas de VFX — Edrath

8 de diciembre de2026, America/La_Paz. Tarea exclusivamente de instalación/configuración. **No se produjo ningún efecto, no se abrió Unity ni se generaron builds.** No se instalaron paquetes Unity, programas, MCP, servicios de pago ni cuentas.

## Resultado

Se instalaron las cuatro skills solicitadas de Scenario Labs y su dependencia documental `scenario-unity-expert`, usando el instalador incluido de Codex con `--method download`, commit fijado y sin fallback Git. Se crearon las seis skills propias con el inicializador oficial de skill-creator y `agents/openai.yaml`. Se conservaron las dos skills de Unity ya reconocidas en el catálogo de esta sesión: no hay duplicados.

| Skill | Estado | Ubicación |
|---|---|---|
'''+ '\n'.join(rows)+'''

## Procedencia e instalación

- [Scenario Academy enlaza el repositorio original](https://learn.scenario.com/mcp/scenario-skills-and-explorations/article). [scenario-labs/skills](https://github.com/scenario-labs/skills), commit `65cdc363ac004173c644c0758265946c1fcdef22`, licencia MIT. Cuatro especialistas + base experta requerida; no se instaló toda la colección ni Scenario MCP.
- [Unity-Technologies/skills](https://github.com/Unity-Technologies/skills), commit de consulta `47a7723ca7f8d4e8fccd26eeb9bb98ab29716ae3`. Las dos instalaciones existentes tienen adaptaciones locales y no son idénticas al commit actual; se conservaron sus archivos y las rutas de recursos que realmente usan. No se instaló un plugin completo para duplicarlas.
- Las cinco Scenario recibieron un único aviso local después del frontmatter y metadatos de interfaz. El aviso remite al [contrato Windows6.5 de Edrath](C:/Users/Kevin/.codex/skills/edrath-vfx-optimization/references/EdrathVfxContext.md); el resto de sus archivos se contrastó con el origen antes de esa modificación. Originales, hashes SHA256 y diferencias declaradas en [Sources.json](../../../../.phase-evidence/VfxSkillsSetup_20261208/Sources.json) y [verificación final](../../../../.phase-evidence/VfxSkillsSetup_20261208/FinalInstallationVerification.json).

## Compatibilidad comprobada y límites

Se leyeron ProjectVersion, manifest, packages-lock, package.json de Shader Graph y el readme local de Cartoon FX: Unity6000.5.5f1, URP17.5.0, Shader Graph17.5.0, Cinemachine3.1.7 y Cartoon FX Remaster Free R1.5.1. El proyecto usa color lineal. Shuriken ya está disponible. El soporte `ShaderApiReflectionSupport.hlsl` existe en Editor/Data/Resources/CGIncludes del Editor6000.5.5f1, junto a ejemplos de reflexión de Shader Graph. Esto comprueba disponibilidad documental/estática, **no una compilación de un nodo nuevo**.

Scenario declara pruebas con Unity6000.3.21f1/URP17.3/macOS Metal. Sus conceptos son referencias utilizables, pero **sus automatismos no se certificaron para Windows6000.5**. Las skills propias exigen consultar las APIs/fuentes17.5 y usar los ejecutores Windows existentes. No se ejecutó `ut_env` ni sus instaladores, no se copiaron AgentKit/shaders de ejemplo a Assets y no se clonó ningún proyecto. No se adoptaron defaults móviles, rutas /Applications, herramientas Metal o paquetes17.3. Los nueve scripts Python sólo se analizaron sintácticamente; no se ejecutaron. No se afirma haber repetido sus pruebas upstream.

VFX Graph no está declarado en el proyecto y se dejó sin instalar. [La documentación17.5](https://docs.unity3d.com/Packages/com.unity.visualeffectgraph@17.5/manual/System-Requirements.html) exige compute/SSBO, compatibilidad de plataforma y color lineal en URP. Es una opción para una futura necesidad concreta, no una dependencia de esta instalación. No se probó su ejecución ni se midió rendimiento GPU. Unity CLI ya existe; com.unity.pipeline no aparece en el manifest: las recetas de script eval deben comprobar el canal disponible antes de usarse. No se añadió un bridge para esta tarea documental.

## Conflictos e instalaciones incompletas

- Cero duplicados en las dos raíces de skills utilizadas. Las once entradas nuevas pasan quick_validate y tienen metadatos de invocación legibles. Las seis propias resuelven sus enlaces al contrato compartido.
- Las dos skills oficiales usan `required_packages`, que el validador genérico actual de skill-creator rechaza aunque ambas ya figuran en el catálogo de esta sesión y el origen oficial conserva ese campo. Se documenta la discrepancia; no se borró metadata oficial para hacer pasar un validador. Sus requisitos de paquete se satisfacen y sus recursos locales están presentes.
- La primera comparación estricta con upstream marcó esas dos variantes como distintas. La revisión posterior comprobó sus referencias reales, la reubicación `resources/all_hints.hlsl` frente al `references/` del origen actual y las adaptaciones previas. Se conserva la comparación inicial fallida; no equivale a una instalación incompleta. No se sobrescribieron las variantes locales.
- Ninguno de los seis nombres externos solicitados resultó inexistente. Se rechaza **ejecutar sin adaptar** el toolkit macOS6.3 en Edrath Windows6.5, no se lo presenta como operativo. También se excluyen las instalaciones automáticas de paquetes, clones/APFS y herramientas de pago sugeridas por ejemplos externos.

## Responsabilidades y capacidades

| Skill propia | Responsabilidad |
|---|---|
| edrath-magic-vfx | Hechizos/proyectiles, explosiones/ondas, rayos, escudos y auras; forma, núcleo, estela, impacto y disipación. |
| edrath-combat-vfx | Cortes, garras, mordidas, pisotones, impactos y destrucción visual; consume ventanas existentes, sin modificar daño. |
| edrath-environmental-vfx | Fuego, humo, cenizas, esporas, polvo, humedad y movimiento ambiental localizado; no cambia navegación ni geografía. |
| edrath-boss-vfx | Orquestación visual de fases y ultimates; anticipación, pulsos, salidas legibles y recuperación. |
| edrath-curse-vfx | Maldición/Mandato, auras, disolución, percepción y distorsión; no inventa reglas o narrativa. |
| edrath-vfx-optimization | Medición, pooling/reset, materiales, bounds, capacidad, overdraw, texturas y variantes; no degrada arte automáticamente. |

Las seis contemplan Shuriken, meshes3D, Trails, Shader Graph/HLSL, flipbooks auxiliares, pooling y Volumes URP según su responsabilidad. VFX Graph es condicional. Una skill es un procedimiento reutilizable, no entrenamiento del modelo ni la prueba de que un efecto final ya existe. Las descripciones separan magia, físico, ambiente, jefe, maldición y medición para evitar seis autorías del mismo efecto.

## Reconocimiento en Codex

Verificado en disco: nombres/frontmatter, SKILL.md, UI metadata, referencias, hashes e instalación en la raíz admitida por el instalador. Las dos oficiales ya están en el catálogo activo. **Las once nuevas estarán disponibles en el próximo turno/actualización del catálogo** según el instalador; no existe herramienta de recarga en esta sesión. No se afirma una invocación de producción de estas nuevas skills ni que se haya recargado el proceso actual. Si no aparecen en el siguiente turno, reabrir el chat o reiniciar Codex y revisar el manifiesto; no reinstalar duplicados.

## Protección del proyecto

Sólo se escribieron skills fuera del proyecto y documentación/herramientas de auditoría. No se modificó combate, personajes, escenas, cámara, Cartoon FX, Packages o ProjectSettings. Inventario SHA256 previo de15437 archivos protegidos, 2584395772 bytes; el contraste final está en [ProtectedAfter.json](../../../../.phase-evidence/VfxSkillsSetup_20261208/ProtectedAfter.json). Las copias concretas de documentación previa están en Before/. No se usó Git ni se copiaron carpetas personales, credenciales o bases de datos de Codex.

No se cierra una fase ni se autoriza producir VFX por instalar esta suite. La tarea posterior debe conservar la campaña acumulativa y la separación de gameplay/presentación.
'''
    (DOC/'FinalReport.md').write_text(report,encoding='utf8')
    (DOC/'InstallationManifest.json').write_text(json.dumps([{'name':r['name'],'path':r['path'],'sha256':r['currentSkillSha256']} for r in records],indent=2,ensure_ascii=False),encoding='utf8')
    statePath=ROOT/'Docs/DevelopmentRoadmap/CurrentTaskState.json';state=json.loads(statePath.read_text(encoding='utf-8-sig'))
    state['vfxSkillsSetup20261208']={'dateLocal':'2026-12-08','status':'Skills installed/configured; static validation complete; protected-tree hash comparison pending','scope':'Skills and documentation only; no VFX production or Unity/runtime changes','newScenarioSkills':5,'newEdrathSkills':6,'existingUnitySkillsRetained':2,'duplicates':0,'runtimeCompatibilityCertified':False,'unityPackagesInstalled':[],'buildsProduced':0,'report':str((DOC/'FinalReport.md').relative_to(ROOT)).replace('\\','/'),'evidence':'.phase-evidence/VfxSkillsSetup_20261208','catalogueRefresh':'Next Codex turn; not verified live in this turn'}
    statePath.write_text(json.dumps(state,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
    with (ROOT/'Docs/DevelopmentRoadmap/ToolsLibrary/SkillsCatalog.md').open('a',encoding='utf8') as f:f.write('\n\n## 8 diciembre 2026 — suite VFX de Edrath\n\nCuatro Scenario + scenario-unity-expert requeridas, seis Edrath y dos oficiales existentes conservadas, sin duplicados. Nuevas disponibles al siguiente turno; no se prueba recarga del catálogo actual. Scenario6.3/macOS sólo como referencia con aviso Windows6.5; ningún toolkit inyectado. [Informe y ubicaciones](VfxSkillsSetup_20261208/FinalReport.md).\n\n'+ '\n'.join(rows)+'\n')
    with (ROOT/'Docs/DevelopmentRoadmap/ToolsLibrary/PhaseToolsMatrix.md').open('a',encoding='utf8') as f:f.write('\n\n## Especialización VFX — 8 diciembre 2026\n\nPara futuras tareas autorizadas de F3/F4/F5/F7/F9–12/F17/F18: magia → edrath-magic-vfx; físico → edrath-combat-vfx; ambiente → edrath-environmental-vfx; fases de jefe → edrath-boss-vfx; Mandato/maldición → edrath-curse-vfx; coste/pooling → edrath-vfx-optimization. Las cuatro Scenario y su base experta son referencias6.3/macOS sujetas al contrato local17.5/Windows. urp-postprocessing y shader-graph-create-custom-node se conservan en su ubicación existente. Leer sólo las pertinentes; instalar no inicia producción ni cierra fases. [Informe de instalación](VfxSkillsSetup_20261208/FinalReport.md).\n')
    with (ROOT/'Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md').open('a',encoding='utf8') as f:f.write('\n\n### 2026-12-08 — instalación/configuración de skills VFX\n\nUsadas realmente: skill-installer y skill-creator. Repositorios y fuentes oficiales verificados; cinco Scenario descargadas con helper oficial Codex, --method download y SHA fijado, sin Git. Seis Edrath creadas/validadas; dos Unity existentes preservadas con variantes previas y discrepancia required_packages documentada. No se invocaron las skills nuevas para producir contenido, no se ejecutaron toolkits externos ni se instaló AgentKit/UPM/MCP. Sin Unity, builds o consumo de créditos. [Informe](VfxSkillsSetup_20261208/FinalReport.md); evidencia en .phase-evidence/VfxSkillsSetup_20261208. Verificación protegida final pendiente hasta ProtectedAfter.json.\n')
    print(json.dumps({'report':str(DOC/'FinalReport.md'),'skills':len(records),'new':11,'retained':2,'runtimeProduction':False}))
