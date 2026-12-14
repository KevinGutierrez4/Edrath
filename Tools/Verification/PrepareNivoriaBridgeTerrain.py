from pathlib import Path
import shutil
ROOT=Path('C:/Users/Kevin/EDRARH');DOC=ROOT/'Docs/Phase10/EntrancesImplementation_20261207'
p=ROOT/'Assets/Game/Scripts/Phase10/Runtime/NivoriaPermafrostAscent.cs';s=p.read_text(encoding='utf8');old='rockVertices.Add(offset+new Vector3(px,h,pz));'
assert s.count(old)==1 and 'BridgeRavine' not in s
shutil.copy2(p,DOC/'Stage/NivoriaPermafrostAscent.cs.before-bridge-ravine')
s=s.replace(old,'/* BridgeRavine: scenery only; deck collision remains level. */ if(pz>1&&pz<10&&Mathf.Abs(px)<11)h-=9*Mathf.Sin((pz-1)*Mathf.PI/9)*Mathf.SmoothStep(1,0,Mathf.Abs(px)/11);'+old)
p.write_text(s,encoding='utf8')
print('Visual ravine under bridge added; no collision or route metrics changed')
