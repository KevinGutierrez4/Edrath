const fs=require('fs'),b='.phase-evidence/XalkoraInteriorOverhaul_20261208';
const p='Assets/Game/Scripts/Phase11/Runtime/XalkoraInteriorArt.cs';let s=fs.readFileSync(p,'utf8');fs.writeFileSync(b+'/Before/XalkoraInteriorArt.Visual04.cs',s);
s=s.replace('var path=XalkoraRoutes.Paths[id];for(int segment=', 'OuterCaveLining(id,origin,stone);var path=XalkoraRoutes.Paths[id];for(int segment=');
const method=`        void OuterCaveLining(int id,Vector3 origin,Material material)
        {
            const int rings=18,sides=80;var v=new List<Vector3>();var t=new List<int>();var uv=new List<Vector2>();
            for(int row=0;row<=rings;row++)for(int n=0;n<=sides;n++){
                float h=row*Mathf.PI*.5f/rings,a=n*Mathf.PI*2/sides;float rough=1+Mathf.PerlinNoise(n*.22f+id*7,row*.4f)*.06f;
                v.Add(origin+new Vector3(Mathf.Sin(a)*Mathf.Cos(h)*55*rough,Mathf.Sin(h)*32-.3f,45+Mathf.Cos(a)*Mathf.Cos(h)*90*rough));uv.Add(new Vector2(n*.15f,row*.2f));
                if(row<rings&&n<sides){int k=row*(sides+1)+n,m=k+sides+1;t.AddRange(new[]{k,m,k+1,k+1,m,m+1});}
            }
            MeshObject("DistantCaveLining",v.ToArray(),t.ToArray(),uv.ToArray(),null,material);
        }
`;
s=s.replace('        void GuardianSkirt(',method+'        void GuardianSkirt(');fs.writeFileSync(p,s);
const q='Assets/Game/Scripts/Phase11/Runtime/XalkoraNativeVerification.cs';s=fs.readFileSync(q,'utf8');fs.writeFileSync(b+'/Before/Native.BeforeOuterShell.cs',s);s=s.replace('Check(root!=null&&root.GetComponentsInChildren<Renderer>().Length>0,','Check(root!=null&&root.Find("DistantCaveLining")!=null&&root.Find("DistantCaveLining").GetComponent<MeshFilter>().sharedMesh.vertexCount>1000,"Continuous distant rock lining "+room);Check(root!=null&&root.GetComponentsInChildren<Renderer>().Length>0,');fs.writeFileSync(q,s);
fs.appendFileSync(b+'/Plan.md','\nVisual04: distant sky rectangles visible through high junction cuts. Add a complete elliptical outer rock vault32m high,55m wide radius/90m depth radius per dungeon, beyond the existing halls, without collision. Real 3D backdrop, not a skybox or image mask. Adds four native lining assertions; no new Tripo call.\n');
let controller=fs.readFileSync('Tools/Phase11/InteriorOverhaul/FourthPass.cjs','utf8');controller=controller.slice(controller.indexOf('async function free'));controller="const fs=require('fs'),crypto=require('crypto'),{spawn,execFileSync}=require('child_process'),b='.phase-evidence/XalkoraInteriorOverhaul_20261208';\n"+controller;controller=controller.replaceAll('SourceSnapshot03.json','SourceSnapshot04.json').replaceAll('f11-interiors-build-04','f11-interiors-build-05').replaceAll('archipelago-native-interiors-04','archipelago-native-interiors-05');fs.writeFileSync('Tools/Phase11/InteriorOverhaul/FifthPass.cjs',controller);
