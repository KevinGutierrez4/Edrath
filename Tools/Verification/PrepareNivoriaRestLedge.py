from pathlib import Path
import shutil
ROOT=Path('C:/Users/Kevin/EDRARH');DOC=ROOT/'Docs/Phase10/EntrancesImplementation_20261207'
p=ROOT/'Assets/Game/Scripts/Phase10/Runtime/NivoriaPermafrostAscent.cs';s=p.read_text(encoding='utf8');old='            Brazier(offset+new Vector3(4,0,3));'
assert s.count(old)==1 and 'AscentRestApron' not in s
shutil.copy2(p,DOC/'Stage/NivoriaPermafrostAscent.cs.before-rest-support')
new='''            Bevel("AscentRestApron",offset+new Vector3(3.5f,-.4f,3),new Vector3(4,.4f,6),Masonry,true);
            foreach(float z in new[]{.7f,5.3f})Bevel("AscentRestFoundation",offset+new Vector3(4.8f,-8,z),new Vector3(1.1f,7.8f,1.1f),Rock,false);
            Box("AscentRestOuterRail",offset+new Vector3(5.35f,.55f,3),new Vector3(.15f,1.1f,5.6f),Wood,true);
            Brazier(offset+new Vector3(4,0,3));'''
p.write_text(s.replace(old,new),encoding='utf8')
p=ROOT/'Assets/Game/Scripts/Phase10/Editor/NivoriaEntrancesBuild.cs';s=p.read_text(encoding='utf8');assert '20261207-03' in s;shutil.copy2(p,DOC/'Stage/NivoriaEntrancesBuild.cs.before-build04');p.write_text(s.replace('20261207-03','20261207-04'),encoding='utf8')
shutil.copy2(DOC/'BuildGate.json',DOC/'BuildGate-third-build.json')
print('Supported rest ledge added at bridge; original route metrics retained')
