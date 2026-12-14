const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto');
const root=path.resolve(__dirname,'../..'),doc='Docs/Phase9/FirstLamentRoute_20261130_01';const[edit,play,route]=process.argv.slice(2);
if(!edit||!play||!route)throw Error('Executed final edit, regression and refined route identifiers required');
const reports=[edit,play,route].map(id=>JSON.parse(fs.readFileSync(path.join(root,doc,'Processes',id,'NativeResult.json'))));
if(reports.some(r=>!r.success||!r.fresh||r.nativeExitCode!==0||+r.result.failed!==0||+r.result.skipped!==0))throw Error('Current complete passing results required');
const xml=fs.readFileSync(path.join(root,doc,'Processes',play,'results.xml'),'utf8');for(const name of ['DungeonExteriorSectorJourney','FirstLamentExteriorJourney','FirstLamentEntranceJourney','RegionalEntranceJourney'])if(!xml.includes(name))throw Error('Missing executed journey '+name);
if(!xml.includes('RegionalImplementationJourney'))throw Error('Missing eight-encounter regression');if(!fs.readFileSync(path.join(root,doc,'Processes',route,'results.xml'),'utf8').includes('FirstLamentRouteJourney'))throw Error('Missing final guide visibility and restored-input journey');
function walk(p){return fs.readdirSync(path.join(root,p),{withFileTypes:true}).flatMap(e=>e.isDirectory()?walk(p+'/'+e.name):[p+'/'+e.name]);}
const paths=['Assets','Packages','ProjectSettings'].flatMap(walk),transientTestScenes=paths.filter(p=>p.startsWith('Assets/InitTestScene'));
// Unity may retain test-runner scenes after a successful cold test run. They are evidence,
// not campaign content; verify that no such scene is enabled for shipping, and retain them.
if(fs.readFileSync(path.join(root,'ProjectSettings/EditorBuildSettings.asset'),'utf8').includes('InitTestScene'))throw Error('A temporary test scene is present in build settings');
const sources=paths.filter(p=>!transientTestScenes.includes(p)).map(p=>({path:p,sha256:require('../EnvironmentPolish/Hash.cjs')(path.join(root,p))}));
const output={passed:true,utc:new Date().toISOString(),edit,play,transientTestScenesExcluded:transientTestScenes,executedCounts:reports.map(r=>({id:r.id,passed:+r.result.passed,failed:+r.result.failed})),sources};fs.writeFileSync(path.join(root,doc,'BuildGate.json'),JSON.stringify(output,null,2),{flag:'wx'});console.log(JSON.stringify({passed:true,files:sources.length,edit,play,transientTestScenesExcluded:transientTestScenes.length}));
