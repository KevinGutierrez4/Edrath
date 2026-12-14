const fs=require('fs'),path=require('path');
const {decode,encode}=require('./BuildPixelMotionAssets.cjs');
const dirs=['Front','FrontLeft','Left','BackLeft','Back','BackRight','Right','FrontRight'],actions=['Attack','Dodge','Hurt','Death'];
const scale=2,w=8*160*scale,h=4*160*scale,out={w,h,rgba:Buffer.alloc(w*h*4)};
for(let y=0;y<h;y++)for(let x=0;x<w;x++){let i=(y*w+x)*4;out.rgba[i]=30;out.rgba[i+1]=36;out.rgba[i+2]=43;out.rgba[i+3]=255;}
for(let a=0;a<4;a++)for(let d=0;d<8;d++){
 const folder=process.argv.includes('--candidate-pass2')?'ArtDirection/candidates/Phase2Actions_v003/registration_pass2/Frames':'Assets/Game/Art/Phase2Actions_v003/Frames';
 const image=decode(path.resolve(__dirname,`../../${folder}/${actions[a]}_${dirs[d]}_${a===3?6:4}.png`));
 for(let y=0;y<160;y++)for(let x=0;x<160;x++){let i=(y*160+x)*4;if(!image.rgba[i+3])continue;for(let dy=0;dy<scale;dy++)for(let dx=0;dx<scale;dx++)image.rgba.copy(out.rgba,(((a*160+y)*scale+dy)*w+(d*160+x)*scale+dx)*4,i,i+4);}
}
const p=path.resolve(__dirname,process.argv.includes('--candidate-pass2')?'../../ArtDirection/candidates/Phase2Actions_v003/registration_pass2/review/actions_contact.png':'../../ArtDirection/review/Phase2Actions_v003/actions_contact.png');
if(fs.existsSync(p))throw Error('Refusing to overwrite contact sheet');fs.writeFileSync(p,encode(out));console.log(p);
