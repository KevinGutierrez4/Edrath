const fs=require('fs'),path=require('path'),vm=require('vm'),assert=require('assert/strict');
const root='ArtDirection/candidates/CharacterLocomotion_v004_MouseReview',target=process.argv[2]||root+'/Preview.html';
const html=fs.readFileSync(target,'utf8'),elements=Object.fromEntries([...html.matchAll(/id="([^"]+)"/g)].map(m=>[m[1],{value:'',src:''}]));
Object.assign(elements.g,{value:'Walk'});Object.assign(elements.v,{value:'FrontRight'});Object.assign(elements.f,{value:'5'});Object.assign(elements.cloth,{value:'1'});
const context=vm.createContext({document:{getElementById:id=>elements[id]},requestAnimationFrame:()=>{}});
for(const m of html.matchAll(/<script>([\s\S]*?)<\/script>/g))vm.runInContext(m[1],context);
let combinations=0,urls=0;const failures=[];
for(const gait of ['Walk','Run'])for(const view of ['Front','FrontLeft','Left','BackLeft','Back','BackRight','Right','FrontRight'])for(let frame=0;frame<8;frame++)for(const cloth of ['0','1']){
 elements.g.value=gait;elements.v.value=view;elements.f.value=String(frame);elements.cloth.value=cloth;elements.cloth.oninput();combinations++;
 for(const id of ['old','next','campaignOld','campaignNew']){urls++;const file=path.resolve(root,elements[id].src);if(!fs.existsSync(file)){failures.push({gait,view,frame,cloth,id,url:elements[id].src});continue;}assert.equal(fs.readFileSync(file).subarray(0,8).toString('hex'),'89504e470d0a1a0a',file);}
}
const result={utc:new Date().toISOString(),target,passed:!failures.length,combinations,urlsChecked:urls,missing:failures.length,examples:failures.slice(0,4),scope:'Executes page JavaScript against DOM stubs; verifies every image path and PNG signature. Not a browser rendering test or Unity regression.'};
if(process.argv[3])fs.writeFileSync(process.argv[3],JSON.stringify(result,null,2)+'\n');console.log(JSON.stringify(result));process.exitCode=result.passed?0:2;
