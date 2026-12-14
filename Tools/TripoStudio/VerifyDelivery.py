"""Scoped hash/backup checks for this production. Does not rewrite asset records."""
from pathlib import Path
import datetime,hashlib,json
ROOT=Path(__file__).resolve().parents[2]
DOC=ROOT/'Docs/Phase9/TripoStudioProduction_20261125_01'
BACKUP=ROOT/'.phase-backups/Phase9TripoProductionBefore_20261125_01'
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
    baseline=json.loads((BACKUP/'Manifest.json').read_text());protected=[];copies=[]
    mutable={'Docs/DevelopmentRoadmap/CurrentTaskState.json','Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md','ArtDirection/assets.jsonl'}
    for row in baseline['files']:
        p=ROOT/row['path'];b=BACKUP/row['path'];copies.append({'file':row['path'],'backupMatches':b.is_file() and sha(b)==row['sha256']})
        if row['path'] not in mutable:protected.append({'file':row['path'],'unchanged':sha(p)==row['sha256']})
    latest={}
    for line in (ROOT/'ArtDirection/assets.jsonl').read_text(encoding='utf-8-sig').splitlines():
        r=json.loads(line)
        if r['id'].startswith('phase9/tripo-studio/v001/'):latest[r['id']]=r
    checked=0;bad=[]
    for aid,r in latest.items():
        for f in r['files']:
            p=ROOT/f['path'];checked+=1
            if not p.is_file() or f.get('sha256')!=sha(p):bad.append({'id':aid,'file':f['path'],'exists':p.is_file()})
    prefix=(ROOT/'ArtDirection/assets.jsonl').read_bytes().startswith((BACKUP/'ArtDirection/assets.jsonl').read_bytes())
    state_before=json.loads((BACKUP/'Docs/DevelopmentRoadmap/CurrentTaskState.json').read_text(encoding='utf-8-sig'))
    state_now=json.loads((ROOT/'Docs/DevelopmentRoadmap/CurrentTaskState.json').read_text(encoding='utf-8-sig'));state_now.pop('phase9TripoStudioProductionTask',None)
    state_preserved=state_before==state_now
    result={'utc':datetime.datetime.now(datetime.timezone.utc).isoformat(),'scope':'This Tripo production only; unrelated historical ledger issues not certified.',
        'protected':protected,'backups':copies,'ledgerPrefixPreserved':prefix,'historicalTaskStatePreserved':state_preserved,
        'scopedLedgerRecords':len(latest),'scopedFilesChecked':checked,'mismatches':bad,
        'passed':all(x['unchanged'] for x in protected) and all(x['backupMatches'] for x in copies) and prefix and state_preserved and not bad}
    (DOC/'IntegrityFinal.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf-8')
    files=[]
    paths=set()
    for r in latest.values():
        for f in r['files']:paths.add(f['path'])
    for folder in ['Tools/TripoStudio','Assets/Tools/TripoStudio']:
        paths.update(p.relative_to(ROOT).as_posix() for p in (ROOT/folder).rglob('*') if p.is_file() and '__pycache__' not in p.parts)
    for path in sorted(paths):
        p=ROOT/path
        if p.is_file():files.append({'path':path,'bytes':p.stat().st_size,'sha256':sha(p)})
    (DOC/'DeliveryFiles.json').write_text(json.dumps({'utc':result['utc'],'files':files,'includesPreservedHistoricalModels':True,
      'activeCandidates':'ProductionInventory.json','credentialsIncluded':False},ensure_ascii=False,indent=2),encoding='utf-8')
    print(json.dumps({'passed':result['passed'],'protectedUnchanged':sum(x['unchanged'] for x in protected),'backupCopies':len(copies),'records':len(latest),'files':checked,'mismatches':bad,'historicalTaskStatePreserved':state_preserved},ensure_ascii=False))
    raise SystemExit(0 if result['passed'] else 2)
if __name__=='__main__':main()
