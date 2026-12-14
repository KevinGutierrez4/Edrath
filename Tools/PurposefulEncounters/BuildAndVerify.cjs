const path=require('node:path'),{spawn}=require('node:child_process');
const build='edrath-f9-cumulative-20261201-01',native='encounters-native-01';
const play='encounters-purpose-final-01,encounters-route-final-01,encounters-entrances-final-02,encounters-campaign-final-01';
async function run(script,args=[]){return new Promise((resolve,reject)=>{const child=spawn(process.execPath,[path.join(__dirname,script),...args],{cwd:path.resolve(__dirname,'../..'),windowsHide:true,stdio:'inherit'});child.on('error',reject);child.on('exit',code=>code===0?resolve():reject(Error(script+' failed: '+code)));});}
(async()=>{await run('VerifyScope.cjs');await run('Gate.cjs',['encounters-edit-final-01',play]);await run('Run.cjs',['build',build]);await run('RunPlayer.cjs',[build,native]);})().catch(error=>{console.error(error.message);process.exitCode=2;});
