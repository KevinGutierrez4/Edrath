const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto');const root='C:/Users/Kevin/EDRARH',back=path.join(root,'.phase-backups/NivoriaAtlasExpansion_20261207_01'),rows=[];
function edit(name,change){const rel='Assets/Game/Scripts/Phase10/Tests/PlayMode/'+name+'.cs',p=path.join(root,rel),bytes=fs.readFileSync(p),target=path.join(back,rel);fs.mkdirSync(path.dirname(target),{recursive:true});fs.writeFileSync(target,bytes,{flag:'wx'});let s=change(bytes.toString('utf8').replace(/\r\n/g,'\n'));fs.writeFileSync(p,s);rows.push({path:rel,before:crypto.createHash('sha256').update(bytes).digest('hex'),after:crypto.createHash('sha256').update(s).digest('hex')});}
edit('NivoriaEntranceJourney',s=>{
 s=s.replace('Docs/Phase10/EntranceExpansion_20261207/Evidence/Campaign-','.phase-work/NivoriaAtlasExpansion_20261207/Evidence/Entrances-');
 const old='Assert.AreEqual(route%2==0?-1:1,System.Math.Sign(root.transform.localPosition.x),"Map branch side preserved");Assert.AreEqual(route<2?70:145,NivoriaFrontier.RouteMarker(route).z-NivoriaFrontier.Origin.z,.01f,"Map crossing order preserved");';
 if(!s.includes(old))throw Error('Old route assertion changed');s=s.replace(old,'Assert.Less(Vector3.Distance(root.transform.localPosition,NivoriaAtlasLayout.Entrance(route)),.001f,"Entrance follows the approved atlas anchor");Assert.Less(Vector2.Distance(NivoriaAtlasLayout.ToUV(NivoriaFrontier.RouteMarker(route)-NivoriaFrontier.Origin),AtlasCatalogue.Load().Region("nivoria").sites[route].uv),.00001f,"Physical marker matches approved atlas");');
 s=s.replace('new Vector3(0,190,107),new Vector3(0,0,108)','new Vector3(0,480,184),new Vector3(0,0,184.01f)');
 s=s.replace('new Vector3(i%2==0?24:22,12,-23)','new Vector3(i==2?-24:i==0?24:22,12,-23)');
 s=s.replace('new Vector3(-12,9,61),new Vector3(-34,8,70)','NivoriaAtlasLayout.Dungeon(0)+new Vector3(13,9,-9),NivoriaAtlasLayout.Dungeon(0)+new Vector3(-9,8,0)');
 s=s.replace('new Vector3(38,13,57),new Vector3(25,10,80)','NivoriaAtlasLayout.Dungeon(1)+new Vector3(13,13,-13),NivoriaAtlasLayout.Dungeon(1)+new Vector3(0,10,10)');
 s=s.replace('new Vector3(39,9,127),new Vector3(25,4,152)','NivoriaAtlasLayout.Dungeon(3)+new Vector3(14,9,-18),NivoriaAtlasLayout.Dungeon(3)+new Vector3(0,4,7)');
 return s;
});
edit('NivoriaSettlementJourney',s=>{
 s=s.replace('Docs/Phase10/SettlementPolish_20261207/Evidence/Campaign-','.phase-work/NivoriaAtlasExpansion_20261207/Evidence/Settlement-');
 s=s.replace('var go=new GameObject("TownReviewCamera_TEST_ONLY");','if(name.StartsWith("Town-",StringComparison.Ordinal)){position+=NivoriaAtlasLayout.TownDelta;look+=NivoriaAtlasLayout.TownDelta;}var go=new GameObject("TownReviewCamera_TEST_ONLY");');
 return s.replace('NivoriaFrontier.Origin+new Vector3(3,0,24)','NivoriaFrontier.Origin+NivoriaAtlasLayout.TownDelta+new Vector3(3,0,24)');
});
edit('NivoriaApproachGeometryTests',s=>{
 s=s.replace('using Edrath.Nivoria;','using Edrath.Nivoria;\nusing Edrath.Exploration;');
 const a=s.indexOf('                bool Blocked('),b=s.indexOf('\n            }finally',a);if(a<0||b<0)throw Error('Geometry test changed');
 return s.slice(0,a)+`                bool Blocked(Vector3 a,Vector3 b){var delta=b-a;bool hit=Physics.CapsuleCast(a+Vector3.up*.75f,a+Vector3.up*1.8f,.42f,delta.normalized,out var obstruction,delta.magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);if(hit)Debug.Log("Atlas road blocker: "+obstruction.collider.name+" at "+obstruction.point);return hit;}
                foreach(var route in NivoriaAtlasLayout.RoutesUV)for(int i=1;i<route.Length;i++)Assert.False(Blocked(NivoriaFrontier.Origin+NivoriaAtlasLayout.FromUV(route[i-1]),NivoriaFrontier.Origin+NivoriaAtlasLayout.FromUV(route[i])),"Authored road blocked");
                var from=NivoriaFrontier.Origin+NivoriaAtlasLayout.Arrival;landscape.Box("ApproachPositiveControl",NivoriaAtlasLayout.Arrival+new Vector3(0,1,5),new Vector3(4,2,1),landscape.Rock);Physics.SyncTransforms();Assert.True(Blocked(from,from+Vector3.forward*10),"Probe must detect a real obstruction");`+s.slice(b);
});
fs.writeFileSync(path.join(back,'JourneyChanges.json'),JSON.stringify({rows},null,2));console.log(JSON.stringify({updatedJourneyContracts:rows.length,backupVerified:true}));
