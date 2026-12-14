import json,sys,subprocess
from pathlib import Path
root=Path(__file__).resolve().parents[2]
folder=root/'Docs/Phase9/NaturalWayfinding_20261201_01/Registry'
data=json.loads((folder/'wayfinding-midroad-02.json').read_text(encoding='utf-8'))
data['tool']['script']='Tools/NaturalWayfinding/Run.cjs'
data['note']+=' Metadata correction: producer was the Editor runner, not the Windows player runner; original ledger revision preserved.'
target=folder/'wayfinding-midroad-02-tool-correction.json'
with target.open('x',encoding='utf-8') as f: json.dump(data,f,indent=2)
subprocess.run([sys.executable,'C:/Users/Kevin/.agents/skills/art-asset-registry/scripts/registry.py','record','--root',str(root),'--json',str(target)],check=True)
