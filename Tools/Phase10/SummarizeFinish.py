import json,sys,hashlib,xml.etree.ElementTree as ET
from pathlib import Path
root=Path(__file__).resolve().parents[2]
evidence=root/'ArtDirection/candidates/NivoriaFinish_v001/Evidence'
out=evidence/sys.argv[1]
if out.exists():raise SystemExit('Preserve previous summary')
summary={'testRuns':[],'builds':[],'nativeRuns':[]}
for receipt in sorted(evidence.glob('*/NativeResult.json')):
 r=json.loads(receipt.read_text(encoding='utf-8-sig'))
 if 'action' in r:
  item={k:r.get(k) for k in ['id','action','success','fresh','nativeExitCode','result','startedUtc','finishedUtc']};item['failures']=[]
  xml=receipt.parent/'results.xml'
  if xml.exists():
   for case in ET.parse(xml).iter('test-case'):
    if case.get('result')!='Passed':item['failures'].append({'name':case.get('name'),'message':case.findtext('failure/message')})
  summary['testRuns'].append(item)
 else:summary['builds'].append(r)
for receipt in sorted(evidence.glob('native*-receipt.json')):summary['nativeRuns'].append(json.loads(receipt.read_text(encoding='utf-8-sig')))
backup=root/'.phase-backups/NivoriaFinish_20261205_01';original=json.loads((backup/'Manifest.json').read_text(encoding='utf-8-sig'));names={x['file'] for x in original}
summary['modifiedOriginals']=[x['file'] for x in original if hashlib.sha256((root/x['file']).read_bytes()).hexdigest()!=x['sha256']]
prior=json.loads((root/'ArtDirection/candidates/NivoriaRegionalCompletion_v001/Evidence/BuildGate.json').read_text(encoding='utf-8-sig'))
prior_names={item['path'] for item in prior['sources']}
summary['newPhase10Sources']=[str(p.relative_to(root)).replace('\\','/') for p in (root/'Assets/Game/Scripts/Phase10').rglob('*') if p.suffix in ['.cs','.asmref'] and str(p.relative_to(root)).replace('\\','/') not in prior_names]
summary['newSourcesComparedAgainst']='ArtDirection/candidates/NivoriaRegionalCompletion_v001/Evidence/BuildGate.json'
out.write_text(json.dumps(summary,ensure_ascii=False,indent=2),encoding='utf-8')
print(json.dumps({'summary':str(out.relative_to(root)),'testRuns':len(summary['testRuns']),'nativeRuns':len(summary['nativeRuns'])}))
