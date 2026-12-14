from pathlib import Path
import json,hashlib,shutil
root=Path('C:/Users/Kevin/EDRARH');doc=root/'Docs/Phase10/EntranceExpansion_20261207'
assert json.loads((doc/'Native/expansion-native-01/Receipt.json').read_text(encoding='utf8'))['success']
assert json.loads((doc/'Pipeline.json').read_text(encoding='utf8'))['finishedUtc']
backup=root/'.phase-backups/NivoriaExpansionShaderClamp_20261207_01';backup.mkdir()
paths=['Assets/Game/Resources/Nivoria/EntranceExpansion/ArcticMeshVolume.shader','Assets/Game/Scripts/Phase10/Editor/NivoriaEntranceExpansionBuild.cs']
rows=[]
for rel in paths:
 p=root/rel;target=backup/rel;target.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(p,target);rows.append({'path':rel,'sha256':hashlib.sha256(p.read_bytes()).hexdigest()})
(backup/'Manifest.json').write_text(json.dumps({'files':rows},indent=2))
p=root/paths[0];s=p.read_text(encoding='utf8');old='pow(1-abs(dot(normalize(i.normalWS),GetWorldSpaceNormalizeViewDir(i.positionWS))),1.4)';assert old in s;s=s.replace(old,'pow(saturate(1-abs(dot(normalize(i.normalWS),GetWorldSpaceNormalizeViewDir(i.positionWS)))),1.4)');p.write_text(s,encoding='utf8')
p=root/paths[1];s=p.read_text(encoding='utf8').replace('BuildGate.json','BuildGate02.json').replace('BuildResult.json','BuildResult02.json').replace('BuildMessages.txt','BuildMessages02.txt').replace('edrath-f10-entrance-expansion-20261207-01','edrath-f10-entrance-expansion-20261207-02');p.write_text(s,encoding='utf8')
p=root/'Tools/Verification/PrepareNivoriaExpansionBuild.cjs';s=p.read_text(encoding='utf8').replace('expansion-edit-03','expansion-edit-04').replace('expansion-play-03','expansion-play-04').replace('VisualReview.json','VisualReview04.json').replace('BuildGate.json','BuildGate02.json');p.write_text(s,encoding='utf8')
p=root/'Tools/Verification/RunNivoriaExpansionNative.cjs';s=p.read_text(encoding='utf8').replace('edrath-f10-entrance-expansion-20261207-01','edrath-f10-entrance-expansion-20261207-02');p.write_text(s,encoding='utf8')
p=root/'Tools/Verification/RunNivoriaEntranceExpansion.cjs';s=p.read_text(encoding='utf8').replace("doc,'BuildResult.json'","doc,'BuildResult02.json'");p.write_text(s,encoding='utf8')
p=root/'Tools/Verification/FinalizeNivoriaEntranceExpansion.py';s=p.read_text(encoding='utf8').replace('expansion-edit-03','expansion-edit-04').replace('expansion-play-03','expansion-play-04').replace('expansion-build-01','expansion-build-02').replace('expansion-native-01','expansion-native-02').replace('BuildResult.json','BuildResult02.json').replace('edrath-f10-entrance-expansion-20261207-01','edrath-f10-entrance-expansion-20261207-02');s=s.replace('## Fallos y límites documentados','## Fallos y límites documentados\n\nLa build01 compiló y completó su regresión nativa, pero emitió una advertencia nueva del shader de malla3D: la base de pow podía ser negativa por precisión numérica en el cálculo del borde. Se conservó esa build y se limitó la base a [0,1] mediante saturate; después se repitieron EditMode, PlayMode, compilación y ejecutable. Respaldo adicional: .phase-backups/NivoriaExpansionShaderClamp_20261207_01/Manifest.json.');p.write_text(s,encoding='utf8')
p=root/'Tools/Verification/VerifyNivoriaExpansionDelivery.cjs';s=p.read_text(encoding='utf8').replace("'Pipeline.json'","'Pipeline02.json'").replace('expansion-edit-03','expansion-edit-04').replace('expansion-play-03','expansion-play-04').replace('expansion-build-01','expansion-build-02').replace('expansion-native-01','expansion-native-02').replace('BuildResult.json','BuildResult02.json').replace('edrath-f10-entrance-expansion-20261207-01','edrath-f10-entrance-expansion-20261207-02');p.write_text(s,encoding='utf8')
print(json.dumps({'shaderClamped':True,'preservedFirstBuild':True,'backup':str(backup)}))
