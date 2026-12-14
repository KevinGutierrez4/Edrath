from pathlib import Path
import hashlib,json

root=Path('C:/Users/Kevin/EDRARH')
doc=root/'Docs/Phase10/SettlementPolish_20261207'
hashfile=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
gate=json.loads((doc/'BuildGate.json').read_text(encoding='utf-8'))
changed=[r['path'] for r in gate['sources'] if not (root/r['path']).is_file() or hashfile(root/r['path'])!=r['sha256']]
audit={'wholeTestedSourceSetMatches':not changed,'changedSources':changed,'nivoriaSourcesMatch':not any('/Phase10/' in s or '/Nivoria/' in s for s in changed)}
(doc/'PostBuildSourceAudit.json').write_text(json.dumps(audit,indent=2),encoding='utf-8')
paths=['Assets/Game/Scripts/Phase10/Runtime/NivoriaLandscape.Settlement.cs','Assets/Game/Scripts/Phase10/Runtime/NivoriaSettlement.cs','Assets/Game/Scripts/Phase10/Runtime/NivoriaLandscape.SettlementPolish.cs','Assets/Game/Scripts/Phase10/Runtime/NivoriaSettlementDressing.cs','Assets/Game/Scripts/Phase10/Tests/PlayMode/NivoriaSettlementJourney.cs','Assets/Game/Scripts/Phase10/Editor/NivoriaSettlementPolishAuthor.cs','Assets/Game/Scripts/Phase10/Editor/NivoriaSettlementPolishBuild.cs','Assets/Game/Resources/Nivoria/SettlementPolish/Ground.shader','Assets/Game/Resources/Nivoria/SettlementPolish/Dressing.asset','Tools/Verification/RunNivoriaSettlementPolish.cjs','Tools/Verification/RunNivoriaSettlementPolishNative.cjs','Tools/Verification/SettlementPolishGallery.py','Tools/Verification/SettlementPolishDelivery.py','Docs/DevelopmentRoadmap/CurrentTaskState.json','Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md','ArtDirection/assets.jsonl']
paths+=[p+'.meta' for p in list(paths) if p.startswith('Assets/') and (root/(p+'.meta')).is_file()]
manifest={'files':[{'path':p,'sha256':hashfile(root/p),'bytes':(root/p).stat().st_size} for p in paths],'backup':'.phase-backups/NivoriaSettlementPolish_20261207_01','build':'Builds/Windows/edrath-f10-settlement-cumulative-20261207-02/Edrath.exe'}
(doc/'ChangeManifest.json').write_text(json.dumps(manifest,indent=2),encoding='utf-8')
print(json.dumps(audit))
