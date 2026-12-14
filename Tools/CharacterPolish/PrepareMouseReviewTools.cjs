const fs=require('fs');
const root='ArtDirection/candidates/CharacterLocomotion_v004_MouseReview';
function create(from,to,edits){let text=fs.readFileSync(from,'utf8');for(const [a,b] of edits)text=text.replaceAll(a,b);fs.writeFileSync(to,text,{flag:'wx'});}
create('Tools/CharacterPolish/RunMotionV3.cjs','Tools/CharacterPolish/RunMouseReview.cjs',[
 ['ArtDirection/candidates/CharacterLocomotion_v003',root],['Edrath.Editor.CharacterLocomotionV3Tasks.','Edrath.Editor.CharacterMouseReviewTasks.'],["['import','rebind','correct','edit','play']","['import','edit','play']"]]);
create('Assets/Tools/StudioMapIntegration/Editor/CharacterLocomotionV3Build.cs','Assets/Tools/StudioMapIntegration/Editor/CharacterMouseReviewBuild.cs',[
 ['CharacterLocomotionV3Build','CharacterMouseReviewBuild'],['BuildLocomotionV3','BuildMouseReview'],['ArtDirection/candidates/CharacterLocomotion_v003',root]]);
create('Tools/CharacterPolish/BuildMotionV3.cjs','Tools/CharacterPolish/BuildMouseReview.cjs',[
 ['ArtDirection/candidates/CharacterLocomotion_v003',root],['CharacterLocomotionV3Build.Batch','CharacterMouseReviewBuild.Batch']]);
create('Tools/CharacterPolish/RunPlayerMotionV3.cjs','Tools/CharacterPolish/RunPlayerMouseReview.cjs',[
 ['ArtDirection/candidates/CharacterLocomotion_v003',root]]);
console.log('Prepared scoped import/test/build/native tools; previous tools preserved.');
