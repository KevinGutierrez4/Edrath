import ast,hashlib,json,pathlib,re,subprocess,sys
import yaml
ROOT=pathlib.Path(r'C:/Users/Kevin/EDRARH');BASE=ROOT/'.phase-evidence/VfxSkillsSetup_20261208';DEST=pathlib.Path(r'C:/Users/Kevin/.codex/skills');AGENTS=pathlib.Path(r'C:/Users/Kevin/.agents/skills');CREATOR=DEST/'.system/skill-creator/scripts'
sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
def run(args):
    r=subprocess.run([sys.executable,*map(str,args)],capture_output=True,text=True,encoding='utf8');return {'code':r.returncode,'stdout':r.stdout.strip(),'stderr':r.stderr.strip()}
def meta(p):
    s=p.read_text(encoding='utf8');m=re.match(r'^---\n(.*?)\n---',s,re.S)
    if not m:raise RuntimeError('Invalid frontmatter '+str(p))
    return yaml.safe_load(m.group(1))
if __name__=='__main__':
    out=BASE/'InstallationVerification.json'
    if out.exists():raise RuntimeError('Preserve verification evidence')
    sources=json.loads((BASE/'Sources.json').read_text(encoding='utf8'));scenario=sources[0];unity=sources[1];records=[]
    notice=('\n> **Edrath / Windows6000.5 compatibility overlay (8 December2026):** '
      'Before applying this guide to Edrath, read [the local VFX contract](../edrath-vfx-optimization/references/EdrathVfxContext.md). '
      'Upstream live tests target6000.3/URP17.3/macOS, not this Windows6.5 project. '
      'Do not run Mac bootstrap, project cloning, package installation, AgentKit injection or Unity jobs during skill setup. '
      'Use the existing Windows tooling only for an authorized production task. '
      'The upstream source is preserved in the pinned installation audit; this paragraph is a local compatibility notice.\n\n')
    for prefix in scenario['prefixes']:
        name=prefix.rsplit('/',1)[-1];folder=DEST/name;checks=[]
        for f in scenario['files']:
            if not f['path'].startswith(prefix+'/'):continue
            p=folder/f['path'][len(prefix)+1:];checks.append({'file':str(p),'matchesUpstreamBeforeOverlay':p.exists() and sha(p)==f['sha256']})
        if not checks or not all(c['matchesUpstreamBeforeOverlay'] for c in checks):raise RuntimeError('Incomplete/tampered upstream install '+name)
        skill=folder/'SKILL.md';original=skill.read_bytes().decode('utf8');m=re.match(r'\A---\r?\n.*?\r?\n---\r?\n',original,re.S)
        skill.write_bytes((original[:m.end()]+notice+original[m.end():]).encode('utf8'))
        # New UI metadata only: upstream files above remain unchanged except the declared notice.
        if (folder/'agents/openai.yaml').exists():raise RuntimeError('Do not overwrite upstream UI metadata')
        ui=run([CREATOR/'generate_openai_yaml.py',folder,'--interface','display_name=Scenario · '+name.removeprefix('scenario-unity-'),'--interface','short_description=Guía Unity con adaptación documentada para Edrath','--interface','default_prompt=Usa $'+name+' con el contrato de compatibilidad Windows de Edrath.'])
        if ui['code']:raise RuntimeError(ui)
        validation=run([CREATOR/'quick_validate.py',folder])
        if validation['code']:raise RuntimeError(validation)
        records.append({'name':name,'path':str(folder),'origin':scenario['repo'],'commit':scenario['commit'],'files':checks,'localPatch':'One compatibility notice after frontmatter; local agents/openai.yaml added','validation':validation,'compatibility':'Reference guidance; upstream Mac tool execution not validated/activated on Windows6.5'})
    for prefix in unity['prefixes']:
        name=prefix.rsplit('/',1)[-1];folder=AGENTS/name;checks=[]
        for f in unity['files']:
            if not f['path'].startswith(prefix+'/'):continue
            p=folder/f['path'][len(prefix)+1:];checks.append({'file':str(p),'matchesUpstream':p.exists() and sha(p)==f['sha256']})
        front=meta(folder/'SKILL.md');validation=run([CREATOR/'quick_validate.py',folder])
        records.append({'name':name,'path':str(folder),'origin':unity['repo'],'commit':unity['commit'],'keptExisting':True,'files':checks,'frontmatter':front,'genericValidator':validation,'metadataNote':'Official required_packages is recognized in the current session catalogue but rejected by the bundled generic creator validator. Preserve official metadata; not evidence of a missing skill.','complete':all(c['matchesUpstream'] for c in checks)})
    created=json.loads((BASE/'CreatedSkills.json').read_text(encoding='utf8'))
    for r in created:
        folder=pathlib.Path(r['path']);validation=run([CREATOR/'quick_validate.py',folder]);links=[]
        for target in re.findall(r'\]\(([^)]+)\)',(folder/'SKILL.md').read_text(encoding='utf8')):
            if '://' in target or target.startswith('#'):continue
            p=(folder/target.split('#')[0]).resolve();links.append({'target':target,'exists':p.exists()})
        if validation['code'] or not all(l['exists'] for l in links):raise RuntimeError('Incomplete local skill '+r['name'])
        ui=yaml.safe_load((folder/'agents/openai.yaml').read_text(encoding='utf8'))
        if '$'+r['name'] not in ui['interface']['default_prompt']:raise RuntimeError('Invalid invocation metadata')
        records.append({**r,'validation':validation,'references':links,'uiMetadataValid':True})
    names=[r['name'] for r in records];duplicates={}
    for name in names:
        found=[str(p/name) for p in [AGENTS,DEST] if (p/name/'SKILL.md').is_file()]
        if len(found)!=1:duplicates[name]=found
    syntax=[]
    for folder in [DEST/n for n in names if n.startswith('scenario-')]:
        for p in folder.rglob('*.py'):
            ast.parse(p.read_text(encoding='utf8'),filename=str(p));syntax.append(str(p))
    if duplicates:raise RuntimeError('Duplicate installations '+repr(duplicates))
    result={'success':all(r.get('complete',True) for r in records),'records':records,'duplicates':duplicates,'pythonSourcesParsedNotExecuted':syntax,'externalRuntimeTestsRun':False,'discovery':'Required SKILL.md/name/description and UI metadata exist in supported skill roots. Two official Unity skills are already present in this session catalogue. Newly installed skills require the next Codex turn/catalogue refresh; no live refresh tool is available in this session.','dependenciesInstalled':['scenario-unity-expert (skill only)'],'unityPackagesInstalled':[],'upstreamAutomationExecuted':False}
    out.write_text(json.dumps(result,indent=2,ensure_ascii=False),encoding='utf8')
    print(json.dumps({'success':result['success'],'skills':len(records),'new':len(records)-2,'retained':2,'pythonParsed':len(syntax),'duplicates':duplicates}))
