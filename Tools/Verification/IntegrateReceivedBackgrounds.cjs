const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto');
const root=path.resolve(__dirname,'../..');process.chdir(root);
const doc='Docs/UI/ImportedBackgrounds_20261203_01',incoming=doc+'/Incoming/Assets/Edrath';
const backdrop='Assets/Game/Scripts/Runtime/UI/Cinematics/CinematicBackdrop.cs',shader='Assets/Game/Resources/UICinematic/CinematicPlate.shader';
for(const file of [backdrop,shader]){const dest=doc+'/Backup/'+file;fs.mkdirSync(path.dirname(dest),{recursive:true});fs.copyFileSync(file,dest,fs.constants.COPYFILE_EXCL);}
const regions=['Veldrath','Nivoria','XalKora','Ignaroth'],manifest=[];
const hash=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
for(let i=0;i<4;i++)for(const state of ['normal','mandato']){
 const existing=i===0&&state==='normal'?'Assets/Game/Resources/UIIdentity/VeldrathGate.png':`Assets/Game/Resources/UICinematic/${regions[i]}${state==='normal'?'Normal':'Ruin'}_v001.png`;
 const source=`${incoming}/Textures/0${i+1}_${regions[i]}_${state}.png`;
 if(hash(existing)!==hash(source))throw Error('Painting mismatch: '+source);
 manifest.push({source,existing,sha256:hash(source),reused:true});
 for(const kind of ['mask','flow']){const name=`${regions[i]}_${state}_${kind}.png`,src=incoming+'/Masks/'+name,dst='Assets/Game/Resources/UICinematic/ImportedMasks/'+name;fs.mkdirSync(path.dirname(dst),{recursive:true});fs.copyFileSync(src,dst,fs.constants.COPYFILE_EXCL);manifest.push({source:src,imported:dst,sha256:hash(src)});}
}
fs.writeFileSync(doc+'/AssetManifest.json',JSON.stringify(manifest,null,2));
let source=fs.readFileSync(incoming+'/Shaders/EdrathAnimatedPainting.shader','utf8');
let body=source.split('float t = _EdrathTime + _TimeOffset;')[1].split('// --- Visibilidad')[0];
body='float t = clock;'+body.replace('float2 uv = i.uv;','').replaceAll('SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, uv)','tex2D(mask, uv)').replaceAll('SAMPLE_TEXTURE2D(_FlowTex, sampler_FlowTex, uv)','tex2D(flow, uv)').replaceAll('SampleMain(','SamplePainting(painting,');
const values={_SwayFreq:'.9',_SwayAmp:'.0016',_AtmoWind:'float4(.55,.2,0,0)',_AtmoSpeed:'.03',_AtmoAmp:'.0035',_CloudScale:'3.0',_CloudDrift:'.18',_CloudMorph:'.07',_CloudWarp:'.011',_CloudShade:'.1',_HeatAmp:'.0012',_LiquidSpeed:'.25',_LiquidStrength:'.008',_LiquidRipple:'.12',_SmokeAxis:'float4(.483,.77,0,0)',_SmokeWarpScale:'4.0',_SmokeWarpRise:'.3',_SmokeWarpSpeed:'.15',_SmokeWarp:'.02',_SmokeShade:'.18',_GlowSpeed:'.7',_GlowAmp:'.28',_FlickerAmp:'.18',_AtmoLight:'.09'};
for(const key of Object.keys(values).sort((a,b)=>b.length-a.length))body=body.replaceAll(key,values[key]);
let noise=fs.readFileSync(incoming+'/Shaders/EdrathNoise.hlsl','utf8').replace('float _EdrathTime;','');
fs.writeFileSync('Assets/Game/Resources/UICinematic/ImportedPaintingMotion.cginc', '// Adapted from the user-supplied EdrathFondos_Unity.zip. Clock is owned by the existing menu.\n'+noise+'\nfloat3 SamplePainting(sampler2D painting,float2 uv){return tex2D(painting,saturate(uv)).rgb;}\nfloat3 AnimatePainting(sampler2D painting,sampler2D mask,sampler2D flow,float2 uv,float clock)\n{\n'+body+'\nreturn col;\n}\n');
let sh=fs.readFileSync(shader,'utf8');
sh=sh.replace('_Vision("Vision"','_NormalMask("Normal motion mask",2D)="black"{}\n        _NormalFlow("Normal flow",2D)="gray"{}\n        _RuinMask("Mandato motion mask",2D)="black"{}\n        _RuinFlow("Mandato flow",2D)="gray"{}\n        _Vision("Vision"');
sh=sh.replace('#include "UnityCG.cginc"','#include "UnityCG.cginc"\n            #include "ImportedPaintingMotion.cginc"\n            sampler2D _NormalMask,_NormalFlow,_RuinMask,_RuinFlow;');
const start=sh.indexOf('                float2 p=i.uv'),end=sh.indexOf('\n            }',start);
sh=sh.slice(0,start)+`                float2 p=i.uv;float t=_Clock*_Motion;
                float3 normal=tex2D(_MainTex,p).rgb,ruin=tex2D(_RuinTex,p).rgb;
                if(_Motion>.5){
                    if(_Vision<.9999)normal=AnimatePainting(_MainTex,_NormalMask,_NormalFlow,p,t);
                    if(_Vision>.0001)ruin=AnimatePainting(_RuinTex,_RuinMask,_RuinFlow,p,t);
                }
                float3 rgb=lerp(normal,ruin,_Vision);
                rgb*=saturate(1-dot(p-.5,p-.5)*.32)*(1-_Curtain);
                return float4(rgb,1)*i.color;`+sh.slice(end);
