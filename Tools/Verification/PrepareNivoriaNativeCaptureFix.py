from pathlib import Path
import shutil
ROOT=Path('C:/Users/Kevin/EDRARH');DOC=ROOT/'Docs/Phase10/EntrancesImplementation_20261207';RUNTIME=ROOT/'Assets/Game/Scripts/Phase10/Runtime'
p=RUNTIME/'NivoriaNativeVerification.Ascent.cs';s=p.read_text(encoding='utf8');assert 'string capturePrefix' not in s
shutil.copy2(p,DOC/'Stage/NivoriaNativeVerification.Ascent.cs.before-capture-fix')
s=s.replace('TraversePermafrostAscent()','TraversePermafrostAscent(string capturePrefix="Ascent")').replace('Capture("Ascent-entry-bridge")','Capture(capturePrefix+"-entry-bridge")').replace('Capture("Ascent-aerial-warning-"+i)','Capture(capturePrefix+"-aerial-warning-"+i)').replace('Capture("Ascent-summit-rift")','Capture(capturePrefix+"-summit-rift")');p.write_text(s,encoding='utf8')
p=RUNTIME/'NivoriaNativeVerification.Finish.cs';s=p.read_text(encoding='utf8');assert s.count('TraversePermafrostAscent()')==1
shutil.copy2(p,DOC/'Stage/NivoriaNativeVerification.Finish.cs.before-capture-fix');p.write_text(s.replace('TraversePermafrostAscent()','TraversePermafrostAscent("Finish-Ascent")'),encoding='utf8')
p=ROOT/'Assets/Game/Scripts/Phase10/Editor/NivoriaEntrancesBuild.cs';s=p.read_text(encoding='utf8');assert '20261207-01' in s
shutil.copy2(p,DOC/'Stage/NivoriaEntrancesBuild.cs.before-build02');p.write_text(s.replace('20261207-01','20261207-02'),encoding='utf8')
shutil.copy2(DOC/'BuildGate.json',DOC/'BuildGate-first-build.json')
print('Native visit capture names separated; first failed run and build retained')
