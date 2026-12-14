"""Task-scoped ledger records using the installed registry validator/append writer."""
import json,hashlib,sys,datetime
from pathlib import Path
ROOT=Path('C:/Users/Kevin/EDRARH');DOC=ROOT/'Docs/Phase10/EntrancesImplementation_20261207'
sys.path.insert(0,'C:/Users/Kevin/.agents/skills/art-asset-registry/scripts')
import registry_ledger as ledger
def record(ident,kind,source,files,parent,note,params=None):
    rows=ledger.load(ROOT/'ArtDirection/assets.jsonl');rev=ledger.last_rev(rows,ident)
    if rev and not ident.startswith('nivoria/entrance-runtime-'):raise RuntimeError('Record already exists; explicit revision required')
    entries=[]
    for p,role in files:
        f=ROOT/p;entries.append({'path':p,'role':role,'sha256':hashlib.sha256(f.read_bytes()).hexdigest(),'bytes':f.stat().st_size})
    rec={'schema':1,'id':ident,'rev':1,'ts':datetime.datetime.now(datetime.timezone.utc).strftime('%Y-%m-%dT%H:%M:%SZ'),'kind':kind,'status':'candidate','source':source,'files':entries,'parent':parent,'note':note,'tool':{'skill':'imagegen' if kind=='sheet' else 'unity-3d-models','script':'built-in image_gen' if kind=='sheet' else 'single Tripo Studio batch + local Blender/Unity'}}
    if params:rec['params']=params
    errors=ledger.validate(rec)
    if errors:raise RuntimeError(errors)
    ledger.append(ROOT/'ArtDirection/assets.jsonl',rec,assign_rev=True,expect_rev=rev)
    print(ident)
if __name__=='__main__':
    if len(sys.argv)>1 and sys.argv[1]=='models':
        files=[]
        for directory in [ROOT/'ArtDirection/raw/3d/NivoriaEntrances_20261207',ROOT/'ArtDirection/derived/3d/NivoriaEntranceKit_v001']:
            files += [(f.relative_to(ROOT).as_posix(),'source' if '/raw/' in f.as_posix() else 'derived') for f in directory.iterdir() if f.is_file()]
        files += [('Docs/Phase10/EntrancesImplementation_20261207/Tripo/Inspection-01.json','derived'),('Docs/Phase10/EntrancesImplementation_20261207/Tripo/DerivedKit-01.json','derived')]
        record('nivoria/entrance-model-batch-20261207-v001','mesh','generated',files,['nivoria/entrance-model-sheet-20261207-v001'],'Exactly one HD v3.5 standard generation, requested160000, actual158772 triangles; one FBX conversion of same model. Four connected pieces, UV/topology retained, no remesh/decimation. Credit charge and balance not exposed; do not claim free. Runtime import acceptance pending.',{'server_label':'Tripo Studio official ephemeral connection','model':'v3.5-20261108','face_limit':160000,'texture_quality':'standard','generation_calls':1})
        sys.exit(0)
    prompt='Docs/Phase10/EntrancesImplementation_20261207/ModelSheetPrompt.txt'
    record('nivoria/entrance-model-sheet-20261207-v001','sheet','generated',[(str((DOC/'NivoriaEntranceModels-Sheet-v001.png').relative_to(ROOT)).replace('\\','/'),'source'),(prompt,'source')],['nivoria/entrance-concepts-20261207-v002'],'One four-object sheet for one Tripo job; runtime and model quality remain pending human review.',{'prompt_file':prompt,'prompt_sha256':hashlib.sha256((ROOT/prompt).read_bytes()).hexdigest()})
