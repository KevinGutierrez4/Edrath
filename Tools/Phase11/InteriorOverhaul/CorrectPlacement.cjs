const fs=require('fs'),crypto=require('crypto'),b='.phase-evidence/XalkoraInteriorPlacement_20261208',rt='Assets/Game/Scripts/Phase11/Runtime/';
fs.mkdirSync(b+'/Before',{recursive:true});
const files=[rt+'XalkoraInteriorArt.cs',rt+'XalkoraArchipelagoArt.cs',rt+'XalkoraNativeVerification.cs','Assets/Game/Scripts/Phase11/Editor/XalkoraArchipelagoBuild.cs'];
for(const p of files)fs.copyFileSync(p,b+'/Before/'+p.split('/').at(-1));
let p=rt+'XalkoraInteriorArt.cs',s=fs.readFileSync(p,'utf8');
s=s.replace('Mathf.Cos(angle)*(9.3f+rough','Mathf.Cos(angle)*(10.5f+rough').replace('sine*(11+rough)','sine*(14+rough)');
s=s.replace('Mathf.Cos(a)*Mathf.Cos(h)*90*rough','Mathf.Cos(a)*Mathf.Cos(h)*(id==0?110:90)*rough');
s=s.replace('if(Clearance(point,id)<4.6f)continue;', 'if(Clearance(point,id)<4.6f)continue;if(id>0&&Vector3.Distance(boss,XalkoraRoutes.Guardian(id)-XalkoraRoutes.Origin)<1&&Mathf.Cos(a)>.66913f)continue;');
s=s.replace('bounds.min.y-.08f','bounds.min.y-.35f');
const old='if(id==0)Place(origin+new Vector3(0,0,11),9,0);Place(boss+new Vector3(0,0,13.4f),id==0?8:id==1?7:id==2?6.4f:7.5f,0);InteriorHeroAssemblies++;';
const next='if(id==0){Place(origin+new Vector3(0,0,11),12.5f,0);var toward=(boss-(origin+XalkoraRoutes.Paths[0][4])).normalized;Place(boss-toward*14,14,Quaternion.LookRotation(toward).eulerAngles.y);}else{float[] rear={0,32,31,34};float[] height={0,18,17,19};Place(boss+Vector3.forward*rear[id],height[id],0);Block("LandmarkAlcoveGround_"+id,boss+new Vector3(0,-.19f,22),new Vector3(46,.3f,40),caveFloor,true);}InteriorHeroAssemblies++;';
// Ground belongs to the existing physical world, outside the no-collider decorative group.
if(!s.includes(old))throw Error('Placement source differs');s=s.replace(old,next);
s=s.replace('int last=transform.childCount;var group=', 'int last=transform.childCount;var group=').replace('for(int n=last-1;n>=first;n--)transform.GetChild(n).SetParent(group.transform,true);','for(int n=last-1;n>=first;n--){var child=transform.GetChild(n);if(!child.name.StartsWith("LandmarkAlcoveGround_",StringComparison.Ordinal))child.SetParent(group.transform,true);}');
fs.writeFileSync(p,s);
p=rt+'XalkoraArchipelagoArt.cs';s=fs.readFileSync(p,'utf8').replace('ChamberDome(boss,InteriorMaterial(id,false))','ChamberDome(boss,InteriorMaterial(id,false),id)');
const start=s.indexOf('        void ChamberDome('),end=s.indexOf('        void MistVeil(',start);if(start<0||end<0)throw Error('Dome source missing');
s=s.slice(0,start)+`        void ChamberDome(Vector3 center,Material material,int room=-1)
        {
            const int bands=10,sides=40;var v=new List<Vector3>();var uv=new List<Vector2>();var full=new List<int>();var visible=new List<int>();
            for(int row=0;row<=bands;row++)for(int side=0;side<=sides;side++){
                float y=row/(float)bands,angle=side*Mathf.PI*2/sides,radius=17*Mathf.Cos(y*Mathf.PI*.48f);
                v.Add(center+new Vector3(Mathf.Sin(angle)*radius,8+Mathf.Sin(y*Mathf.PI*.5f)*7,Mathf.Cos(angle)*radius));uv.Add(new Vector2(side/(float)sides*8,y*4));
                if(row<bands&&side<sides){int n=row*(sides+1)+side,m=n+sides+1;var face=new[]{n,m,n+1,n+1,m,m+1};full.AddRange(face);if(room<1||Mathf.Cos(angle)<=.66913f)visible.AddRange(face);}
            }
            var go=MeshObject("GuardianChamberVault",v.ToArray(),full.ToArray(),uv.ToArray(),null,material,true);
            if(room>0){var mesh=new Mesh{name="RecessedLandmarkVault_"+room};mesh.vertices=v.ToArray();mesh.triangles=visible.ToArray();mesh.uv=uv.ToArray();mesh.RecalculateNormals();mesh.RecalculateBounds();meshes.Add(mesh);go.GetComponent<MeshFilter>().sharedMesh=mesh;}
        }
`+s.slice(end);fs.writeFileSync(p,s);
p='Assets/Game/Scripts/Phase11/Editor/XalkoraArchipelagoBuild.cs';s=fs.readFileSync(p,'utf8').replaceAll('edrath-f11-archipelago-cumulative-20261208-01','edrath-f11-archipelago-cumulative-20261208-02');fs.writeFileSync(p,s);
fs.writeFileSync(b+'/Plan.md','# Escala y colocación de los conjuntos interiores\n\n8 diciembre2026. Corrección solicitada por Kevin: conjuntos pequeños y mal colocados. Se conservan modelos, texturas y mecánicas; ninguna generación nueva. Arcos de raíces12,5/14m alineados con el recorrido; colmena18m, hongos17m y altar19m en grandes nichos al fondo, con sus bases semienterradas. Nuevos nichos respetan el último punto de los circuitos con margen mínimo4,5m respecto al bounds del modelo. Envolvente visual abierta solo en el sector del nicho; colisión original de bóveda conservada. Suelo físico continuo hacia los nichos, separado de decoración. F11 abierta.\n');
fs.writeFileSync(b+'/SourceSnapshot.json',JSON.stringify(files.map(path=>({path,sha256:crypto.createHash('sha256').update(fs.readFileSync(path)).digest('hex')})),null,2));
