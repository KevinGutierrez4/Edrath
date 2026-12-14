const fs=require('fs'),{decode,encode,blank,pixel,put}=require('../Art/BuildPixelMotionAssets.cjs');
const root='ArtDirection/review/CharacterLocomotion_MouseReview_20261203_01',out=blank(1440,2400);
const digits=['111101101101111','010110010010111','111001111100111','111001111001111','101101111001001','111100111001111','111100111101111','111001001001001','111101111101111','111101111001111'];
for(let t=0;t<=33;t++){
 const source=decode(root+'/frame-'+t.toFixed(2).padStart(7,'0')+'.png'),col=t%3,row=Math.floor(t/3),dx=col*480,dy=(11-row)*200;
 for(let y=0;y<196;y++)for(let x=0;x<471;x++){const p=pixel(source,174+x*2,source.h-707+y*2);if(p)put(out,dx+x,dy+y,p);}
 for(const [i,n] of [...String(t)].entries())for(let y=0;y<5;y++)for(let x=0;x<3;x++)if(digits[+n][y*3+x]==='1')for(let yy=0;yy<2;yy++)for(let xx=0;xx<2;xx++)put(out,dx+4+i*8+x*2+xx,dy+184+(4-y)*2+yy,Buffer.from([255,195,40,255]));
}
fs.writeFileSync(root+'/Timeline.png',encode(out));
