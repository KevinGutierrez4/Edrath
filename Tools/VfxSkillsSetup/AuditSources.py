"""Read-only project inventory and pinned upstream source staging. No upstream code execution."""
import concurrent.futures, hashlib, json, pathlib, urllib.request
ROOT=pathlib.Path(r'C:/Users/Kevin/EDRARH')
BASE=ROOT/'.phase-evidence/VfxSkillsSetup_20261208'
BASE.mkdir(parents=True,exist_ok=True)
REPOS={'scenario-labs/skills':'65cdc363ac004173c644c0758265946c1fcdef22','Unity-Technologies/skills':'47a7723ca7f8d4e8fccd26eeb9bb98ab29716ae3'}
NAMES=['scenario-unity-vfx','scenario-unity-shaders','scenario-unity-rendering-lighting','scenario-unity-performance','scenario-unity-expert']
def request(url):
    with urllib.request.urlopen(urllib.request.Request(url,headers={'User-Agent':'Codex-Edrath-Skill-Audit'}),timeout=60) as r:return r.read()
def stage(repo,sha):
    tree=json.loads(request(f'https://api.github.com/repos/{repo}/git/trees/{sha}?recursive=1'))
    if tree.get('truncated'):raise RuntimeError('Incomplete repository tree')
    names=NAMES if repo.startswith('scenario') else ['urp-postprocessing','shader-graph-create-custom-node']
    prefixes=[]
    for name in names:
        hits=[n['path'].rsplit('/',1)[0] for n in tree['tree'] if n['path'].endswith('/'+name+'/SKILL.md')]
        if len(hits)!=1:raise RuntimeError((name,hits))
        prefixes.extend(hits)
    output=BASE/'Sources'/repo.split('/')[0]
    selected=[n for n in tree['tree'] if n['type']=='blob' and (any(n['path'].startswith(p+'/') for p in prefixes) or n['path'] in ['README.md','INSTALL.md','LICENSE','LICENSE.md','skills/game-engines/unity/README.md'])]
    def fetch(entry):
        if entry.get('mode')=='120000':raise RuntimeError('Symlink rejected: '+entry['path'])
        rel=pathlib.PurePosixPath(entry['path'])
        if '..' in rel.parts:raise RuntimeError('Unsafe source path')
        p=output/str(rel);p.parent.mkdir(parents=True,exist_ok=True)
        data=request(f'https://raw.githubusercontent.com/{repo}/{sha}/{entry["path"]}')
        p.write_bytes(data)
        return {'path':entry['path'],'sha256':hashlib.sha256(data).hexdigest(),'bytes':len(data),'gitBlob':entry['sha']}
    with concurrent.futures.ThreadPoolExecutor(max_workers=6) as pool:files=list(pool.map(fetch,selected))
    return {'repo':repo,'commit':sha,'prefixes':prefixes,'files':files,'staging':str(output),'executedUpstreamCode':False}
if __name__=='__main__':
    records=[stage(repo,sha) for repo,sha in REPOS.items()]
    (BASE/'Sources.json').write_text(json.dumps(records,indent=2),encoding='utf8')
    print(json.dumps([{'repo':r['repo'],'files':len(r['files']),'paths':r['prefixes']} for r in records]))
