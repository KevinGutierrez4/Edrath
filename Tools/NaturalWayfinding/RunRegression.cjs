const path=require('node:path'),{spawn}=require('node:child_process');
const groups=[
 ['edit','wayfinding-regression-edit-01','NaturalWayfindingTests;PurposefulEncounterTests;FirstLamentRouteTests;EnvironmentPolishTests;WorldPolishContracts;NaturalFinishTests;SectorGroundTests;LandscapeFinishTests;DungeonExteriorSectorTests;FirstLamentExteriorTests;FirstLamentEntranceTests;RegionalImplementationContracts;RegionalRoad;RegionalForestContracts'],
 ['play','wayfinding-encounters-01','PurposefulEncounterJourney'],
 ['play','wayfinding-route-01','FirstLamentRouteJourney;FirstLamentExteriorJourney'],
 ['play','wayfinding-entrances-01','DungeonExteriorSectorJourney;FirstLamentEntranceJourney;RegionalEntranceJourney'],
 ['play','wayfinding-campaign-01','RegionalImplementationJourney']
];
async function run(args){await new Promise((resolve,reject)=>{const p=spawn(process.execPath,[path.join(__dirname,'Run.cjs'),...args],{cwd:path.resolve(__dirname,'../..'),windowsHide:true,stdio:'inherit'});p.on('error',reject);p.on('exit',code=>code===0?resolve():reject(Error(args[1]+' failed: '+code)));});}
(async()=>{for(const args of groups)await run(args);})().catch(e=>{console.error(e.message);process.exitCode=2;});
