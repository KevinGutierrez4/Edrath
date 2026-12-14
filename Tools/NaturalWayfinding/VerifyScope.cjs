const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict'),hash=require('../EnvironmentPolish/Hash.cjs');
const root=path.resolve(__dirname,'../..'),doc='Docs/Phase9/NaturalWayfinding_20261201_01';
const baseline=JSON.parse(fs.readFileSync(path.join(root,doc,'BaselineSources.json')));
const allowed=new Set(['Assets/Game/Scripts/Phase7/Runtime/VeldrathLandscapeFinish.cs','Assets/Game/Scripts/Phase7/Runtime/FirstLamentExteriorAcceptance.cs']);
const transient=new Set(['Assets/Resources/PerformanceTestRunInfo.json','Assets/Resources/PerformanceTestRunInfo.json.meta','Assets/Resources/PerformanceTestRunSettings.json','Assets/Resources/PerformanceTestRunSettings.json.meta']);
const changed=[],temporary=[];
for(const f of baseline.sources){if(!fs.existsSync(path.join(root,f.path))||hash(path.join(root,f.path))!==f.sha256){if(transient.has(f.path))temporary.push(f.path);else changed.push(f.path);}}
assert(changed.every(p=>allowed.has(p)),'Unrelated existing source drift: '+changed.filter(p=>!allowed.has(p)).join(','));
function walk(p){return fs.readdirSync(path.join(root,p),{withFileTypes:true}).flatMap(e=>e.isDirectory()?walk(p+'/'+e.name):[p+'/'+e.name]);}
const known=new Set(baseline.sources.map(f=>f.path));
const expected=['Assets/Game/Scripts/Phase7/Runtime/VeldrathWayfindingPlan.cs','Assets/Game/Scripts/Phase7/Runtime/VeldrathNaturalWayfinding.cs','Assets/Game/Scripts/Phase7/Runtime/NaturalWayfindingAcceptance.cs','Assets/Game/Scripts/Phase7/Tests/EditMode/NaturalWayfindingTests.cs','Assets/Game/Scripts/Phase7/Tests/PlayMode/NaturalWayfindingJourney.cs','Assets/Tools/StudioMapIntegration/Editor/NaturalWayfindingAuthor.cs'].flatMap(p=>[p,p+'.meta']);
const added=['Assets','Packages','ProjectSettings'].flatMap(walk).filter(p=>!known.has(p)&&!transient.has(p)&&!p.startsWith('Assets/InitTestScene'));
assert.deepEqual(added.sort(),expected.sort(),'Unexpected new persistent source files');
const result={passed:true,utc:new Date().toISOString(),baselineFiles:baseline.sources.length,changedExisting:changed,added,generatedPerformanceMetadata:temporary,scope:'Only existing LandscapeFinish integration and opt-in exterior acceptance hook changed; scene, GDD, camera, controller, roads and encounter data preserved. Six new wayfinding code files and their metas.'};
fs.writeFileSync(path.join(root,doc,'SourceScope.json'),JSON.stringify(result,null,2),{flag:'wx'});console.log(JSON.stringify(result));
