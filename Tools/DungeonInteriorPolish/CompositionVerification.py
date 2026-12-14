"""Summarise fresh receipts and latest per-case NUnit verdicts without hiding failed runs."""
from pathlib import Path
import json, xml.etree.ElementTree as ET
root=Path(__file__).resolve().parents[2]
doc=root/'Docs/Phase9/DungeonComposition_20261205_01'
runs=[]
for p in (doc/'Runs').glob('*/Result.json'):
    r=json.loads(p.read_text(encoding='utf-8-sig'));r['receipt']=str(p.relative_to(root)).replace('\\','/');runs.append(r)
runs.sort(key=lambda r:r['finishedUtc'])
cases={}
for r in runs:
    p=root/Path(r['receipt']).parent/'results.xml'
    if not r.get('fresh') or not p.exists():continue
    for case in ET.parse(p).iter('test-case'):
        key=(r['action'],case.attrib['fullname'])
        cases[key]={'mode':r['action'],'case':case.attrib['fullname'],'result':case.attrib['result'],'run':r['id'],'xml':str(p.relative_to(root)).replace('\\','/')}
required=['cinematic-composition-functional-b-01','cinematic-composition-functional-c-02','cinematic-composition-edit-close-01']
gates=[]
for name in required:
    r=next((r for r in runs if r['id']==name),None);gates.append({'run':name,'pass':bool(r and r.get('fresh') and r.get('success'))})
native=doc/'Processes/composition-final-audit-01/NativeResult.json'
gates.append({'run':'composition-final-audit-01','pass':native.exists() and json.loads(native.read_text()).get('success',False)})
inventory=json.loads((doc/'EvidenceInventory.json').read_text());gates.append({'run':'protected-files','pass':all(r['unchanged'] for r in inventory['protectedFiles'])})
gates.append({'run':'registry-task-hashes','pass':json.loads((doc/'RegistryTaskCheck.json').read_text())['success']})
rows=list(cases.values());counts={mode:{'passed':sum(r['mode']==mode and r['result']=='Passed' for r in rows),'failed':sum(r['mode']==mode and r['result']!='Passed' for r in rows)} for mode in ['edit','play']}
success=all(g['pass'] for g in gates) and all(r['result']=='Passed' for r in rows) and counts['edit']['passed']==20 and counts['play']['passed']==10
out={'success':success,'scope':'Latest fresh XML verdict per distinct case; debug runs remain on disk and failed receipts are not reclassified. Reuse of earlier passes is limited to production code/geometry unchanged since that pass. No build, physical-device or human art approval.','counts':counts,'gates':gates,'cases':rows,'failedRunReceipts':[r['receipt'] for r in runs if not r.get('success')]}
(doc/'VerificationSummary.json').write_text(json.dumps(out,indent=2),encoding='utf-8');print(json.dumps({'success':success,'counts':counts,'gates':gates}));raise SystemExit(0 if success else 2)
