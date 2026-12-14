import hashlib,json,pathlib,re
ROOT=pathlib.Path(r'C:/Users/Kevin/EDRARH');BASE=ROOT/'.phase-evidence/VfxSkillsSetup_20261208';DOC=ROOT/'Docs/DevelopmentRoadmap/ToolsLibrary/VfxSkillsSetup_20261208'
protected=json.loads((BASE/'ProtectedAfter.json').read_text(encoding='utf8'));verification=json.loads((BASE/'FinalInstallationVerification.json').read_text(encoding='utf8'))
if not protected['success'] or not verification['success']:raise RuntimeError('Verification incomplete')
links=[]
for target in re.findall(r'\]\(([^)]+)\)',(DOC/'FinalReport.md').read_text(encoding='utf8')):
    if '://' in target or target.startswith('#'):continue
    p=pathlib.Path(target) if re.match(r'^[A-Za-z]:/',target) else DOC/target
    links.append({'target':target,'exists':p.exists()})
if not all(l['exists'] for l in links):raise RuntimeError('Broken report link')
statePath=ROOT/'Docs/DevelopmentRoadmap/CurrentTaskState.json';state=json.loads(statePath.read_text(encoding='utf8'));before=json.loads((BASE/'Before/Docs/DevelopmentRoadmap/CurrentTaskState.json').read_text(encoding='utf-8-sig'))
if any(state.get(k)!=v for k,v in before.items()):raise RuntimeError('Unrelated task state changed')
state['vfxSkillsSetup20261208'].update(status='Completed: 11 new skills, 2 retained; protected project hashes unchanged; next-turn discovery pending',protectedFilesVerified=protected['checked'],protectedFilesChanged=0,protectedFilesAdded=0,verification='.phase-evidence/VfxSkillsSetup_20261208/FinalInstallationVerification.json')
statePath.write_text(json.dumps(state,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
for name in ['SkillsCatalog.md','PhaseToolsMatrix.md','UsageLog.md']:
    old=(BASE/'Before/Docs/DevelopmentRoadmap/ToolsLibrary'/name).read_text(encoding='utf8');now=(ROOT/'Docs/DevelopmentRoadmap/ToolsLibrary'/name).read_text(encoding='utf8')
    if not now.startswith(old):raise RuntimeError('Documentation history altered '+name)
with (ROOT/'Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md').open('a',encoding='utf8') as f:f.write('\nVerificación final VFX skills: 15437 hashes protegidos idénticos, cero altas/bajas/cambios en Assets/Packages/ProjectSettings. Once skills nuevas válidas, dos variantes oficiales existentes accesibles, cero duplicados. Cabecera de reflexión HLSL verificada en el Editor instalado. El catálogo nuevo se comprobará en el siguiente turno; no se afirmó recarga actual ni pruebas de producción. Informe final y manifiesto guardados.\n')
with (DOC/'FinalReport.md').open('a',encoding='utf8') as f:f.write('\n**Resultado final de protección:** 15437/15437 archivos coinciden por SHA256, cero añadidos o modificados en los tres árboles protegidos. Validación de skills completada; carga de las once nuevas en el catálogo pendiente del próximo turno.\n')
manifest=json.loads((DOC/'InstallationManifest.json').read_text(encoding='utf8'))
for r in manifest:
    if hashlib.sha256((pathlib.Path(r['path'])/'SKILL.md').read_bytes()).hexdigest()!=r['sha256']:raise RuntimeError('Skill changed after validation')
result={'success':True,'newSkills':11,'retainedSkills':2,'total':13,'protected':protected,'reportLinks':links,'unrelatedTaskStatePreserved':True,'runtimeProduction':False,'builds':0,'newUnityPackages':[],'discoveryLiveReloadVerified':False}
(BASE/'Completion.json').write_text(json.dumps(result,indent=2,ensure_ascii=False),encoding='utf8');print(json.dumps({'completed':True,'new':11,'retained':2,'protectedFiles':protected['checked'],'reportLinks':len(links)}))
