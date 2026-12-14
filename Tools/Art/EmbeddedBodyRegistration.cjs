// The weapon-pose normalizer registers the body's feet at x=128, y=20 and preserves
// the measured approved head centre. Use that body axis to constrain material-derived
// torso landmarks: metal and wood on the held weapon share the clothing palette.
function embeddedBodyRegion(source){
 if(!source.embedded)throw Error('Embedded weapon source required.');
 const axis=y=>source.head[0]+(128-source.head[0])*(source.head[1]-y)/(source.head[1]-20);
 const side=source.direction===2||source.direction===6,half=side?12:18;
 const center=axis(source.torso.y+source.torso.h/2),left=Math.max(source.torso.x,Math.floor(center-half)),right=Math.min(source.torso.x+source.torso.w,Math.ceil(center+half));
 if(right-left<8)throw Error('Material region does not intersect body axis: '+source.name);
 const result={torso:{...source.torso,x:left,w:right-left},waist:[Math.round(axis(source.waist[1])),source.waist[1]],neck:[Math.round(axis(source.neck[1])),source.neck[1]]};
 for(const [key,hand]of[['shoulderLeft','left'],['shoulderRight','right']]){
  const y=source[key][1],cx=axis(y),spread=side?4:Math.min(12,Math.round((right-left)*.32));result[key]=[Math.round(cx+(source[hand][0]>=cx?spread:-spread)),y];
 }
 return result;
}
module.exports={embeddedBodyRegion};
