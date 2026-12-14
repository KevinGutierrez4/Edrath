from pathlib import Path
import json,hashlib,shutil,subprocess
root=Path('C:/Users/Kevin/EDRARH');stage=root/'.phase-work/NivoriaRoofIdentity_20261208';backup=root/'.phase-backups/NivoriaRoofIdentity_20261208_01'
expected=json.loads((stage/'ExpectedSources.json').read_text(encoding='utf8'))
for row in expected:assert hashlib.sha256((root/row['path']).read_bytes()).hexdigest()==row['sha256'],row['path']+' changed externally'
backup.mkdir(exist_ok=False)
for row in expected:
    p=root/row['path'];q=backup/row['path'];q.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(p,q);assert hashlib.sha256(q.read_bytes()).hexdigest()==row['sha256']
(backup/'Manifest.json').write_text(json.dumps(dict(verified=True,files=expected),indent=2),encoding='utf8')
for row in expected:shutil.copyfile(stage/Path(row['path']).name,root/row['path'])
for name,target in [('NivoriaLandscape.RegionalRoofs.cs','Runtime'),('NivoriaRoofJourney.cs','Tests/PlayMode'),('NivoriaRoofIdentityBuild.cs','Editor')]:shutil.copyfile(stage/name,root/'Assets/Game/Scripts/Phase10'/target/name)
print('Roof geometry applied with verified scoped backup.')
