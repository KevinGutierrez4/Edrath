"""Append only candidate import records for actual successful Unity receipts."""
from pathlib import Path
import hashlib,json,subprocess,sys

ROOT=Path(__file__).resolve().parents[2]
DOC=ROOT/'Docs/Phase9/TripoStudioProduction_20261125_01'
REG=Path.home()/'.agents/skills/art-asset-registry/scripts/registry.py'

def main():
    done=[]
    for p in sorted((DOC/'Unity').glob('*/native-result.json')):
        run=json.loads(p.read_text(encoding='utf-8'))
        if run.get('nativeExitCode')!=0 or not run.get('receiptRunMatches') or not run.get('receipt',{}).get('success'):continue
        for row in run['receipt']['items']:
            if 'source' not in row:continue # Final library inspection reads existing records; it creates no models.
            name=row['id'];marker=p.parent/(name+'-registry.json')
            if marker.exists():continue
            folder=ROOT/Path(row['source']).parent
            files=[{'path':x.relative_to(ROOT).as_posix(),'role':'derived'} for x in folder.rglob('*') if x.is_file()]
            if folder.with_suffix('.meta').exists():files.append({'path':folder.with_suffix('.meta').relative_to(ROOT).as_posix(),'role':'derived'})
            files += [{'path':Path(x).relative_to(ROOT).as_posix(),'role':'preview'} for x in row['captures']]
            derived=bool(row.get('parent'))
            script='Assets/Tools/TripoStudio/Editor/'+('DerivedCandidateAuthor.cs' if derived else 'StudioCandidateAudit.cs')
            record={'id':'phase9/tripo-studio/v001/'+name.lower()+'/unity-candidate',
              'kind':'mesh','class':'hero-prop' if name.startswith('Bridge') else 'env-prop',
              'status':'candidate','source':'authored','files':files,
              'parent':['phase9/tripo-studio/v001/'+(row['parent'].lower()+'/unity-candidate' if derived else name.lower()+'/export')],
              'tool':{'script':script,'version':'1'},
              'params':{'server_label':'tripo-studio','workflow_sha256':hashlib.sha256((ROOT/script).read_bytes()).hexdigest()},
              'gates':[{'name':'native-unity-import','value':run['nativeExitCode'],'limit':0,'pass':True},
                       {'name':'finite-vertices','value':row['finiteVertices'],'limit':True,'pass':row['finiteVertices']},
                       {'name':'uv-complete','value':row['uvComplete'],'limit':True,'pass':row['uvComplete']},
                       {'name':'urp-material','value':row['urpMaterial'],'limit':True,'pass':row['urpMaterial']}],
              'note':'Unity imported/captured candidate. Human art approval and map/collision fitting remain pending.'+(' Local clipping of existing source; no extra generation. Cut-graph warnings: '+str(row.get('cutGraphWarnings',0)) if derived else '')}
            req=p.parent/(name+'-registry-input.json');req.write_text(json.dumps(record,indent=2),encoding='utf-8')
            r=subprocess.run([sys.executable,str(REG),'record','--root',str(ROOT),'--json',str(req)],capture_output=True,text=True,encoding='utf-8',cwd=ROOT)
            marker.write_text(json.dumps({'exitCode':r.returncode,'stdout':r.stdout,'stderr':r.stderr},indent=2),encoding='utf-8')
            if r.returncode:raise RuntimeError('Registry refused '+name)
            done.append(name)
    print(json.dumps({'registered':done,'approvedByScript':False}))

if __name__=='__main__':main()
