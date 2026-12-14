const fs=require('node:fs'),path=require('node:path');
module.exports=function(root,doc){
 const json=p=>JSON.parse(fs.readFileSync(path.join(root,p),'utf8').replace(/^\uFEFF/,''));
 const edit=json(doc+'/Runs/cinematic-exterior-integration-edit-05/Result.json'),run=json(doc+'/Runs/cinematic-exterior-integration-play-03/Result.json'),bank=json(doc+'/Runs/cinematic-exterior-integration-banks-02/Result.json');
 if(!edit.fresh||!edit.success||+edit.counts.passed!==15||!run.fresh||+run.counts.passed!==4||+run.counts.failed!==1||!bank.fresh||!bank.success||+bank.counts.passed!==1)throw Error('Explicit final QA receipts missing');
 const xml=fs.readFileSync(path.join(root,doc,'Runs/cinematic-exterior-integration-play-03/results.xml'),'utf8');
 const expected=['FourAuthoredApproachesRemainWalkableWithBillboardTreesAndPersistentEntrances','CatacombStairCentreApproachClimbsAndEnters','FourEntrancesUseRealEAndPreserveRestInventoryAndReturn','NewCampaignCannotSkipThreeDungeonsThroughEitherSanctuaryEntrance'];
 for(const name of expected)if(!new RegExp('<test-case\\b[^>]*name="'+name+'"[^>]*result="Passed"').test(xml))throw Error('Named functional proof missing '+name);
 const bankXml=fs.readFileSync(path.join(root,doc,'Runs/cinematic-exterior-integration-banks-02/results.xml'),'utf8');
 if(!/<test-case\b[^>]*name="ThreeExposedBanksAndFourFinishTogglesRetainGroundingAndPresentation"[^>]*result="Passed"/.test(bankXml))throw Error('Named corrected bank/toggle test missing');
 return {edit:{id:edit.id,passed:15},play:{sourceRun:run.id,sourceRunPassed:4,sourceRunFailed:1,additionalBankRun:{id:bank.id,passed:1},distinctVerified:5,scope:'Four named route/travel tests passed in source run; the replacement bank test walks exposed D1-D3 shoulders and checks finish toggles at all four sites; D4 foundation traversal is not claimed. Final shader blend requires separate release-player verification. Failed source run retained as failed.'}};
};
