using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Edrath.Ignaroth
{
    public sealed partial class IgnarothLandscape
    {
        readonly GameObject[] dungeonControls=new GameObject[3];
        readonly GameObject[] dungeonVolumes=new GameObject[3];
        readonly List<GameObject> dungeonGates=new List<GameObject>();
        readonly List<Renderer> dungeonFurnaces=new List<Renderer>();
        bool furnacesHot;
        int shownMask=-1;
        static readonly Color[] DungeonStone={new Color(.18f,.13f,.09f),new Color(.13f,.115f,.19f),
            new Color(.23f,.12f,.07f),new Color(.105f,.08f,.095f)};

        public void BuildDungeon(int id)
        {
            rock=Surface("Piedra interior "+id,DungeonStone[id]);
            ash=Surface("Polvo mineral interior",DungeonStone[id]*1.4f);
            iron=Surface("Estructura interior",new Color(.09f,.07f,.085f));
            lava=Surface("Colada interior",new Color(.35f,.04f,.006f),1);
            crystal=Surface("Energia del mecanismo",new Color(.4f,.10f,.015f),.45f);
            foreach(var material in materials)
            {
                material.SetFloat("_Interior",1);
                material.SetTexture("_Scoria",Resources.Load<Texture2D>("Ignaroth/Scoria"));
                material.SetTexture("_BasaltDetail",Resources.Load<Texture2D>("Ignaroth/BasaltDetail"));
            }
            rock.SetFloat("_WallStyle",id);
            rock.SetTexture("_WallAtlas",Resources.Load<Texture2D>("Ignaroth/DungeonWallAtlas"));
            var cells=new HashSet<Vector2Int>();
            for(int z=-4;z<=44;z++)for(int x=-17;x<=17;x++)
                if(IgnarothDungeonLayout.Contains(id,new Vector2(x*4,z*4)))cells.Add(new Vector2Int(x,z));
            var vertices=new List<Vector3>();var triangles=new List<int>();
            var directions=new[]{Vector2Int.left,Vector2Int.right,Vector2Int.down,Vector2Int.up};
            foreach(var cell in cells)
            {
                var centre=new Vector3(cell.x*4,0,cell.y*4);
                int index=vertices.Count;
                foreach(var corner in new[]{new Vector3(-2,0,-2),new Vector3(-2,0,2),
                    new Vector3(2,0,-2),new Vector3(2,0,2)})
                    vertices.Add(IgnarothDungeonLayout.Ground(id,centre+corner));
                triangles.AddRange(new[]{index,index+1,index+2,index+2,index+1,index+3});
                foreach(var direction in directions)
                {
                    if(cells.Contains(cell+direction))continue;
                    var edge=IgnarothDungeonLayout.Ground(id,centre+new Vector3(direction.x*2,0,direction.y*2));
                    float height=direction==Vector2Int.down?1.15f:id==0?8.5f:id==1?9.5f:id==2?9.2f:12;
                    var size=direction.x!=0?new Vector3(.7f,height,4.3f):new Vector3(4.3f,height,.7f);
                    var wall=Box("Pared del recinto",edge+Vector3.up*(height*.5f-.1f),size,rock);
                    if(id==0||id==3)
                    {
                        wall.GetComponent<Renderer>().enabled=false;
                        RockDungeonWall(edge,direction,height,cell.x*17+cell.y*37);
                    }
                    else Box("Cornisa mineral",edge+Vector3.up*(height-.05f),
                        size+new Vector3(.18f,-height+.22f,.18f),iron,false);
                }
            }
            MeshObject("Suelo continuo de la mazmorra",vertices.ToArray(),triangles.ToArray(),ash,true);
            var roof=new Vector3[vertices.Count];
            for(int vertex=0;vertex<roof.Length;vertex++)
            {
                var p=vertices[vertex];
                float height=id==0?7.2f+.6f*Mathf.Sin(p.x*.25f)*Mathf.Cos(p.z*.21f):
                    id==1?9:id==2?9:11.4f+.3f*Mathf.Sin(p.x*.2f+p.z*.1f);
                roof[vertex]=p+Vector3.up*height;
            }
            var roofFaces=new List<int>();
            for(int face=0;face<triangles.Count;face+=3)
            {
                var p=vertices[triangles[face]];
                if(id==1&&(IgnarothDungeonLayout.Rooms[id][2].Bounds.Contains(new Vector2(p.x,p.z))
                    ||IgnarothDungeonLayout.Rooms[id][7].Bounds.Contains(new Vector2(p.x,p.z))))continue;
                roofFaces.AddRange(new[]{triangles[face],triangles[face+2],triangles[face+1]});
            }
            MeshObject("Cubierta interior del recinto",roof,roofFaces.ToArray(),rock,false);
            Box("Cuenca de lava bajo los pasos",new Vector3(0,-3.4f,76),new Vector3(165,.25f,192),lava,false);
            DressDungeonRooms(id);
            DressDungeonFocus(id);
            BuildDungeonStations(id);
            var final=IgnarothDungeonLayout.Rooms[id];
            var boss=final[final.Length-1].Centre;
            foreach(var link in IgnarothDungeonLayout.Links[id])
            {
                int last=final.Length-1;
                if(link.x!=last&&link.y!=last)continue;
                var previous=final[link.x==last?link.y:link.x].Centre;
                var offset=previous-boss;
                float intersection=Mathf.Min((final[last].Bounds.width*.5f+3)/Mathf.Max(.001f,Mathf.Abs(offset.x)),
                    (final[last].Bounds.height*.5f+3)/Mathf.Max(.001f,Mathf.Abs(offset.z)));
                var gatePoint=IgnarothDungeonLayout.Ground(id,boss+offset*Mathf.Clamp01(intersection));
                var gate=Box("Sello de la camara final",gatePoint+Vector3.up*2,new Vector3(20,4,.9f),iron);
                gate.transform.localRotation=Quaternion.LookRotation(boss-previous);
                var obstacle=gate.AddComponent<NavMeshObstacle>();obstacle.shape=NavMeshObstacleShape.Box;
                obstacle.size=Vector3.one;obstacle.carving=true;
                dungeonGates.Add(gate);
            }
            Label("Salida a Ignaroth",new Vector3(0,2,-3));
            var rest=IgnarothDungeonLayout.Ground(id,new Vector3(-5,0,3));
            Lathe("Refugio interior",rest,rock,12,new Vector2(1.2f,-.1f),new Vector2(1.1f,.4f),
                new Vector2(.55f,.65f));
            Shard("Brasa del refugio",rest+Vector3.up*.65f,new Vector3(.7f,.7f,.7f),crystal,id+127);
            Label("Descansar y guardar",rest+Vector3.up*2);
            BakeDungeonNavigation();
        }

        void RockDungeonWall(Vector3 edge,Vector2Int direction,float height,int seed)
        {
            var vertices=new Vector3[12];var triangles=new List<int>();
            var corners=new[]{new Vector2(-2.2f,-.36f),new Vector2(-2.2f,.36f),
                new Vector2(2.2f,.36f),new Vector2(2.2f,-.36f)};
            for(int ring=0;ring<3;ring++)for(int corner=0;corner<4;corner++)
            {
                var p=corners[corner];
                float y=ring==0?-.5f:ring==1?height*.46f:height+.4f*Mathf.Sin(seed+corner*7);
                vertices[ring*4+corner]=new Vector3(p.x,y,p.y*(ring==2?.83f:1));
                if(ring==2)continue;
                int a=ring*4+corner,b=ring*4+(corner+1)%4;
                triangles.AddRange(new[]{a,b,a+4,b,b+4,a+4});
            }
            triangles.AddRange(new[]{8,9,10,8,10,11,0,2,1,0,3,2});
            var wall=MeshObject("Roca excavada del recinto",vertices,triangles.ToArray(),rock,false);
            wall.transform.localPosition=edge;
            wall.transform.localRotation=Quaternion.LookRotation(new Vector3(direction.x,0,direction.y));
        }

        void DressDungeonFocus(int id)
        {
            var rooms=IgnarothDungeonLayout.Rooms[id];
            if(id==1)
            {
                var stone=Surface("Piedra de los soldados petrificados",new Color(.22f,.20f,.23f));
                stone.SetFloat("_Interior",1);
                stone.SetTexture("_Scoria",Resources.Load<Texture2D>("Ignaroth/Scoria"));
                stone.SetTexture("_BasaltDetail",Resources.Load<Texture2D>("Ignaroth/BasaltDetail"));
                for(int row=0;row<3;row++)foreach(int side in new[]{-1,1})
                {
                    var p=IgnarothDungeonLayout.Ground(id,rooms[2].Centre+new Vector3(side*10,0,(row-1)*8));
                    Box("Pedestal del soldado petrificado",p+Vector3.up*.25f,new Vector3(1.8f,.5f,1.8f),rock);
                    foreach(int leg in new[]{-1,1})
                        Beam("Pierna esculpida",p+new Vector3(leg*.3f,.5f,0),p+new Vector3(leg*.23f,1.4f,0),.38f,.45f,stone);
                    Shard("Coraza petrificada",p+Vector3.up*1.85f,new Vector3(1.55f,1.65f,.9f),stone,row*13+side);
                    Lathe("Yelmo petrificado",p+Vector3.up*2.7f,stone,10,new Vector2(.36f,0),new Vector2(.37f,.45f),new Vector2(.12f,.65f));
                    Box("Visera tallada",p+new Vector3(0,2.99f,-.36f),new Vector3(.48f,.08f,.035f),iron,false);
                    Shard("Escudo petrificado",p+new Vector3(-.65f,1.8f,-.3f),new Vector3(.95f,1.5f,.4f),stone,row*17+side);
                    Beam("Hoja petrificada",p+new Vector3(.68f,.55f,0),p+new Vector3(.68f,2.1f,0),.16f,.08f,stone);
                }
            }
            if(id==2)foreach(var room in rooms)
            {
                var centre=IgnarothDungeonLayout.Ground(id,room.Centre);
                for(int strip=-3;strip<=3;strip++)
                    Box("Rejilla de la nave",centre+new Vector3(strip*.8f,.035f,-2),new Vector3(.16f,.04f,8),iron,false);
            }
            if(id==3)
            {
                var centre=IgnarothDungeonLayout.Ground(id,rooms[rooms.Length-1].Centre+Vector3.forward*11)+Vector3.up*6;
                for(int segment=0;segment<32;segment++)
                {
                    float a=segment*Mathf.PI/16,b=(segment+1)*Mathf.PI/16;
                    var from=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0);
                    var to=new Vector3(Mathf.Cos(b),Mathf.Sin(b),0);
                    Beam("Corona del sello final",centre+from*5.5f,centre+to*5.5f,.65f,1.2f,rock);
                    Beam("Inscripcion incandescente",centre+from*4.9f-Vector3.forward*.7f,
                        centre+to*4.9f-Vector3.forward*.7f,.12f,.13f,crystal);
                }
            }
        }

        void DressDungeonRooms(int id)
        {
            var kitSurfaces=new Dictionary<string,Material>();
            Material KitSurface(string kit)
            {
                if(kitSurfaces.TryGetValue(kit,out var existing))return existing;
                string folder="Ignaroth/RegionalKits/"+kit+"/";
                var material=new Material(Shader.Find("Universal Render Pipeline/Lit"));
                material.SetTexture("_BaseMap",Resources.Load<Texture2D>(folder+"Albedo"));
                material.SetTexture("_BumpMap",Resources.Load<Texture2D>(folder+"Normal"));
                material.EnableKeyword("_NORMALMAP");
                material.SetTexture("_MetallicGlossMap",Resources.Load<Texture2D>(folder+"MetalSmooth"));
                material.EnableKeyword("_METALLICSPECGLOSSMAP");
                material.SetFloat("_Smoothness",.27f);materials.Add(material);kitSurfaces.Add(kit,material);
                return material;
            }
            void PlaceKit(string kit,int index,Vector3 p,float scale,float yaw)
            {
                var prefab=Resources.Load<GameObject>("Ignaroth/RegionalKits/"+kit+"/"+kit+index);
                if(prefab==null)throw new System.InvalidOperationException("Missing interior prop "+kit+index);
                var prop=Instantiate(prefab,transform,false);prop.name="Interior - "+kit+index;
                prop.transform.localScale*=scale;
                prop.transform.localRotation=Quaternion.Euler(0,yaw,0)*prop.transform.localRotation;
                var renderers=prop.GetComponentsInChildren<MeshRenderer>();var bounds=renderers[0].bounds;
                foreach(var renderer in renderers){renderer.sharedMaterial=KitSurface(kit);bounds.Encapsulate(renderer.bounds);}
                var pivot=transform.InverseTransformPoint(new Vector3(bounds.center.x,bounds.min.y,bounds.center.z));
                prop.transform.localPosition=IgnarothDungeonLayout.Ground(id,p)-pivot-Vector3.up*.15f;
            }
            var rooms=IgnarothDungeonLayout.Rooms[id];
            for(int room=0;room<rooms.Length;room++)
            {
                var centre=IgnarothDungeonLayout.Ground(id,rooms[room].Centre);
                float halfWidth=rooms[room].Bounds.width*.5f;
                float halfDepth=rooms[room].Bounds.height*.5f;
                foreach(int side in new[]{-1,1})
                {
                    var flank=centre+Vector3.right*side*(halfWidth-3)+Vector3.forward*(halfDepth-3);
                    PlaceKit(id==0||id==2?"Detalles":"Ruinas",(room+side+4)%4,flank,
                        id==0||id==2?.75f:.55f,room*37+side*28);
                    for(int stone=0;stone<3;stone++)
                    {
                        var p=flank+new Vector3(-side*stone*.9f,0,-stone*.8f);
                        PlaceKit("Rocas",(stone+room)%4,p,.26f+stone*.08f,stone*83+room);
                    }
                    if((id==0||id==3)&&rooms[room].Bounds.width>=24)
                        PlaceKit("Geologia",id==0?0:1,centre+new Vector3(side*(halfWidth+1),0,halfDepth*.3f),
                            .28f,side*90+room*13);
                    if(id==0)
                    {
                        var foot=centre+new Vector3(side*(halfWidth-1.6f),0,0);
                        Beam("Entibado minero",foot,foot+Vector3.up*5.7f,.5f,.6f,iron);
                        Beam("Tirante del entibado",foot+Vector3.up*5.4f,
                            centre+new Vector3(0,6.8f,0),.45f,.5f,iron);
                    }
                    else if(id==1)
                    {
                        Lathe("Columna del bastion",centre+Vector3.right*side*(halfWidth-2.5f),rock,10,
                            new Vector2(1.4f,-.2f),new Vector2(1.2f,.8f),new Vector2(.8f,5.4f),new Vector2(1.2f,5.9f));
                        Beam("Boveda de obsidiana",centre+new Vector3(side*(halfWidth-2.5f),5.8f,0),
                            centre+Vector3.up*8.4f,.8f,1,iron);
                    }
                    else if(id==2)
                    {
                        var furnace=IgnarothDungeonLayout.Ground(id,centre+Vector3.right*side*(halfWidth-3));
                        Lathe("Horno de nave",furnace,rock,16,new Vector2(2.2f,-.3f),new Vector2(2.4f,3.5f),
                            new Vector2(1.4f,5.3f),new Vector2(.8f,8),new Vector2(1,8.4f));
                        var mouth=Box("Boca del horno",furnace+new Vector3(0,1.3f,-2.1f),new Vector3(1.2f,1.7f,.25f),lava,false);
                        dungeonFurnaces.Add(mouth.GetComponent<Renderer>());
                        Beam("Conducto de nave",furnace+Vector3.up*6,centre+Vector3.up*6,.4f,.4f,iron);
                    }
                    else
                    {
                        var fin=centre+Vector3.right*side*(halfWidth-2.5f);
                        Shard("Costilla del sello",fin,new Vector3(2.4f,9,3.2f),iron,room*71+side);
                        Beam("Conductor de energia",fin+Vector3.up*4,
                            centre+new Vector3(0,8,halfDepth-1),.24f,.32f,crystal);
                    }
                }
                var lamp=new GameObject("Luz de sala "+room);lamp.transform.SetParent(transform,false);
                lamp.transform.localPosition=centre+new Vector3(0,4,-3);
                var light=lamp.AddComponent<Light>();light.type=LightType.Point;light.range=27;
                light.intensity=6;light.color=id==1?new Color(.64f,.53f,1):new Color(1,.43f,.16f);
                light.shadows=LightShadows.None;
            }
            if(id==0)foreach(var link in IgnarothDungeonLayout.Links[id])
            {
                var a=rooms[link.x].Centre;var b=rooms[link.y].Centre;
                var side=Vector3.Cross(Vector3.up,(b-a).normalized);
                int steps=Mathf.CeilToInt(Vector3.Distance(a,b)/2);
                for(int step=0;step<steps;step++)
                {
                    var point=IgnarothDungeonLayout.Ground(id,Vector3.Lerp(a,b,(step+.5f)/steps));
                    var sleeper=Box("Traviesa interior",point+Vector3.up*.025f,new Vector3(2.8f,.05f,.26f),iron,false);
                    sleeper.transform.localRotation=Quaternion.LookRotation(b-a);
                    foreach(int rail in new[]{-1,1})
                        Beam("Carril interior",IgnarothDungeonLayout.Ground(id,Vector3.Lerp(a,b,step/(float)steps)+side*rail*.8f)+Vector3.up*.08f,
                            IgnarothDungeonLayout.Ground(id,Vector3.Lerp(a,b,(step+1f)/steps)+side*rail*.8f)+Vector3.up*.08f,.10f,.10f,iron);
                }
            }
        }

        void BuildDungeonStations(int id)
        {
            Material gas=null;
            if(id==0)
            {
                gas=new Material(Resources.Load<Shader>("Ignaroth/VolcanicGas"));
                materials.Add(gas);
            }
            for(int station=0;station<3;station++)
            {
                var p=IgnarothDungeonLayout.Station(id,station);
                Box("Base del mecanismo",p+Vector3.up*.35f,new Vector3(1.5f,.7f,1.5f),iron);
                var signal=Box("Indicador de mecanismo "+station,p+Vector3.up*1.5f,new Vector3(.6f,1.5f,.6f),crystal,false);
                dungeonControls[station]=signal;
                if(id==0)
                {
                    Lathe("Campana de ventilacion",p+new Vector3(4,0,4),iron,12,
                        new Vector2(2,-.4f),new Vector2(2,1),new Vector2(1,2),new Vector2(.7f,6));
                    Shard(station<2?"Bolsa de gas visible "+station:"Frente de carbon fracturable",
                        p+Vector3.up*.4f,new Vector3(9,station<2?2:3,9),station<2?gas:rock,station+41);
                    dungeonVolumes[station]=transform.GetChild(transform.childCount-1).gameObject;
                    if(station<2)
                    {
                        var mesh=dungeonVolumes[station].GetComponent<MeshFilter>().sharedMesh;
                        var colors=new Color[mesh.vertexCount];
                        for(int vertex=0;vertex<colors.Length;vertex++)colors[vertex]=new Color(.55f,.49f,.21f,.32f);
                        mesh.colors=colors;
                    }
                }
                else if(id==1)
                {
                    Vault("Baluarte interior",p+Vector3.forward*4,3,3,1,rock);
                    Shard("Escudo de obsidiana",p+new Vector3(3,1,2),new Vector3(2.2f,4,.8f),iron,station+53);
                    dungeonVolumes[station]=transform.GetChild(transform.childCount-1).gameObject;
                }
                else if(id==2)
                    Lathe("Yunque receptor",p+Vector3.right*3,iron,8,new Vector2(1.3f,0),new Vector2(.8f,1),new Vector2(1.7f,1.5f));
                else
                {
                    var conduit=Box("Conducto activo",p+new Vector3(3,.5f,2),new Vector3(.5f,1,9),lava,false);
                    dungeonVolumes[station]=conduit;
                    Lathe("Aislador del sello",p+new Vector3(3,0,5),rock,10,new Vector2(2,-.3f),new Vector2(1.5f,2),new Vector2(.7f,5));
                }
            }
            if(id==2)
            {
                var source=IgnarothDungeonLayout.Source(id);
                Lathe("Horno de carga de energia",source,iron,12,new Vector2(1.8f,-.2f),new Vector2(1.5f,1.5f),new Vector2(.8f,2));
                Shard("Energia transportable",source+Vector3.up*2,new Vector3(1,1.5f,1),lava,83);
                Label("Cargar energia",source+Vector3.up*3.3f);
            }
        }
        public void RefreshDungeon(int mask)
        {
            bool hot=clock%10<3;
            if(hot!=furnacesHot)
            {
                furnacesHot=hot;
                foreach(var furnace in dungeonFurnaces)furnace.sharedMaterial=hot?lava:iron;
            }
            if(mask==shownMask)return;shownMask=mask;
            for(int station=0;station<3;station++)
            {
                bool complete=(mask&(1<<station))!=0;
                if(dungeonControls[station]!=null)dungeonControls[station].GetComponent<Renderer>().sharedMaterial=complete?ash:crystal;
                if(dungeonVolumes[station]!=null)dungeonVolumes[station].SetActive(!complete);
            }
            foreach(var gate in dungeonGates)gate.SetActive(mask!=7);
        }
        void BakeDungeonNavigation()
        {
            Physics.SyncTransforms();var sources=new List<NavMeshBuildSource>();
            foreach(var collider in GetComponentsInChildren<Collider>())
            {
                if(!collider.enabled||collider.isTrigger||collider.name=="Sello de la camara final")continue;
                if(collider is MeshCollider mesh)sources.Add(new NavMeshBuildSource{shape=NavMeshBuildSourceShape.Mesh,sourceObject=mesh.sharedMesh,transform=mesh.transform.localToWorldMatrix});
                else if(collider is BoxCollider box)sources.Add(new NavMeshBuildSource{shape=NavMeshBuildSourceShape.Box,size=box.size,transform=box.transform.localToWorldMatrix*Matrix4x4.Translate(box.center)});
            }
            nav=NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByIndex(0),sources,
                new Bounds(transform.position+new Vector3(0,10,76),new Vector3(200,70,210)),Vector3.zero,Quaternion.identity);
            if(nav==null)throw new System.InvalidOperationException("Interior navigation failed");
            navInstance=NavMesh.AddNavMeshData(nav);
        }
    }
}
