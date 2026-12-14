"""Pin the actual source before QA, then require actual XML receipts and unchanged source."""
from pathlib import Path
import argparse,datetime,hashlib,json,xml.etree.ElementTree as ET
R=Path(__file__).resolve().parents[2]
E=R/'Docs/Phase9/Evidence/VisualGameplayCorrections_20261125_01'
def sources():
    return [{'path':p.relative_to(R).as_posix(),'sha256':hashlib.sha256(p.read_bytes()).hexdigest()} for folder in ('Assets','Packages','ProjectSettings') for p in sorted((R/folder).rglob('*')) if p.is_file()]
def main():
    a=argparse.ArgumentParser();a.add_argument('action',choices=['snapshot','gate']);a.add_argument('--snapshot',required=True);a.add_argument('--runs',nargs='+');args=a.parse_args();snapshot=E/(args.snapshot+'.json')
    if args.action=='snapshot':
        assert not snapshot.exists(),'Preserve old QA snapshot';s=sources();snapshot.write_text(json.dumps({'utc':datetime.datetime.now(datetime.timezone.utc).isoformat(),'sources':s},indent=2),encoding='utf8');print('Pinned',len(s));return
    before=json.loads(snapshot.read_text(encoding='utf8'));now=sources();assert before['sources']==now,'Source changed during QA; inspect and repeat affected verification'
    assert args.runs,'Explicit current run IDs required';tests=[]
    for rid in args.runs:
        p=R/'Docs/Verification/Phase2Billboard/runs'/(rid+'.json');d=json.loads(p.read_text(encoding='utf-8-sig'));cases=list(ET.parse(p.with_suffix('.xml')).iter('test-case'));assert d['success'] and d['failed']==0 and d['passed']>0 and d.get('skipped',0)==0 and d.get('inconclusive',0)==0,rid;assert len(cases)==d['passed'] and all(c.get('result')=='Passed' for c in cases),rid
        restored=p.with_name(rid+'-settings-restored.json');clean=json.loads(restored.read_text(encoding='utf-8-sig'));assert clean['success'] and all(f['sha256']==f['afterSha256'] for f in clean['files']),rid+' settings'
        tests.append({'path':p.relative_to(R).as_posix(),'sha256':hashlib.sha256(p.read_bytes()).hexdigest(),'passed':d['passed'],'failed':0,'settingsRestored':restored.relative_to(R).as_posix()})
    exe=R/'Builds/Windows/edrath-f9-cumulative-20261122-04/Edrath.exe';assert hashlib.sha256(exe.read_bytes()).hexdigest()=='6456584d36a1ed8f5a4662a524f11bf1da4c580870aa6257e4cf086300f4f615','Protected executable changed'
    out=E/'BuildGate.json';assert not out.exists(),'Preserve old gate';out.write_text(json.dumps({'passed':True,'utc':datetime.datetime.now(datetime.timezone.utc).isoformat(),'sourceCount':len(now),'sources':now,'tests':tests,'snapshot':snapshot.relative_to(R).as_posix(),'scope':'Executed current tests and exact source pin across QA; approval of art remains human, F9 open.'},indent=2),encoding='utf8');print(json.dumps({'sourceCount':len(now),'tests':tests}))
if __name__=='__main__':main()
