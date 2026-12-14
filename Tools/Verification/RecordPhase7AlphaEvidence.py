import pathlib,json,copy,sys,subprocess
r=pathlib.Path(__file__).resolve().parents[2];e=r/'Docs/Phase7/Evidence/20261116-01';p=e/'RegistryAlphaWitness.json';assert not p.exists()
perf=json.loads((e/'native-f7-20261116-03/performance.json').read_text(encoding='utf-8-sig'));assert all(o['grassCovered']>16 and o['sumError']==0 for o in perf['overlaps'])
records=[json.loads(line) for line in (r/'ArtDirection/assets.jsonl').read_text(encoding='utf-8').splitlines()];item=copy.deepcopy([v for v in records if v['id']=='phase7/alpha-overlap-diagnostic/v001'][-1])
for key in ['schema','rev','ts']:item.pop(key,None)
for f in item['files']:
    for key in ['sha256','bytes']:f.pop(key,None)
item['inputs']=['Docs/Phase7/Evidence/20261116-01/native-f7-20261116-03/performance.json'];item['status']='candidate';item['note']='Complete calibration now includes separate grass-only and sprite-only witnesses and exact additivity. Diagnostic capture uses individual draws, production/FPS use instancing. Earlier native01/02 alpha maps were partial and are not reused as full vegetation coverage. No GPU-time/discarded-texel cost or human art approval claim.'
p.write_text(json.dumps(item,indent=2),encoding='utf-8');result=subprocess.run([sys.executable,'C:/Users/Kevin/.agents/skills/art-asset-registry/scripts/registry.py','record','--root',str(r),'--json',str(p)],capture_output=True,text=True);(e/'RegistryAlphaWitness-result.txt').write_text(result.stdout+result.stderr,encoding='utf-8');print(result.returncode,result.stdout,flush=True);assert result.returncode==0
