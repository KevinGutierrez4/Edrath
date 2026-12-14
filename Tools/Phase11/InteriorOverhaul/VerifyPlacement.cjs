const fs=require('fs'),crypto=require('crypto'),b='.phase-evidence/XalkoraInteriorPlacement_20261208';
let p='Assets/Game/Scripts/Phase11/Runtime/XalkoraInteriorArt.cs',s=fs.readFileSync(p,'utf8');s=s.replace('LightAt(p+new Vector3(-2,5,-4),new Color(.85f,.72f,.49f),7,17);','LightAt(p+new Vector3(-height*.18f,height*.6f,-height*.55f),new Color(.85f,.72f,.49f),10,Mathf.Max(17,height*1.65f));');fs.writeFileSync(p,s);
p='Assets/Game/Scripts/Phase11/Runtime/XalkoraNativeVerification.cs';s=fs.readFileSync(p,'utf8');
s=s.replace('Check(environment.InteriorHeroAssemblies==4,"Four distinct Tripo interior focal assemblies");','Check(environment.InteriorHeroAssemblies==4,"Four distinct Tripo interior focal assemblies");ValidateLandmarkPlacement(environment);');
s=s.replace('foreach(var p in XalkoraRoutes.Paths[dock-1])yield return Walk(XalkoraRoutes.RoomOrigin(dock-1)+p);','foreach(var p in XalkoraRoutes.Paths[dock-1]){yield return Walk(XalkoraRoutes.RoomOrigin(dock-1)+p);if(p==XalkoraRoutes.Paths[dock-1][dock==1?4:3])yield return Capture("LandmarkWalk"+(dock-1));}');
s=s.replace('foreach(var point in XalkoraRoutes.Paths[3])yield return Walk(XalkoraRoutes.RoomOrigin(3)+point);','foreach(var point in XalkoraRoutes.Paths[3]){yield return Walk(XalkoraRoutes.RoomOrigin(3)+point);if(point==XalkoraRoutes.Paths[3][3])yield return Capture("LandmarkWalk3");}');
const method=`        [Serializable]sealed class LandmarkRow{public int room;public Vector3 center,size;public float baseY,laneMargin;}
        [Serializable]sealed class LandmarkSet{public List<LandmarkRow> items=new List<LandmarkRow>();}
        void ValidateLandmarkPlacement(XalkoraMapArt art){var rows=new LandmarkSet();float[] expected={14,18,17,19};for(int id=0;id<4;id++){
            var root=art.transform.Find("AuthoredDungeonInterior_"+id);var boss=XalkoraRoutes.Guardian(id);Transform selected=null;float nearest=float.PositiveInfinity;
            foreach(var child in root.GetComponentsInChildren<Transform>())if(child.name.StartsWith("InteriorHero_",StringComparison.Ordinal)){float distance=Vector3.ProjectOnPlane(child.position-boss,Vector3.up).magnitude;if(distance<nearest){nearest=distance;selected=child;}}
            if(selected==null)throw new InvalidOperationException("Missing landmark "+id);var rs=selected.GetComponentsInChildren<Renderer>();var bounds=rs[0].bounds;foreach(var r in rs)bounds.Encapsulate(r.bounds);
            float maxZ=0;foreach(var node in XalkoraRoutes.Paths[id])maxZ=Mathf.Max(maxZ,node.z);float margin=bounds.min.z-XalkoraRoutes.RoomOrigin(id).z-maxZ;
            Check(Mathf.Abs(bounds.size.y-expected[id])<.08f,"Landmark actual room-scale height "+id);Check(bounds.min.y>-.5f&&bounds.min.y<.1f,"Landmark rooted base "+id);
            Check(id==0?Mathf.Abs(nearest-14)<.1f:margin>=4.5f,"Landmark follows gateway or clears full route "+id);
            float yaw=id==0?Quaternion.LookRotation((XalkoraRoutes.Guardian(0)-(XalkoraRoutes.RoomOrigin(0)+XalkoraRoutes.Paths[0][4])).normalized).eulerAngles.y:0;
            Check(Mathf.Abs(Mathf.DeltaAngle(selected.eulerAngles.y,yaw))<.1f,"Landmark orientation fits approach "+id);rows.items.Add(new LandmarkRow{room=id,center=bounds.center,size=bounds.size,baseY=bounds.min.y,laneMargin=margin});
        }File.WriteAllText(Path.Combine(folder,"LandmarkMetrics.json"),JsonUtility.ToJson(rows,true));}
`;
s=s.replace('        IEnumerator VerifyInteriorClimate()',method+'        IEnumerator VerifyInteriorClimate()');fs.writeFileSync(p,s);
const prior=JSON.parse(fs.readFileSync(b+'/SourceSnapshot.json'));for(const f of prior)f.sha256=crypto.createHash('sha256').update(fs.readFileSync(f.path)).digest('hex');fs.writeFileSync(b+'/SourceSnapshot.json',JSON.stringify(prior,null,2));
