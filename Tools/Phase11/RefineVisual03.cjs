const fs=require('fs'),path=require('path');
const root=path.resolve(__dirname,'../..');process.chdir(root);
const files=['Assets/Game/Scripts/Phase11/Runtime/XalkoraMapArt.cs','Assets/Game/Resources/Phase11/JungleSurface.shader','Assets/Game/Resources/Phase11/JungleWater.shader','Assets/Game/Scripts/Phase11/Tests/PlayMode/XalkoraVisualJourney.cs'];
for(const f of files){const b='Docs/Phase11/Before/VisualRefinement03/'+path.basename(f);if(fs.existsSync(b))throw Error('Backup exists');fs.mkdirSync(path.dirname(b),{recursive:true});fs.copyFileSync(f,b);}
for(const [src,dst] of [['Assets/Game/Art/Phase9NaturalFinish_v002/D2_DampLeafEarth_Weathered.png','GroundDetail.png'],['Assets/Game/Art/Phase9FirstLamentConceptTarget_v001/Bark.png','BarkDetail.png']])fs.copyFileSync(src,'Assets/Game/Resources/Phase11/'+dst);
let f=files[0],s=fs.readFileSync(f,'utf8');
s=s.replace('Terrain(Vector3.zero,144,236,true,-10);','soil.SetTexture("_SurfaceMap",Resources.Load<Texture2D>("Phase11/GroundDetail"));bark.SetTexture("_SurfaceMap",Resources.Load<Texture2D>("Phase11/BarkDetail"));\n            Terrain(Vector3.zero,144,236,true,-10);');
s=s.replace('i<520','i<1800').replace('Range(.65f,1.45f)','Range(.5f,1.65f)');
s=s.replace('if(seed%7==0)','if(seed%13==0)');
s=s.replace('Canopy(foot+Vector3.up*height*.83f,150,1.5f,3.7f','Canopy(foot+Vector3.up*height*.83f,280,2.5f,5.8f');
s=s.replace('Canopy(foot+Vector3.up*height*.65f,95,1.35f,2.8f','Canopy(foot+Vector3.up*height*.65f,180,2.2f,4.2f');
s=s.replace('Fit("RootLow",foot+new Vector3(1,0,0)', 'for(int vine=0;vine<3;vine++)Vine(foot+new Vector3(Mathf.Sin(seed+vine)*3,height*.68f,Mathf.Cos(seed+vine)*3),height*.5f,seed+vine);\n            Fit("RootLow",foot+new Vector3(1,0,0)');
const start=s.indexOf('                for(int j=0;j<sides;j++){float p=j*');const end=s.indexOf('\n            }',start);
if(start<0)throw Error('Tube not found');
s=s.slice(0,start)+`                int first=vertices.Count;for(int ring=0;ring<2;ring++)for(int j=0;j<=sides;j++){float p=j*Mathf.PI*2/sides;var radial=side*Mathf.Cos(p)+cross*Mathf.Sin(p);vertices.Add((ring==0?from:to)+radial*(ring==0?a:b));uv.Add(new Vector2(j/(float)sides*2,(ring==0?0:Vector3.Distance(from,to))*.35f));}
                for(int j=0;j<sides;j++){int n=first+j,m=n+sides+1;triangles.AddRange(new[]{n,m+1,m,n,n+1,m+1});}`+s.slice(end);
s=s.replace('void Canopy(Vector3 center',`void Vine(Vector3 top,float length,int seed)
        {
            var v=new List<Vector3>();var uv=new List<Vector2>();var t=new List<int>();
            for(int j=0;j<=20;j++){float a=j/20f;var p=top+new Vector3(Mathf.Sin(a*5+seed)*.32f,-length*a,Mathf.Cos(a*4+seed)*.24f);v.Add(p+Vector3.left*.045f);v.Add(p+Vector3.right*.045f);uv.Add(new Vector2(0,a));uv.Add(new Vector2(1,a));if(j<20){int n=j*2;t.AddRange(new[]{n,n+2,n+1,n+1,n+2,n+3});}if(j%4==0)Canopy(p,3,.55f,.1f,leaf);}
            MeshObject("TrailingLivingVine",v.ToArray(),t.ToArray(),uv.ToArray(),null,bark);
        }
        void Canopy(Vector3 center`);
