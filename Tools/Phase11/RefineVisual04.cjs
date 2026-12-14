const fs=require('fs'),path=require('path');process.chdir(path.resolve(__dirname,'../..'));
const files=['Assets/Game/Scripts/Phase11/Runtime/XalkoraMapArt.cs','Assets/Game/Resources/Phase11/JungleWater.shader','Assets/Game/Scripts/Phase11/Runtime/XalkoraFrontier.cs'];
for(const f of files){const b='Docs/Phase11/Before/VisualRefinement04/'+path.basename(f);if(fs.existsSync(b))throw Error('Backup exists');fs.mkdirSync(path.dirname(b),{recursive:true});fs.copyFileSync(f,b);}
let f=files[0],s=fs.readFileSync(f,'utf8');
s=s.replace('var p=XalkoraRoutes.Entrance(id)-XalkoraRoutes.Origin;Fit(id==0||id==3?"RootArch":id==2?"RootLoop":"StoneArch",p+Vector3.forward*3,id==3?7.5f:5.5f,id%2==0?25:-25);','var p=XalkoraRoutes.Entrance(id)-XalkoraRoutes.Origin;CeremonialArch(p+Vector3.forward*3,id);');
const a=s.indexOf('var cliff=Fit("RockCluster"'),b=s.indexOf('var spray=',a);
s=s.slice(0,a)+`for(int row=0;row<4;row++)for(int column=0;column<5;column++){var at=new Vector3(wx+(column-2)*3.5f+Range(-.4f,.4f),row*2.7f,218+Range(-.5f,.5f));Fit("RockCluster",at,Range(3.4f,4.8f),Range(-35,35));}Fit("RockCluster",new Vector3(wx-6,0,211),4.5f,10);Fit("RockCluster",new Vector3(wx+6,0,211),4.8f,-10);Canopy(new Vector3(wx,12,220),300,3.3f,8,leaf);\n            `+s.slice(b);
s=s.replace('void Crystal(Vector3 at',`void CeremonialArch(Vector3 center,int id)
        {
            float height=id==3?8:6,width=id==3?5.5f:4.2f;
            for(int root=0;root<5;root++){
                var v=new List<Vector3>();var uv=new List<Vector2>();var t=new List<int>();const int segments=36,sides=10;
                for(int j=0;j<=segments;j++){float p=j/(float)segments,angle=p*Mathf.PI;var pos=center+new Vector3(Mathf.Cos(angle)*width,height*Mathf.Sin(angle),Mathf.Sin(p*9+root)*.25f+(root-2)*.22f);var tangent=new Vector3(-width*Mathf.Sin(angle),height*Mathf.Cos(angle),0).normalized;var normal=Vector3.Cross(tangent,Vector3.forward).normalized;
                    float radius=(.26f+root*.035f)*(1+Mathf.Sin(p*12+root)*.17f);for(int k=0;k<=sides;k++){float a=k*Mathf.PI*2/sides;v.Add(pos+normal*Mathf.Cos(a)*radius+Vector3.forward*Mathf.Sin(a)*radius);uv.Add(new Vector2(k/(float)sides*2,p*6));if(j<segments&&k<sides){int n=j*(sides+1)+k,m=n+sides+1;t.AddRange(new[]{n,m,n+1,n+1,m,m+1});}}
                }MeshObject("InterwovenCeremonialRootArch_"+id,v.ToArray(),t.ToArray(),uv.ToArray(),null,bark);
            }
            foreach(int side in new[]{-1,1}){Fit("MossRock",center+Vector3.right*side*width,1.8f,side*35);Canopy(center+new Vector3(side*width,1,0),24,1.4f,.4f,leaf);Vine(center+new Vector3(side*2,height*.84f,0),2.5f,id+side);}
            for(int step=0;step<8;step++)for(int side=-1;side<=1;side++){var at=center+new Vector3(side*1.1f+Range(-.1f,.1f),-.06f,-1.5f-step*.9f);var stone=Fit("MossRock",at,.18f,Range(-15,15));stone.transform.localScale=new Vector3(stone.transform.localScale.x*1.8f,stone.transform.localScale.y,stone.transform.localScale.z*1.5f);}
        }
        void Crystal(Vector3 at`);
fs.writeFileSync(f,s);
f=files[1];s=fs.readFileSync(f,'utf8');const p=s.indexOf('            half4 frag('),q=s.indexOf('\n            ENDHLSL',p);
s=s.slice(0,p)+`            float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
            float noise(float2 p){float2 c=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(hash(c),hash(c+float2(1,0)),f.x),lerp(hash(c+float2(0,1)),hash(c+1),f.x),f.y);}
            half4 frag(V i):SV_Target
            {
                if(_Falling>.5){float n=noise(float2(i.uv.x*16,i.uv.y*3-_Time.y*2));float small=noise(float2(i.uv.x*38,i.uv.y*9-_Time.y*5));float edge=smoothstep(0,.1,i.uv.x)*(1-smoothstep(.9,1,i.uv.x));float splash=smoothstep(.7,1,i.uv.y);return half4(MixFog(lerp(half3(.31,.51,.46),half3(.85,.94,.88),n*.55+small*.25+splash*.2),i.fog),edge*(.7+n*.25));}
                float2 p=i.world.xz-float2(5000,0);float n=noise(p*1.6+float2(_Time.y*.18,-_Time.y*.3));float fine=noise(p*5-float2(0,_Time.y*.45));float sheen=pow(saturate(n*.8+fine*.4),9);half3 col=lerp(_BaseColor.rgb,_Accent.rgb,n*.55)+half3(.25,.34,.25)*sheen;return half4(MixFog(col,i.fog),_BaseColor.a);
            }`+s.slice(q);fs.writeFileSync(f,s);
f=files[2];s=fs.readFileSync(f,'utf8').replace('pending=state.inside;}','pending=state.inside;if(!state.inside&&region!=null)region.SetActive(false);}');fs.writeFileSync(f,s);
console.log('Fourth refinement: open interwoven thresholds, textured waterfall flow and restore cleanup.');
