from pathlib import Path
import json,hashlib,shutil
root=Path('C:/Users/Kevin/EDRARH')
runtime=root/'Assets/Game/Scripts/Phase10/Runtime'
doc=root/'Docs/Phase10/EntrancesImplementation_20261207'
backup=root/'.phase-backups/NivoriaEntrancesImplementation_20261207_01'
rows=json.loads((backup/'Manifest.json').read_text(encoding='utf-8'))['files']
sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
for row in rows:
    if row['path'].startswith('Assets/'):
        assert sha(root/row['path'])==row['sha256'],'Concurrent source change: '+row['path']
def edit(name,fn):
    p=runtime/name;s=p.read_text(encoding='utf-8');changed=fn(s);assert changed!=s,name;p.write_text(changed,encoding='utf-8')
edit('NivoriaLandscape.cs',lambda s:s.replace('            RegionalArchitecture();','            EntranceArt();').replace('new Vector3(320,8,124),new Vector3(780,40,310)','new Vector3(320,20,60),new Vector3(780,100,460)'))
def detail(s):
    a=s.index('            Entrance(NivoriaFrontier.RouteMarker(0)');b=s.index('            // Edge markers',a)
    return s[:a]+s[b:]
edit('NivoriaLandscape.Detail.cs',detail)
edit('NivoriaExpansion.cs',lambda s:s.replace('BuildGallery();BuildRegionalContent();BuildFinishContent();','BuildGallery();BuildRegionalContent();BuildPermafrostAscent();BuildFinishContent();'))
def regional(s):
    s=s.replace('                int id=state.dungeon;var enemy=', '                if(InPermafrostAscent)return "PERMAFROST - ASCENSO DE LA MONTANA\\nCruza el puente y alcanza la grieta de la cima\\nEspectros abatidos: "+CountBits(state.ascentDefeatedMask)+"/3";\n                int id=state.dungeon;var enemy=',1)
    s=s.replace('                int id=state.dungeon;if(Near(RegionalEntry(id)))','                if(InPermafrostAscent)return AscentPrompt;\n                int id=state.dungeon;if(Near(RegionalEntry(id)))',1)
    s=s.replace('state.galleryInside=false;state.dungeon=id;CancelMelt();SynchronizeExpansion();actor.Teleport(RegionalEntry(id),Quaternion.identity);','state.galleryInside=false;state.dungeon=id;state.permafrostAscent=id==2;CancelMelt();SynchronizeExpansion();actor.Teleport(id==2?AscentEntry:RegionalEntry(id),Quaternion.identity);')
    s=s.replace('            int id=state.dungeon,bit=1<<(id-1);','            if(InPermafrostAscent)return InteractAscent();\n            int id=state.dungeon,bit=1<<(id-1);',1)
    s=s.replace('if(Near(RegionalEntry(id))){state.dungeon=0;','if(id==2&&Near(RegionalEntry(id))){state.permafrostAscent=true;SynchronizeExpansion();actor.Teleport(AscentSummit+Vector3.back*2,Quaternion.identity);ClearRegionalTransients();return true;}\n            if(Near(RegionalEntry(id))){state.dungeon=0;',1)
    s=s.replace('            if(regionalRooms[0]==null)return;\n            for(int id=1;', '            if(regionalRooms[0]==null)return;\n            SynchronizeAscent();\n            for(int id=1;',1)
    s=s.replace('bool here=state.dungeon==id;regionalRooms','bool here=state.dungeon==id&&!InPermafrostAscent;regionalRooms',1)
    s=s.replace('            if(regionalRooms[0]==null)return;\n            for(int i=0;', '            if(regionalRooms[0]==null)return;\n            TickAscent(active);\n            for(int i=0;',1)
    s=s.replace('            if(!active)return;\n            if(state.dungeon==2', '            if(!active||InPermafrostAscent)return;\n            if(state.dungeon==2',1)
    s=s.replace('        void ResetAdditionalActors()\n        {','        void ResetAdditionalActors()\n        {\n            ResetAscentActors();',1)
    return s
edit('NivoriaRegionalContent.cs',regional)
edit('NivoriaFrontier.cs',lambda s:s.replace('bool AtShelter=>state.dungeon','bool AtShelter=>InPermafrostAscent?Near(AscentRest,2):state.dungeon').replace('actor.Teleport(state.dungeon>0?RegionalEntry(state.dungeon):','actor.Teleport(InPermafrostAscent?AscentRest:state.dungeon>0?RegionalEntry(state.dungeon):'))
p=root/'Assets/Game/Scripts/Runtime/Exploration/NivoriaState.cs';s=p.read_text(encoding='utf-8').replace('        public int version=1;','        public int version=1;\n        public bool permafrostAscent;\n        public int ascentDefeatedMask;');needle='            if(familyDefeatedMask<0';i=s.index(needle);s=s[:i]+'            if(ascentDefeatedMask<0||ascentDefeatedMask>7||permafrostAscent&&(!inside||dungeon!=2||galleryInside)||!visited&&(permafrostAscent||ascentDefeatedMask!=0))throw new InvalidDataException("Invalid Permafrost ascent state");\n'+s[i:];p.write_text(s,encoding='utf-8')
for name in ['NivoriaLandscape.EntranceArt.cs','NivoriaPermafrostAscent.cs']:
    p=runtime/name;assert not p.exists();shutil.copy2(doc/'Stage'/name,p)
print('Integrated four local entrance models and Permafrost ascent; backups retained')