s=s.replace('if(seed%4==0)Fit','if(seed%9==0)Fit').replace('else if(seed%4==1)Fit','else if(seed%9==1)Fit');
s=s.replace('if(seed%5==0)for','if(seed%19==0)for');
s=s.replace('float wx=RiverX(207);var fall=', 'float wx=RiverX(207);var fall=');
const a=s.indexOf('float wx=RiverX(207);'),b=s.indexOf('\n        }\n        void DressEntrance',a);
s=s.slice(0,a)+`float wx=RiverX(207);var fallMat=new Material(water){name="WaterfallStreamingFoam"};materials.Add(fallMat);fallMat.SetFloat("_Falling",1);fallMat.SetColor("_BaseColor",new Color(.53f,.76f,.68f,.8f));
            for(int ribbon=0;ribbon<7;ribbon++){
                var vertices=new List<Vector3>();var uvf=new List<Vector2>();var triangles=new List<int>();float x=wx+(ribbon-3)*.55f;
                for(int j=0;j<=24;j++){float p=j/24f;float z=213-p*7.8f;float y=10*(1-p)-.25f*p;float sway=Mathf.Sin(p*9+ribbon)*.12f;float width=.32f+Mathf.Sin(p*7+ribbon)*.055f;vertices.Add(new Vector3(x-width+sway,y,z));vertices.Add(new Vector3(x+width+sway,y,z));uvf.Add(new Vector2(0,p));uvf.Add(new Vector2(1,p));if(j<24){int n=j*2;triangles.AddRange(new[]{n,n+2,n+1,n+1,n+2,n+3});}}
                MeshObject("CascadingWaterStrand",vertices.ToArray(),triangles.ToArray(),uvf.ToArray(),null,fallMat);
            }
            var cliff=Fit("RockCluster",new Vector3(wx,0,221),12,0);cliff.transform.localScale=new Vector3(cliff.transform.localScale.x,cliff.transform.localScale.y,cliff.transform.localScale.z*.35f);Fit("RockCluster",new Vector3(wx-6,0,213),8,10);Fit("RockCluster",new Vector3(wx+6,0,213),9,-10);Fit("TreeBroad",new Vector3(wx+15,0,223),17,35);
            var spray=new GameObject("WaterfallDriftSpray");spray.transform.SetParent(transform,false);spray.transform.localPosition=new Vector3(wx,.2f,205);var ps=spray.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);var main=ps.main;main.startLifetime=2.5f;main.startSpeed=.7f;main.startSize=new ParticleSystem.MinMaxCurve(.3f,.8f);main.startColor=new Color(.65f,.85f,.78f,.2f);main.maxParticles=140;var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.angle=55;shape.radius=1.6f;var em=ps.emission;em.rateOverTime=45;var renderer=ps.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=mist;ps.Play();
`+s.slice(b);
// Perimeter backdrop keeps the new terrain from ending at a naked horizon.
s=s.replace('for(int id=0;id<4;id++)','for(int border=0;border<40;border++){float z=border*6;foreach(float side in new[]{-1f,1f}){var at=new Vector3(side*69,Height(new Vector3(side*69,0,z),-1),z);LivingTrunk(at,Range(19,27),border);Canopy(at+Vector3.up*19,230,3.2f,7,leaf);}}\n            for(int id=0;id<4;id++)');
fs.writeFileSync(f,s);
f=files[1];s=fs.readFileSync(f,'utf8').replace('Properties{','Properties{_SurfaceMap("Surface detail",2D)="white" {} ');
s=s.replace('float4 _XalkoraPlayer;','TEXTURE2D(_SurfaceMap);SAMPLER(sampler_SurfaceMap);float4 _XalkoraPlayer;');
s=s.replace('float litter=smoothstep', 'half3 earth=SAMPLE_TEXTURE2D(_SurfaceMap,sampler_SurfaceMap,ground*.23).rgb;float litter=smoothstep');
s=s.replace('i.color.r*.82);','i.color.r*.82);base=lerp(base,earth*(half3(.8,1.05,.65)+i.color.r*half3(.5,.15,.1)),.75);');
s=s.replace('base=lerp(_BaseColor.rgb,_Accent.rgb,patch*.38+ridges*.18);','base=SAMPLE_TEXTURE2D(_SurfaceMap,sampler_SurfaceMap,i.uv).rgb*half3(.65,.78,.5);');
fs.writeFileSync(f,s);
f=files[2];s=fs.readFileSync(f,'utf8').replace('Properties{','Properties{_Falling("Falling water",Float)=0 ' ).replace('half4 _BaseColor,_Accent;','half4 _BaseColor,_Accent;float _Falling;');
s=s.replace('float2 p=i.world.xz-float2(5000,0);', 'if(_Falling>.5){float stream=sin(i.uv.x*35+sin(i.uv.y*12-_Time.y*3)*2);float foam=pow(saturate(sin(i.uv.y*80-_Time.y*12+i.uv.x*7)),6);float edge=pow(saturate(sin(i.uv.x*3.14159)),.5);return half4(MixFog(_BaseColor.rgb*(.75+stream*.12)+foam*.22,i.fog),edge*(.55+foam*.3));}float2 p=i.world.xz-float2(5000,0);');fs.writeFileSync(f,s);
f=files[3];s=fs.readFileSync(f,'utf8').replace('view=new GameObject', 'foreach(var particles in map.GetComponentsInChildren<ParticleSystem>())particles.Simulate(3,true,true);\n            view=new GameObject');fs.writeFileSync(f,s);
console.log('Third visual refinement authored with scoped backups.');
