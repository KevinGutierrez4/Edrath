import pathlib,json,copy,subprocess,sys
r=pathlib.Path(__file__).resolve().parents[2];e=r/'Docs/Phase7/Evidence/20261116-01';latest={}
for line in (r/'ArtDirection/assets.jsonl').read_text(encoding='utf-8').splitlines():
    item=json.loads(line);latest[item['id']]=item
rock=copy.deepcopy(latest['phase7/moss-rocks/v001'])
for key in ['schema','rev','ts']:rock.pop(key,None)
for f in rock['files']:
    for key in ['sha256','bytes']:f.pop(key,None)
rock['status']='candidate';rock['inputs']=['Docs/Phase7/Evidence/20261116-01/RockColorCorrection.json','Docs/Phase7/Evidence/20261116-01/native-f7-20261116-01/07-moss-rocks-world.png'];rock['note']='Native review showed pale rocks: authored sRGB vertex colors were being used as linear shader inputs. Convert those colors to linear; geometry, material, proxies and gameplay unchanged. Original meshes retained in NativeReviewBefore backup. Human approval pending.'
diagnostic=dict(id='phase7/alpha-overlap-diagnostic/v001',kind='other',source='authored',status='candidate',files=[dict(path='Assets/Game/Resources/VeldrathOverlap.shader',role='shipped')],inputs=['Assets/Game/Scripts/Phase7/Runtime/VeldrathFoliage.shader','Docs/Phase7/Evidence/20261116-01/native-f7-20261116-01/performance.json'],tool=dict(skill='unity-profiling',script='Assets/Game/Scripts/Phase7/Runtime/VeldrathPerformance.cs'),note='Opt-in native calibration shader, not production art. Counts projected opaque alpha layers without depth. Real 0/1/2 controls passed; no hardware GPU timing or discarded-texel cost claim.')
for item in [rock,diagnostic]:
    p=e/('RegistryNative-'+item['id'].replace('/','-')+'.json');assert not p.exists();p.write_text(json.dumps(item,indent=2),encoding='utf-8');result=subprocess.run([sys.executable,'C:/Users/Kevin/.agents/skills/art-asset-registry/scripts/registry.py','record','--root',str(r),'--json',str(p)],capture_output=True,text=True);(e/(p.stem+'-result.txt')).write_text(result.stdout+result.stderr,encoding='utf-8');print(item['id'],result.returncode,flush=True);assert result.returncode==0,result.stdout+result.stderr
