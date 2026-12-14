'use strict';
const fs=require('fs');
let code=fs.readFileSync('Tools/Verification/RunAnatomyVerification.cjs','utf8');
code=code.replace('VerificationDriver.json','VerificationDriver02.json').replace("await request('Temp/EdrathBillboardRequest.json','edit-tests','anatomy-full-edit-20261108-01',runs+'anatomy-full-edit-20261108-01.json',144);","await request('Temp/EdrathBillboardRequest.json','modular-ui-tests','anatomy-preview-play-20261108-02',runs+'anatomy-preview-play-20261108-02.json',4);").replaceAll('anatomy-full-play-20261108-01','anatomy-full-play-20261108-02');
if(!code.includes("'modular-ui-tests'"))throw Error('Replacement did not match');
fs.writeFileSync('Tools/Verification/RunAnatomyVerification02.cjs',code,{flag:'wx'});
fs.writeFileSync('Temp/EdrathPhase1Request.json',JSON.stringify({command:'refresh',runId:'anatomy-preview-test-refresh-20261108-01'})+'\n',{flag:'wx'});
