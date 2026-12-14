from pathlib import Path
root=Path('C:/Users/Kevin/EDRARH')
p=root/'Assets/Game/Scripts/Phase10/Runtime/NivoriaLandscape.DungeonExpeditions.cs';s=p.read_text(encoding='utf8')
s=s.replace('DungeonBatchProp(id*4+room,p+new Vector3(-8,0,7),room==1?8:9);','int propIndex=id==0?(room==0?1:room==1?2:0):id==2?(room==0?9:room==1?10:8):id*4+room;DungeonBatchProp(propIndex,p+new Vector3(-8,0,7),room==1?8:9);if(propIndex==0)Boulder("FrozenWreckCradle",p+new Vector3(-8,.7f,7),new Vector3(8,1.5f,5),Ice,37);')
s=s.replace('go.transform.localRotation=Quaternion.identity;','go.transform.localRotation=Quaternion.Euler(0,index==0?180:0,0);')
s=s.replace('l.intensity=4;l.shadows=LightShadows.None;','l.intensity=4;l.shadows=LightShadows.Soft;l.shadowBias=.03f;l.shadowNormalBias=.15f;')
p.write_text(s,encoding='utf8')
p=root/'Assets/Game/Scripts/Phase10/Runtime/NivoriaExpansion.cs';s=p.read_text(encoding='utf8')
old='if(landscape==null)return;\n            if(galleryPresentation!=null)'
new='''if(landscape==null)return;
            // The existing regional climate owner also selects its interior fog; no URP asset changes.
            bool interior=InGallery||state.dungeon>0&&!InPermafrostAscent;
            RenderSettings.fogDensity=interior?.004f:.009f;
            RenderSettings.fogColor=interior?(state.dungeon==3?new Color(.12f,.14f,.22f):state.dungeon==2?new Color(.16f,.28f,.34f):new Color(.16f,.22f,.27f)):new Color(.53f,.66f,.75f);
            if(galleryPresentation!=null)'''
assert old in s;s=s.replace(old,new);p.write_text(s,encoding='utf8')
print('Thematic prop order, embedded ship support, local soft shadows and interior climate completed.')
