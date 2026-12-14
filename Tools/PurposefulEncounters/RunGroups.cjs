const path=require('node:path'),{spawn}=require('node:child_process');
const groups=[
 ['encounters-entrances-final-02','DungeonExteriorSectorJourney;FirstLamentEntranceJourney;RegionalEntranceJourney'],
 ['encounters-campaign-final-01','RegionalImplementationJourney']
];
async function run(id,filter){return new Promise((resolve,reject)=>{const p=spawn(process.execPath,[path.join(__dirname,'Run.cjs'),'play',id,filter],{cwd:path.resolve(__dirname,'../..'),windowsHide:true,stdio:'inherit'});p.on('error',reject);p.on('exit',code=>code===0?resolve():reject(Error(id+' failed: '+code)));});}
(async()=>{for(const [id,filter] of groups)await run(id,filter);})().catch(e=>{console.error(e.message);process.exitCode=2;});
