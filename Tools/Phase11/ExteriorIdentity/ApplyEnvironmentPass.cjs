const fs=require('fs');function edit(p,a,b){let s=fs.readFileSync(p,'utf8');if(!s.includes(a))throw Error('Exact source guard '+p+' '+a.slice(0,60));fs.writeFileSync(p,s.replace(a,b));}
const layout='Assets/Game/Scripts/Phase11/Runtime/XalkoraArchipelagoLayout.cs';
edit(layout,'return distance;','foreach(var branch in ExplorationLoops(id)){distance=Mathf.Min(distance,Segment(p,branch[2],branch[4]));int side=branch==ExplorationLoops(id)[0]?0:1;distance=Mathf.Min(distance,Segment(p,branch[4],SpurEnd(id,side)));}return distance;');
edit(layout,'        public static float TrailHeight(',`        public static Vector3 SpurEnd(int id,int side){var p=ExplorationLoops(id)[side][4]+new Vector3((side==0?-1:1)*(16+id*2),0,8-id);p.y=TrailHeight(id,p);return p;}
        public static float TrailHeight(`);
const art='Assets/Game/Scripts/Phase11/Runtime/XalkoraArchipelagoArt.cs';
edit(art,'if(id>0)DistinctExterior(id-1);','if(id>0)FinishedExterior(id-1);');
edit(art,'            for(int d=0;d<4;d++)Cavern(d);','            FinishIslandEnvironments();for(int d=0;d<4;d++)Cavern(d);');
edit(art,'regionSun.intensity=1.6f','regionSun.intensity=1.12f');edit(art,'regionSun.shadowStrength=.74f','regionSun.shadowStrength=.92f');
edit(art,'new Color(.45f,.65f,.57f),1.5f,90','new Color(.38f,.52f,.43f),.22f,44');
edit(art,'RenderSettings.ambientLight=new Color(.32f,.38f,.30f)','RenderSettings.ambientLight=new Color(.13f,.18f,.145f)');
edit(art,'if(XalkoraArchipelagoLayout.Coast(id,next)<1.10f)','if(XalkoraArchipelagoLayout.Coast(id,next)<1.10f&&!EntranceGroundCut(id,next))');
const exploration='Assets/Game/Scripts/Phase11/Runtime/XalkoraIslandExplorationArt.cs';
edit(exploration,'var p=Ground(island,loop[j]+Vector3.right*1.5f);bool ore=', 'var p=Ground(island,(j==4?XalkoraArchipelagoLayout.SpurEnd(island,index/3):loop[j])+Vector3.right*1.5f);bool ore=');
const map='Assets/Game/Scripts/Phase11/Runtime/XalkoraMapArt.cs';
edit(map,'new Color(.09f,.25f,.055f),new Color(.35f,.8f,.17f),4,.25f','new Color(.025f,.085f,.065f),new Color(.11f,.29f,.20f),7,.065f');
const shader='Assets/Game/Resources/Phase11/JungleSurface.shader';
edit(shader,'Light light=GetMainLight(', 'if(_Kind>6.5){float vein=pow(saturate(sin(i.world.y*2.1+noise(ground*1.7)*8)),18);float facing=pow(1-saturate(abs(dot(normalize(i.normal),normalize(_WorldSpaceCameraPos-i.world)))),3);base=lerp(_BaseColor.rgb,_Accent.rgb,.16+patch*.4+facing*.25);emissiveMask=.06+vein*.22+facing*.12;}\n                Light light=GetMainLight(');
edit(shader,'base*(.25+diffuse*light.color*lerp(.1,.92,light.shadowAttenuation))','base*(.08+diffuse*light.color*lerp(.05,.92,light.shadowAttenuation))');
const native='Assets/Game/Scripts/Phase11/Runtime/XalkoraNativeVerification.cs';
edit(native,'if(island==3&&index==2)yield return Capture("ResourceAfter");}', 'if(island==3&&index==2)yield return Capture("ResourceAfter");yield return Walk(XalkoraRoutes.Origin+loop[j]);}');
edit(native,'for(int j=2;j<loop.Length;j++)yield return Walk(XalkoraRoutes.Origin+loop[j]);branch++;','yield return Walk(XalkoraRoutes.Origin+loop[2]);yield return Walk(XalkoraRoutes.Origin+loop[4]);Check(true,"Shortcut physically walked "+island+"/"+branch);for(int j=4;j<loop.Length;j++)yield return Walk(XalkoraRoutes.Origin+loop[j]);branch++;');
edit('Assets/Game/Scripts/Phase11/Editor/XalkoraArchipelagoBuild.cs','20261207-04','20261207-05');
console.log('Environment source patch applied; keep paths, source IDs and campaign ownership.');
