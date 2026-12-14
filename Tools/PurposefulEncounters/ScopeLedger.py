import json,sys,subprocess,shutil
from pathlib import Path
def check(root,doc):
    records=[json.loads(line) for line in (root/'ArtDirection/assets.jsonl').read_text(encoding='utf-8').splitlines() if line.strip()];by={}
    for record in records:by.setdefault(record['id'],[]).append(record)
    ids={key for key in by if key.startswith(('phase9/purposeful-encounters/','phase9/first-lament-route/'))};pending=list(ids)
    while pending:
        key=pending.pop();record=by[key][-1]
        dependencies=list(record.get('parent',[]))+[link.get('to') for link in record.get('links',[]) if isinstance(link,dict) and link.get('to') in by]
        for parent in dependencies:
            if parent not in by:raise ValueError('Unresolved real parent '+str(parent))
            if parent not in ids:ids.add(parent);pending.append(parent)
    folder=doc/'Registry';old=folder/'ScopedCheck.json'
    if old.exists() and json.loads(old.read_text(encoding='utf-8')).get('exit')==2 and not (folder/'ScopedCheck-initial-missing-parent.json').exists():shutil.copyfile(old,folder/'ScopedCheck-initial-missing-parent.json')
    scoped=folder/'ScopedLedger.jsonl';scoped.write_text('\n'.join(json.dumps(record,ensure_ascii=False) for record in records if record['id'] in ids)+'\n',encoding='utf-8')
    result=subprocess.run([sys.executable,'C:/Users/Kevin/.agents/skills/art-asset-registry/scripts/registry.py','check','--root',str(root),'--ledger',str(scoped),'--json'],capture_output=True,text=True,encoding='utf-8');old.write_text(result.stdout,encoding='utf-8');print('Lineage-aware scoped registry exit',result.returncode);return result.returncode
if __name__=='__main__':
    root=Path(__file__).resolve().parents[2];sys.exit(check(root,root/'Docs/Phase9/PurposefulEncounters_20261201_01'))
