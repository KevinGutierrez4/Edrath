'use strict';
const fs=require('fs');
const command=process.argv[2],runId=process.argv[3],inbox='Temp/EdrathPhase4Request.json';
if(!['status','recover-canceled-tracker','setup-arena','edit-tests','play-tests','full-edit-tests','full-play-tests','build-windows','capture-arena'].includes(command)||!/^phase4-[a-z0-9-]+$/.test(runId||''))throw Error('Known Phase4 command and unique safe run id required');
if(fs.existsSync(inbox))throw Error('A request is already queued; inspect it rather than overwrite.');
const stage='Temp/'+runId+'.phase4-request.pending';fs.writeFileSync(stage,JSON.stringify({command,runId})+'\n',{flag:'wx'});fs.renameSync(stage,inbox);console.log(JSON.stringify({queued:command,runId,atomic:true}));
