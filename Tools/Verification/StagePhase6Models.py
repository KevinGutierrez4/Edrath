import pathlib,json,shutil,uuid
root=pathlib.Path(__file__).resolve().parents[2];e=root/'Docs/Phase6/Evidence/ModelIntegration-20261115-01'
mapping={'Quest':'88ef8156255d3f3462f558c9f7545db0','Plant':'8cc3dfa47ed1c71ed3949f476b535d8e','Mineral':'d65eae8f97c46557c55b93c243e2ee54','Merchant':'d85b9b7ad758e7dc0d53f42d761eb195','Blacksmith':'8d6ec4917a6a851c02712860319a5953','Workbench':'5655f7c62f460ca4cd82315cbe694285'}
for kind,id in mapping.items():
    raw=root/'ArtDirection/raw/3d/Phase6Models'/id;target=root/'Assets/Models/Interactable'/('User'+kind);target.mkdir(parents=True,exist_ok=True)
    for src,dst in [(raw/(id+'.fbx'),target/(kind+'.fbx')),*[(raw/'output.fbm'/('texture_pbr_20250901'+suffix+'.png'),target/(name+'.png')) for suffix,name in [('', 'Albedo'),('_normal','Normal'),('_metallic','Metallic'),('_roughness','Roughness')]]]:
        if dst.exists():raise FileExistsError(dst)
        shutil.copy2(src,dst)
(e/'ModelMapping.json').write_text(json.dumps(mapping,indent=2),encoding='utf-8')
print('Staged six models with exact source PBR maps.')
