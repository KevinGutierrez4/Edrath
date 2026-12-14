from pathlib import Path
import json,hashlib,re
R=Path('C:/Users/Kevin/EDRARH');D=R/'.phase-evidence/NivoriaNaufragosInterior_20261207';W=R/'.phase-work/NivoriaAtlasExpansion_20261207'
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
checks=[]
def check(name,condition):
    checks.append({'name':name,'passed':bool(condition)})
    assert condition,name
cfg=read(W/'NaufragosDeliveryConfig.json')
for run in [cfg['edit'],cfg['play']]:
    result=read(W/'Runs'/run/'Result.json');check(run,result['success'] and result['fresh'] and int(result['counts']['failed'])==0 and int(result['counts']['skipped'])==0)
b=read(D/'BuildResult.json');check('Current build',b['success'] and b['errors']==0 and ('-'+cfg['suffix']+'/') in b['path'])
n=read(W/'Native'/cfg['native']/'Receipt.json');check('Actual executable regression',n['success'] and n['fresh'] and n['campaign']['failed']==0 and n['campaign']['runtimeErrors']==0)
i=read(D/'Integrity.json');check('Executable SHA256',i['exeSha256']==sha(R/b['path']));check('Map preserved',i['previousEntranceCorrectionPreserved']);check('Two original files backed up',i['originalBackupFiles']==2)
for row in read(D/'ChangedFiles.json')['files']:check('Source '+row['path'],sha(R/row['path'])==row['sha256'])
for row in read(R/'.phase-backups/NivoriaNaufragosInterior_20261207_01/Manifest.json'):check('Backup '+row['path'],sha(R/'.phase-backups/NivoriaNaufragosInterior_20261207_01'/row['path'])==row['sha256'])
for name in ['Gallery.html','Report.md']:
    txt=(D/name).read_text(encoding='utf8');check('UTF8 '+name,'\ufffd' not in txt)
    links=re.findall(r'(?:src|href)="([^"]+)"',txt) if name.endswith('html') else re.findall(r'\]\(([^)]+)\)',txt)
    for link in links:check('Link '+link,(D/link).exists())
s=read(R/'Docs/DevelopmentRoadmap/CurrentTaskState.json')['phase10NivoriaNaufragosInterior'];check('Open phase, human review pending',not s['phaseClosed'] and not s['humanArtApproved'] and s['saveSchemaUnchanged'] and s['build']==b['path'])
latest={}
for line in (R/'ArtDirection/assets.jsonl').read_text(encoding='utf8').splitlines():
    row=json.loads(line);latest[row['id']]=row
reg=read(D/'Registry.json')
changed={r['path'] for r in read(D/'ChangedFiles.json')['files']}
for ident in reg['newIds']+reg['updatedIds']:
    for f in latest[ident]['files']:
        if ident in reg['newIds'] or f['path'] in changed:check('Registry '+f['path'],sha(R/f['path'])==f['sha256'])
check('Quiet launcher preserved',(R/Path(b['path']).parent/'Jugar-sin-sonido.cmd').exists())
out={'success':True,'checks':checks,'passed':len(checks),'failed':0};(D/'DeliveryAudit.json').write_text(json.dumps(out,indent=2,ensure_ascii=False),encoding='utf8');print(json.dumps({'success':True,'passed':len(checks)}))
