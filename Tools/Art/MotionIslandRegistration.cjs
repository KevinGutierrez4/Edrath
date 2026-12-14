// Locomotion registration only: discard tiny disconnected sampling residues far from the body.
// Preserve nearby toe/cloth pixels and every connected body/head pixel.
function removeDistantMotionIslands(image){
 const {w,h,rgba}=image,seen=new Uint8Array(w*h),components=[];
 for(let start=0;start<w*h;start++)if(rgba[start*4+3]&&!seen[start]){
  const pixels=[start];seen[start]=1;let l=w,r=-1,t=h,b=-1;
  for(let n=0;n<pixels.length;n++){const i=pixels[n],x=i%w,y=Math.floor(i/w);l=Math.min(l,x);r=Math.max(r,x);t=Math.min(t,y);b=Math.max(b,y);
   for(let yy=Math.max(0,y-1);yy<=Math.min(h-1,y+1);yy++)for(let xx=Math.max(0,x-1);xx<=Math.min(w-1,x+1);xx++){const k=yy*w+xx;if(!seen[k]&&rgba[k*4+3]){seen[k]=1;pixels.push(k);}}}
  components.push({pixels,l,r,t,b});
 }
 components.sort((a,b)=>b.pixels.length-a.pixels.length);const body=components[0],removed=[];
 if(!body||body.pixels.length<1000)return removed;
 for(const part of components.slice(1)){
  const gapX=Math.max(0,body.l-part.r-1,part.l-body.r-1),gapY=Math.max(0,body.t-part.b-1,part.t-body.b-1);
  if(part.pixels.length<=8&&Math.max(gapX,gapY)>=16){for(const i of part.pixels)rgba.fill(0,i*4,i*4+4);removed.push({pixels:part.pixels.length,bounds:[part.l,part.t,part.r-part.l+1,part.b-part.t+1],gap:[gapX,gapY]});}
 }
 return removed;
}
module.exports={removeDistantMotionIslands};
