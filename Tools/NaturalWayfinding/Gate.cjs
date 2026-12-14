const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict'),hash=require('../EnvironmentPolish/Hash.cjs');
const root=path.resolve(__dirname,'../..'),doc='Docs/Phase9/NaturalWayfinding_20261201_01';
const ids=process.argv.slice(2);assert(ids.length>=2,'Executed fresh EditMode and PlayMode identifiers required');
assert.equal(new Set(ids).size,ids.length);
const runs=ids.map(id=>{assert(/^[\w-]+$/.test(id));return JSON.parse(fs.readFileSync(path.join(root,doc,'Processes',id,'NativeResult.json')));});
for(const r of runs)assert(r.success&&r.fresh&&r.nativeExitCode===0&&+r.result.failed===0&&+r.result.skipped===0);
const xml=ids.map(id=>fs.readFileSync(path.join(root,doc,'Processes',id,'results.xml'),'utf8')).join('\n');
for(const label of ['NaturalWayfindingTests','NaturalWayfindingJourney','PurposefulEncounterTests','PurposefulEncounterJourney','FirstLamentRouteJourney','FirstLamentExteriorJourney','DungeonExteriorSectorJourney','RegionalEntranceJourney','FirstLamentEntranceJourney','RegionalImplementationJourney'])assert(xml.includes(label),'Missing executed regression '+label);
function walk(p){return fs.readdirSync(path.join(root,p),{withFileTypes:true}).flatMap(e=>e.isDirectory()?walk(p+'/'+e.name):[p+'/'+e.name]);}
assert(!fs.readFileSync(path.join(root,'ProjectSettings/EditorBuildSettings.asset'),'utf8').includes('InitTestScene'));
const all=['Assets','Packages','ProjectSettings'].flatMap(walk),excluded=all.filter(p=>p.startsWith('Assets/InitTestScene'));
const sources=all.filter(p=>!excluded.includes(p)).map(p=>({path:p,sha256:hash(path.join(root,p))}));
const gate={passed:true,utc:new Date().toISOString(),executions:ids,executedCounts:runs.map(r=>({id:r.id,passed:+r.result.passed,failed:+r.result.failed})),transientTestScenesExcluded:excluded,sources};
fs.writeFileSync(path.join(root,doc,'BuildGate.json'),JSON.stringify(gate,null,2),{flag:'wx'});
console.log(JSON.stringify({passed:true,files:sources.length,counts:gate.executedCounts}));
