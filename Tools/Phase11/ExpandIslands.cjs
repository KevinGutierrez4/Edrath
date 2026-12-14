const fs=require('fs');
function edit(p,from,to){let s=fs.readFileSync(p,'utf8');if(!s.includes(from))throw Error('Exact source guard '+p+' '+from.slice(0,70));fs.writeFileSync(p,s.replace(from,to));}
const art='Assets/Game/Scripts/Phase11/Runtime/XalkoraArchipelagoArt.cs';
edit(art,'IslandEcology(id);if(id>0)ExteriorApproach(id-1);','IslandEcology(id);ExplorationDressing(id);if(id>0)DistinctExterior(id-1);');
edit(art,'n<230','n<520');edit(art,'n<850','n<2100');
edit(art,'if(id==4&&Mathf.Abs(p.x-c.x)<46&&p.z-c.z> -15&&p.z-c.z<100)continue;','if(id==4&&Mathf.Abs(p.x-c.x)<55&&p.z-c.z>XalkoraArchipelagoLayout.Radii[4].y*.38f-65&&p.z-c.z<XalkoraArchipelagoLayout.Radii[4].y*.38f+90)continue;');
edit('Assets/Game/Scripts/Phase11/Runtime/XalkoraFrontier.cs','region.AddComponent<XalkoraSettlements>().Initialize(this);','region.AddComponent<XalkoraSettlements>().Initialize(this);region.AddComponent<XalkoraExplorationResources>().Initialize(this);');
edit('Assets/Game/Scripts/Phase11/Runtime/XalkoraRoutes.cs','new Vector3(700,25,200),new Vector3(2200,110,900)','new Vector3(600,35,430),new Vector3(2400,140,1600)');
edit('Assets/Game/Scripts/Phase11/Editor/XalkoraArchipelagoBuild.cs','20261207-03','20261207-04');
edit('Tools/Phase11/VerifyNativeArchipelago.cjs','20261207-03','20261207-04');
edit('Assets/Game/Scripts/Phase11/Runtime/XalkoraNativeVerification.cs','new Vector3(400,440,-380),new Vector3(0,0,220)','new Vector3(800,900,-780),new Vector3(0,0,440)');
edit('Assets/Game/Scripts/Phase11/Runtime/XalkoraNativeVerification.cs','c+new Vector3(80,95,-125)','c+new Vector3(160,180,-245)');
const rules='Assets/Game/Scripts/Phase11/Tests/PlayMode/XalkoraArchipelagoRulesTests.cs';
edit(rules,'z=-120;z<590;z+=10)for(int x=-290;x<340;x+=10','z=-200;z<1100;z+=10)for(int x=-580;x<680;x+=10');
console.log('Expanded five islands, unique exteriors, exploration circuits and shared resource sources.');
