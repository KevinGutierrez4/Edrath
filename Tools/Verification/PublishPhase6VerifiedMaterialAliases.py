"""Publish only the exact _MainTex alias normalized by the tested URP importer."""
import pathlib,re,json,shutil,hashlib
root=pathlib.Path(__file__).resolve().parents[2];lane=root/'.phase-tests/Phase5Mandate-20261114-01';e=root/'Docs/Phase6/Evidence/ModelIntegration-20261115-01';backup=root/'.phase-backups/Phase6ModelIntegration_20261115_01/BeforeMaterialAliasNormalization'
assert not backup.exists();backup.mkdir();rows=[]
for kind in ['Blacksmith','Merchant','Mineral','Plant','Quest','Workbench']:
    rel=pathlib.Path('Assets/Models/Interactable')/('User'+kind)/('User'+kind+'Surface.mat');source=root/rel;tested=lane/rel
    original=source.read_text(encoding='utf-8');normalized=tested.read_text(encoding='utf-8');base=re.search(r'    - _BaseMap:\n(        m_Texture: .*)\n',original).group(1)
    expected=original.replace('    - _MainTex:\n        m_Texture: {fileID: 0}\n','    - _MainTex:\n'+base+'\n')
    assert expected==normalized,'Only the legacy alias may differ: '+kind
    shutil.copy2(source,backup/source.name);before=hashlib.sha256(source.read_bytes()).hexdigest();shutil.copy2(tested,source)
    assert source.read_bytes()==tested.read_bytes();rows.append(dict(path=rel.as_posix(),before=before,after=hashlib.sha256(source.read_bytes()).hexdigest(),difference='_MainTex now aliases the same existing _BaseMap; no PBR/content changes'))
(e/'MaterialAliasNormalization.json').write_text(json.dumps(rows,indent=2),encoding='utf-8');print('Published six verified URP aliases with pre-normalization backup.')