fs.writeFileSync(shader,sh);
let cs=fs.readFileSync(backdrop,'utf8');
cs=cs.replace('public ResourceRequest NormalLoad,RuinLoad;','public ResourceRequest NormalLoad,RuinLoad;public readonly Texture2D[] Masks=new Texture2D[4];');
cs=cs.replace('plate.SetPair(pair.Normal,pair.Ruin);','plate.SetPair(pair.Normal,pair.Ruin);plate.SetMotionMaps(pair.Masks);');
cs=cs.replace('var entry=library.Regions[index];pair.NormalLoad=',`var names=new[]{"Veldrath","Nivoria","XalKora","Ignaroth"};
            for(int m=0;m<4;m++){string suffix=(m<2?"normal":"mandato")+"_"+(m%2==0?"mask":"flow");pair.Masks[m]=Resources.Load<Texture2D>("UICinematic/ImportedMasks/"+names[index]+"_"+suffix);if(pair.Masks[m]==null)Debug.LogError("Missing imported motion map: "+names[index]+"_"+suffix);}
            var entry=library.Regions[index];pair.NormalLoad=`);
cs=cs.replace('if(pair.Ruin!=null)Resources.UnloadAsset(pair.Ruin);','if(pair.Ruin!=null)Resources.UnloadAsset(pair.Ruin);\n            foreach(var map in pair.Masks)if(map!=null)Resources.UnloadAsset(map);');
cs=cs.replace('        public void SetPair(Texture2D normal,Texture2D ruin)','        public void SetMotionMaps(Texture2D[] maps)\n        {owned.SetTexture("_NormalMask",maps[0]);owned.SetTexture("_NormalFlow",maps[1]);owned.SetTexture("_RuinMask",maps[2]);owned.SetTexture("_RuinFlow",maps[3]);}\n        public void SetPair(Texture2D normal,Texture2D ruin)');
fs.writeFileSync(backdrop,cs);
let runner=fs.readFileSync('Tools/Verification/RunRegionalVideos.cjs','utf8').replace("doc='Docs/UI/RegionalVideos_20261203_01'",`doc='${doc}'`).replace('EDRATH_UI_VIDEO_HD:"1"','EDRATH_UI_VIDEO_HD:"0"');fs.writeFileSync('Tools/Verification/RunImportedBackgrounds.cjs',runner);
console.log(JSON.stringify({paintingsReused:8,mapsImported:16,backup:doc+'/Backup',manifest:doc+'/AssetManifest.json'}));
