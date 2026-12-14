const path=require('node:path'),{spawn}=require('node:child_process');
const groups=[
 ['continuity-signs-final-02','RouteSignJourney'],
 ['continuity-wayfinding-02','NaturalWayfindingJourney;FirstLamentRouteJourney;FirstLamentExteriorJourney'],
 ['continuity-encounters-01','PurposefulEncounterJourney'],
 ['continuity-entrances-01','DungeonExteriorSectorJourney;FirstLamentEntranceJourney;RegionalEntranceJourney'],
 ['continuity-campaign-01','RegionalImplementationJourney'],
 ['continuity-apothecary-01','RegionalApothecaryJourney']
];
async function run(id,filter){await new Promise((resolve,reject)=>{const p=spawn(process.execPath,[path.join(__dirname,'Run.cjs'),'play',id,filter],{cwd:path.resolve(__dirname,'../..'),windowsHide:true,stdio:'inherit'});p.on('error',reject);p.on('exit',code=>code===0?resolve():reject(Error(id+' failed: '+code)));});}
(async()=>{for(const [id,filter] of groups)await run(id,filter);})().catch(e=>{console.error(e.message);process.exitCode=2;});
