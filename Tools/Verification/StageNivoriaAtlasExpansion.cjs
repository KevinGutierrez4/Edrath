const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto');
const root='C:/Users/Kevin/EDRARH',work=path.join(root,'.phase-work/NivoriaAtlasExpansion_20261207'),backup=path.join(root,'.phase-backups/NivoriaAtlasExpansion_20261207_01'),rows=[];
if(fs.existsSync(path.join(work,'PatchManifest.json')))throw Error('Preserve previous staging');
fs.mkdirSync(backup,{recursive:true});
const hash=b=>crypto.createHash('sha256').update(b).digest('hex');
function write(rel,content,original){const destination=path.join(work,'Files',rel);fs.mkdirSync(path.dirname(destination),{recursive:true});fs.writeFileSync(destination,content);if(original){const b=path.join(backup,rel);fs.mkdirSync(path.dirname(b),{recursive:true});fs.writeFileSync(b,original);}rows.push({path:rel,before:original?hash(original):null,after:hash(Buffer.from(content)),bytes:Buffer.byteLength(content)});}
function edit(rel,fn){const bytes=fs.readFileSync(path.join(root,rel));const original=bytes.toString('utf8').replace(/\r\n/g,'\n');const next=fn(original);if(next===original)throw Error('No change: '+rel);write(rel,next,bytes);}
function replace(s,a,b){if(s.split(a).length!==2)throw Error('Expected one occurrence: '+a.slice(0,95));return s.replace(a,b);}
function method(s,signature,body){const start=s.indexOf(signature);if(start<0)throw Error('Method missing '+signature);const brace=s.indexOf('{',start);let depth=1,end=brace+1;while(depth&&end<s.length){if(s[end]==='{')depth++;if(s[end]==='}')depth--;end++;}if(depth)throw Error('Unbalanced method');return s.slice(0,start)+body+s.slice(end);}
const rt='Assets/Game/Scripts/Phase10/Runtime/';
for(const [source,destination] of [['NivoriaAtlasLayout.cs','Assets/Game/Scripts/Runtime/Exploration/NivoriaAtlasLayout.cs'],['RegionalAtlasLocation.cs','Assets/Game/Scripts/Runtime/Exploration/RegionalAtlasLocation.cs'],['NivoriaLandscape.Atlas.cs',rt+'NivoriaLandscape.Atlas.cs'],['NivoriaAtlasBinding.cs',rt+'NivoriaAtlasBinding.cs']]){if(fs.existsSync(path.join(root,destination)))throw Error('New source already exists');write(destination,fs.readFileSync(path.join(work,'Staged',source),'utf8'));}
edit(rt+'NivoriaLandscape.cs',s=>{
 s=method(s,'public static float Height(float x,float z)',`public static float Height(float x,float z)=>Edrath.Exploration.NivoriaAtlasLayout.Height(new Vector3(x,0,z)+authoringHeightOffset);`);
 s=method(s,'public void Terrain()',`public void Terrain()=>AtlasTerrain();`);
 s=method(s,'public void Landmarks()',`public void Landmarks()=>AtlasLandmarks();`);
 return replace(s,'new Bounds(transform.position+new Vector3(320,20,60),new Vector3(780,100,460))','AtlasNavigationBounds()');
});
edit(rt+'NivoriaFinishRules.cs',s=>replace(s,'HalfWidth=64,MinZ=-16,MaxZ=264','HalfWidth=Edrath.Exploration.NivoriaAtlasLayout.HalfWidth,MinZ=Edrath.Exploration.NivoriaAtlasLayout.MinZ,MaxZ=Edrath.Exploration.NivoriaAtlasLayout.MaxZ'));
edit(rt+'NivoriaFrontier.cs',s=>{
 s=replace(s,'public Vector3 Shelter=>Origin+new Vector3(0,.05f,32);','public Vector3 Shelter=>Origin+NivoriaAtlasLayout.Town+Vector3.up*.05f;');
 s=replace(s,'public Vector3 Arrival=>Origin+Vector3.up*.05f;','public Vector3 Arrival=>Origin+NivoriaAtlasLayout.Arrival;');
 s=replace(s,'public static Vector3 RouteMarker(int i)=>Origin+new Vector3(i%2==0?-25:25,.05f,70+(i/2)*75);','public static Vector3 RouteMarker(int i)=>Origin+NivoriaAtlasLayout.Dungeon(i);');
 return replace(s,'Time.deltaTime,!AtShelter,active,ExposureRate','Time.deltaTime,!(AtShelter||RoadWarmth),active,ExposureRate');
});
edit(rt+'NivoriaExpansion.cs',s=>{
 s=replace(s,'public static Vector3 WolfDen=>Origin+new Vector3(4,0,56);','public static Vector3 WolfDen=>Origin+NivoriaAtlasLayout.FromUV(new Vector2(.5f,.245f),.05f);');
 s=replace(s,'transform.position.z>115?1.6f:1','NivoriaAtlasLayout.ToUV(transform.position-Origin).y>.55f?1.6f:1');
 s=replace(s,'transform.position.z>115?"GLACIAR INTERIOR":"COSTA DE NIVORIA"','NivoriaAtlasLayout.Zone(transform.position-Origin)');
 s=replace(s,'string cold=AtShelter?','string cold=AtShelter||RoadWarmth?');
 s=replace(s,'"Rutas señaladas · refugio central"','"Rutas del atlas · refugios y braseros señalados"');
 s=method(s,'void BuildExpansion()',`void BuildExpansion()
        {
            sector=new GameObject("Nivoria_AtlasAlignedLandscape_v003");SceneManager.MoveGameObjectToScene(sector,gameObject.scene);sector.transform.position=Origin;
            landscape=sector.AddComponent<NivoriaLandscape>();landscape.Initialise();landscape.Terrain();
            landscape.PlaceAtlasAssembly("NivoriaMainTown",NivoriaAtlasLayout.LegacyTown,NivoriaAtlasLayout.Town,()=>{
                landscape.Shelter(NivoriaAtlasLayout.LegacyTown);landscape.Settlement();
                Sign("REFUGIO · E para guardar",new Vector3(0,2.7f,32));
                landscape.Box("ShelterSupplies",new Vector3(-3,.5f,32),new Vector3(1.4f,1,1),landscape.Wood);
            });
            landscape.Landmarks();Sign("VELDRATH · E para volver",NivoriaAtlasLayout.Arrival+Vector3.up*2.4f);
            var sites=DungeonSites();for(int i=0;i<4;i++){var p=RouteMarker(i)-Origin;landscape.Signpost(p+Vector3.right*3+Vector3.back*3);Sign(sites[i].name,p+Vector3.up*3);}
            Sign("Huellas en la nieve · deja espacio para esquivar",WolfDen-Origin+Vector3.up*2.4f);
            BuildGallery();BuildRegionalContent();BuildPermafrostAscent();BuildFinishContent();landscape.RefugeDressing();landscape.Bake();landscape.Consolidate();
            settlement=sector.AddComponent<NivoriaSettlement>();settlement.Configure(this,World);gallery.SetActive(false);
            weather=sector.AddComponent<NivoriaWeather>();weather.Configure(transform,Shelter+new Vector3(3,.7f,0));SynchronizeExpansion();
        }`);
 return replace(s,'weather.Tick(active,InGallery||state.dungeon>0,AtShelter,Exposure);','weather.Tick(active,InGallery||state.dungeon>0,AtShelter||RoadWarmth,Exposure);');
});
edit(rt+'NivoriaLandscape.EntranceArt.cs',s=>{
 for(const [i,name,action] of [[0,'NaufragosFrozenShipEntrance','ShipEntrance'],[1,'QuietSkyObservatoryEntrance','ObservatoryEntrance'],[2,'PermafrostExpeditionThreshold','ExpeditionThreshold'],[3,'AncientBearerCryptEntrance','CryptEntrance']])s=s.replace(new RegExp('EntranceAssembly\\("'+name+'",new Vector3\\([^;]+;'),'EntranceAssembly("'+name+'",Edrath.Exploration.NivoriaAtlasLayout.Entrance('+i+'),Edrath.Exploration.NivoriaAtlasLayout.EntranceYaw('+i+'),'+action+');');
 return s;
});
edit(rt+'NivoriaLandscape.Finish.cs',s=>method(s,'public void FinishExterior()',`public void FinishExterior()=>AtlasFinishExterior();`));
edit(rt+'NivoriaFinishContent.cs',s=>{
 s=replace(s,'public static Vector3 SecondaryHearth(int checkpoint)=>Origin+(checkpoint==2?new Vector3(7,.05f,112):new Vector3(0,.05f,228));','public static Vector3 SecondaryHearth(int checkpoint)=>Origin+Edrath.Exploration.NivoriaAtlasLayout.Hearth(checkpoint);');
 const start=s.indexOf('public static Vector3 FamilyPoint('),end=s.indexOf('\n',start);
 return s.slice(0,start)+'public static Vector3 FamilyPoint(int kind)=>kind==1?GalleryOrigin+new Vector3(11,.05f,35):Origin+Edrath.Exploration.NivoriaAtlasLayout.FromUV(new[]{new Vector2(.70f,.45f),Vector2.zero,new Vector2(.28f,.68f),new Vector2(.70f,.75f),new Vector2(.45f,.62f)}[kind],.05f);'+s.slice(end);
});
edit(rt+'NivoriaRegionalContent.cs',s=>{
 s=replace(s,'public static Vector3 NpcPoint(int index)=>Origin+(index==0?new Vector3(-4,.05f,27):new Vector3(18,.05f,65));','public static Vector3 NpcPoint(int index)=>Origin+(index==0?Edrath.Exploration.NivoriaAtlasLayout.Town+new Vector3(-4,.05f,-5):Edrath.Exploration.NivoriaAtlasLayout.Dungeon(1)+new Vector3(8,0,-18));');
 return method(s,'public static Vector3 NotesPoint(int index)',`public static Vector3 NotesPoint(int index){var p=Edrath.Exploration.NivoriaAtlasLayout.FromUV(new[]{new Vector2(.38f,.25f),new Vector2(.28f,.72f),new Vector2(.80f,.71f)}[index]);p.y=NivoriaLandscape.Height(p.x,p.z)+.05f;return Origin+p;}`);
});
edit(rt+'NivoriaSettlement.cs',s=>{
 s=replace(s,'public static Vector3 ServiceLocal(int i){','public static Vector3 LegacyServiceLocal(int i){');
 s=replace(s,'public static bool Warm(Vector3 local)=>Mathf.Abs(local.x)<15&&local.z>22&&local.z<42;','public static Vector3 ServiceLocal(int i){var p=LegacyServiceLocal(i)+Edrath.Exploration.NivoriaAtlasLayout.TownDelta;p.y=NivoriaLandscape.Height(p.x,p.z)+.05f;return p;}\n        public static bool Warm(Vector3 local){local-=Edrath.Exploration.NivoriaAtlasLayout.TownDelta;return Mathf.Abs(local.x)<15&&local.z>22&&local.z<42;}');
 s=replace(s,'fire.transform.localPosition=new Vector3(3,.7f,32);','fire.transform.localPosition=Edrath.Exploration.NivoriaAtlasLayout.Town+new Vector3(3,.7f,0);');
 s=replace(s,'life.Plaza=NivoriaFrontier.Origin+new Vector3(0,0,32);','life.Plaza=NivoriaFrontier.Origin+Edrath.Exploration.NivoriaAtlasLayout.Town;');
 return replace(s,'var p=life.Residents[i].Route[j];p.y=','var p=life.Residents[i].Route[j]+Edrath.Exploration.NivoriaAtlasLayout.TownDelta;p.y=');
});
edit(rt+'NivoriaLandscape.Settlement.cs',s=>replace(s,'var p=NivoriaSettlement.ServiceLocal(i);','var p=NivoriaSettlement.LegacyServiceLocal(i);'));
edit(rt+'NivoriaLandscape.SettlementPolish.cs',s=>{
 const start=s.indexOf('            foreach(int refuge in new[]{2,3})'),end=s.indexOf('            foreach(int side in new[]{-1,1})for(int i=0;i<4;i++)',start);if(start<0||end<0)throw Error('Refuge loop missing');
 const block=s.slice(start,end);s=s.slice(0,start)+s.slice(end);const insert=s.indexOf('        void SettlementProp(');return s.slice(0,insert)+'        public void RefugeDressing()\n        {\n            var dressing=Resources.Load<NivoriaSettlementDressing>("Nivoria/SettlementPolish/Dressing");\n'+block+'        }\n'+s.slice(insert);
});
edit('Assets/Game/Resources/Nivoria/FrozenSurface.shader',s=>{
 s=replace(s,'_PaintBlend("Texture blend",Float)=.72','_PaintBlend("Texture blend",Float)=.72\n        _TerrainTracks("Atlas terrain tracks",Float)=0');
 s=replace(s,'float _AtlasCell;float _PaintBlend;','float _AtlasCell;float _PaintBlend;float _TerrainTracks;');
 s=replace(s,'float3 normalOS:NORMAL;};','float3 normalOS:NORMAL;float4 color:COLOR;};');
 s=replace(s,'half fog:TEXCOORD2;};','half fog:TEXCOORD2;half track:TEXCOORD3;};');
 s=replace(s,'o.fog=ComputeFogFactor(p.positionCS.z);return o;','o.fog=ComputeFogFactor(p.positionCS.z);o.track=i.color.r;return o;');
 const line=s.split('\n').find(l=>l.includes('p.x>1435'));return replace(s,line,'                if(_SurfaceKind<.5&&_TerrainTracks>.5){color*=1-saturate(i.track)*saturate(n.y)*.16;}');
});
edit('Assets/Game/Scripts/Runtime/Exploration/ExplorationSession.cs',s=>{
 const insert=s.indexOf('        // Future real dungeon/quest adapter only.');return s.slice(0,insert)+`        // Only a physically installed region provider calls this; atlas selection never does.
        public bool ObserveConnectedRegion(string regionId,Vector2 uv,float proximity)
        {
            var region=catalogue.Region(regionId);if(region==null||!Available(regionId)||!float.IsFinite(uv.x)||!float.IsFinite(uv.y)||uv.x<0||uv.x>1||uv.y<0||uv.y>1||!float.IsFinite(proximity)||proximity<0||proximity>.08f)return false;
            bool changed=Add(ref state.visitedRegions,regionId);changed|=Add(ref state.exploredCells,catalogue.Cell(regionId,Mathf.Min(7,(int)(uv.x*8)),Mathf.Min(7,(int)(uv.y*8))));
            foreach(var site in region.sites)if(Vector2.Distance(site.uv,uv)<=proximity)changed|=Add(ref state.discoveredSites,site.id);
            if(changed)Changed?.Invoke();return changed;
        }
`+s.slice(insert);
});
// Atlas sources are in their own assembly; the shared provider contract avoids a dependency cycle.
edit('Assets/Game/Scripts/Phase8/Runtime/AtlasSceneBinding.cs',s=>{
 s=replace(s,'public bool HasMapLocation=>HasPhysicalPlayer','public bool HasMapLocation=>RegionalLocation(out _)||HasPhysicalPlayer');
 s=replace(s,'public string PlayerLocationLabel=>InteriorDungeon>=0?','public string PlayerLocationLabel=>RegionalLocation(out var active)?active.Label:InteriorDungeon>=0?');
 s=replace(s,'public Vector2 PlayerUV=>InteriorDungeon>=0','public Vector2 PlayerUV=>RegionalLocation(out var active)?active.UV:InteriorDungeon>=0');
 const insert=s.indexOf('        VeldrathApothecaryDefinition questDefinition;');
 s=s.slice(0,insert)+`        MonoBehaviour[] regionalProviders;
        bool RegionalLocation(out RegionalAtlasLocation location){if(regionalProviders!=null)foreach(var provider in regionalProviders)if(provider!=null&&provider is IRegionalAtlasLocation adapter&&adapter.TryGetAtlasLocation(out location))return true;location=default;return false;}
        public int PlayerRegionIndex=>RegionalLocation(out var location)?AtlasCatalogue.Load().Index(location.RegionId):0;
        bool RegionallyConnected(string id){if(regionalProviders!=null)foreach(var provider in regionalProviders)if(provider!=null&&provider is IRegionalAtlasLocation adapter&&adapter.AtlasSiteConnected(id))return true;return false;}
`+s.slice(insert);
 s=replace(s,'public bool ConnectedDungeon(string id)=>Host!=null','public bool ConnectedDungeon(string id)=>RegionallyConnected(id)||Host!=null');
 s=replace(s,'ground=FindAnyObjectByType<VeldrathGround>();reader=','regionalProviders=Host.Actor.GetComponents<MonoBehaviour>();ground=FindAnyObjectByType<VeldrathGround>();reader=');
 s=replace(s,'if(Host==null||!Host.Ready||!Host.Arena.PlayerVitals.Alive||Host.gameObject.scene.path!=PhaseSevenScenes.Reference)return false;','if(RegionalLocation(out _)||Host==null||!Host.Ready||!Host.Arena.PlayerVitals.Alive||Host.gameObject.scene.path!=PhaseSevenScenes.Reference)return false;');
 s=replace(s,'void LateUpdate(){if(Ready&&HasPhysicalPlayer){','void LateUpdate(){if(Ready&&regionalProviders!=null)foreach(var provider in regionalProviders)if(provider!=null&&provider is IRegionalAtlasLocation adapter)adapter.ObserveAtlas(Session);if(Ready&&HasPhysicalPlayer){');
 return s;
});
edit('Assets/Game/Scripts/Phase8/Runtime/AtlasPanel.cs',s=>{
 s=replace(s,'ShowRegion(0);var p=AtlasRelief.Point(catalogue.regions[0],0,Binding.PlayerUV);','int region=Binding.PlayerRegionIndex;ShowRegion(region);var p=AtlasRelief.Point(catalogue.regions[region],region,Binding.PlayerUV);');
 s=replace(s,'uv=Binding.PlayerUV;visible=Binding.HasMapLocation&&(Rig.RegionIndex<0||Rig.RegionIndex==0);','uv=Binding.PlayerUV;visible=Binding.HasMapLocation&&(Rig.RegionIndex<0||Rig.RegionIndex==Binding.PlayerRegionIndex);');
 s=replace(s,'var p=Rig.Project(m.region,uv);','var p=Rig.Project(player?Binding.PlayerRegionIndex:m.region,uv);');
 s=replace(s,'"Sin completar.\\nConsulta el acceso físico en Veldrath. Las regiones posteriores todavía no tienen entrada física."','(Binding.ConnectedDungeon(site.id)?"Sin completar.\\nAcceso físico conectado a la campaña.":"Sin completar.\\nUbicación cartográfica; conexión física todavía sin confirmar.")');
 return s;
});
edit('Assets/Game/Scripts/Phase8/Runtime/AtlasRelief.cs',s=>{
 const old='foreach(var site in r.sites){if(site.kind!=AtlasSiteKind.Dungeon&&site.kind!=AtlasSiteKind.City)continue;var prev=centre;for(int k=1;k<=40;k++){float t=k/40f;var uv=Vector2.Lerp(centre,site.uv,t)+new Vector2(Mathf.Sin(t*Mathf.PI*2)*.012f,Mathf.Sin(t*Mathf.PI)*.018f);Ribbon(r,index,roads,prev,uv,.004f,Hex("a5946a"));prev=uv;}';
 const next='if(index==1)foreach(var route in NivoriaAtlasLayout.RoutesUV)for(int segment=1;segment<route.Length;segment++){var a=route[segment-1];var b=route[segment];int steps=Mathf.Max(4,Mathf.CeilToInt(Vector2.Distance(a,b)*100));for(int k=1;k<=steps;k++)Ribbon(r,index,roads,Vector2.Lerp(a,b,(k-1f)/steps),Vector2.Lerp(a,b,k/(float)steps),.004f,Hex("a5946a"));}\n            foreach(var site in r.sites){if(site.kind!=AtlasSiteKind.Dungeon&&site.kind!=AtlasSiteKind.City)continue;if(index!=1){var prev=centre;for(int k=1;k<=40;k++){float t=k/40f;var uv=Vector2.Lerp(centre,site.uv,t)+new Vector2(Mathf.Sin(t*Mathf.PI*2)*.012f,Mathf.Sin(t*Mathf.PI)*.018f);Ribbon(r,index,roads,prev,uv,.004f,Hex("a5946a"));prev=uv;}}';
 return replace(s,old,next);
});
fs.writeFileSync(path.join(work,'PatchManifest.json'),JSON.stringify({rows,backup:'.phase-backups/NivoriaAtlasExpansion_20261207_01',scope:'Nivoria expansion aligned to approved atlas; original WorldAtlasG2/GDD unchanged'},null,2));
fs.writeFileSync(path.join(backup,'Manifest.json'),JSON.stringify({rows:rows.filter(r=>r.before)},null,2));
console.log(JSON.stringify({staged:rows.length,backup:backup,assetsNotYetModified:true}));
