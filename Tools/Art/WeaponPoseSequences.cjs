// Reuse the existing back-facing axe raise/strike drawings for rear Rupture.
// Frame slots/times stay fixed; no source sprite, silhouette or palette is edited.
function weaponPoseOrder(weapon,move,direction){
 if(move==='Basic')return[0,0,1,1,1,2,2,0];
 if(move==='Strong')return[(weapon==='Staff'||weapon==='Bow')?3:0,3,4,4,5,5,0,0];
 if(move==='Special'&&weapon==='Axe'&&direction>=3&&direction<=5)return[0,3,4,4,4,2,2,0];
 if(move==='Special')return[0,6,7,7,7,2,2,0];
 throw Error('Unknown weapon pose sequence '+move);
}
module.exports={weaponPoseOrder};
