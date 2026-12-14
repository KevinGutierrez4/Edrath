"""Preserve source and record the user's actual G2 approval before implementation."""
import pathlib,json,hashlib,shutil,datetime,subprocess,sys
R=pathlib.Path(__file__).resolve().parents[2];D=R/'Docs/Phase8';E=D/'Evidence/Implementation-20261116-01';B=R/'.phase-backups/Phase8ImplementationBefore_20261116_01'
assert not B.exists() and not E.exists();B.mkdir();E.mkdir()
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
files=[p for name in ['Assets','Packages','ProjectSettings','Docs/Phase8'] for p in (R/name).rglob('*') if p.is_file()]
files +=[R/p for p in ['ArtDirection/assets.jsonl','Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md','Docs/DevelopmentRoadmap/CurrentTaskState.json','Docs/DevelopmentRoadmap/DefinitiveMasterChecklist.md','Docs/VisualAuditAndCamera/GDD_v3_FULL_readonly.txt']]
rows=[]
for p in sorted(files):
    relative=p.relative_to(R).as_posix();dest=B/relative;dest.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(p,dest);h=sha(p);assert sha(dest)==h
    rows.append(dict(path=relative,sha256=h,bytes=p.stat().st_size))
(B/'Manifest.json').write_text(json.dumps(dict(utc=datetime.datetime.now(datetime.timezone.utc).isoformat(),files=rows,verified=True),indent=2),encoding='utf-8')
geo=json.loads((D/'GeographicProposalG2.json').read_text(encoding='utf-8'));selected=[r['image'] for r in geo['regions']]
approval=dict(utc=datetime.datetime.now(datetime.timezone.utc).isoformat(),user='Kevin',quote='si estan muy bien',context='Response to the delivered G2 gallery with four illustrated regional maps and unnamed settlement designs.',
 scope='Approval of the selected G2 visual/geographic base to continue the already requested F8 implementation. No approval of new place names, lore, quests, physical city interiors, fast travel or F9.',
 files=[dict(path=p,sha256=sha(R/p)) for p in selected],humanVisualApproval=True,editableCartographicBase=True)
(D/'G2Approval_20261116.json').write_text(json.dumps(approval,indent=2,ensure_ascii=False),encoding='utf-8')
geo.update(status='APPROVED_VISUAL_BASE_FOR_IMPLEMENTATION',geographyApproved=True,humanArtApproval=True,approval='G2Approval_20261116.json')
(D/'GeographicProposalG2.json').write_text(json.dumps(geo,indent=2,ensure_ascii=False),encoding='utf-8')
for region in geo['regions']:
    ident='phase8/atlas-g2/'+region['id']+'/'+region['version']
    out=subprocess.run([sys.executable,'C:/Users/Kevin/.agents/skills/art-asset-registry/scripts/registry.py','status',ident,'approved','--root',str(R),'--approver','Kevin','--evidence','phase8/atlas-g2/browser-review/v001','--note','User approved the delivered G2 selected maps: si estan muy bien. Visual/cartographic base only; no new lore or runtime acceptance.'],capture_output=True,text=True)
    (E/('ApprovalRegistry-'+region['id']+'.txt')).write_text(out.stdout+out.stderr,encoding='utf-8');assert out.returncode==0,out.stdout+out.stderr
print(json.dumps(dict(backedFiles=len(rows),selectedApproved=4,backupVerified=True,phase8Closed=False)),flush=True)
