using System.Collections.Generic;
using UnityEngine;

namespace Edrath.Ignaroth
{
    public sealed partial class IgnarothLandscape
    {
        // Render-only landforms taper into the existing collision terrain outside the routes.
        void BuildVolcanicLandmarks()
        {
            var texture = Resources.Load<Texture2D>("Ignaroth/BasaltDetail");
            foreach (var material in materials)
                if (material.HasProperty("_BasaltDetail")) material.SetTexture("_BasaltDetail", texture);

            BuildCrater(new Vector3(132, 0, 390), 48, 39, "Volcan de la Caldera");
            BuildCrater(new Vector3(14, 0, 248), 37, 28, "Cono de escoria central");
            for (int river = 0; river < 2; river++) BuildLavaRiver(river);
            BuildLavaFields();
            BuildSectorApproaches();
            DressLandmarkDetails();
        }

        void BuildLavaFields()
        {
            var molten=Surface("Lava de las cuencas",new Color(.09f,.025f,.012f),1);
            molten.SetFloat("_River",1);
            molten.SetTexture("_Scoria",Resources.Load<Texture2D>("Ignaroth/Scoria"));
            molten.SetTexture("_BasaltDetail",Resources.Load<Texture2D>("Ignaroth/BasaltDetail"));
            var centres=new[]{new Vector3(-25,0,65),new Vector3(22,0,50),
                new Vector3(-133,0,84),new Vector3(-86,0,282),new Vector3(30,0,225),
                new Vector3(155,0,191),new Vector3(80,0,335),new Vector3(-145,0,325)};
            for(int i=0;i<centres.Length;i++)
                LavaPatch("Poza de lava "+i,centres[i],new Vector2(10+i%3*2,7+i%2*3),
                    i*37,molten,i);
            for(int route=0;route<IgnarothLayout.Routes.Length;route++)
            {
                var path=IgnarothLayout.Routes[route];
                for(int segment=1;segment<path.Length;segment++)
                {
                    var a=IgnarothLayout.FromUV(path[segment-1]);
                    var b=IgnarothLayout.FromUV(path[segment]);
                    var forward=(b-a).normalized;
                    var side=Vector3.Cross(Vector3.up,forward);
                    var centre=Vector3.Lerp(a,b,.55f)+side*(segment%2==0?12:-12);
                    LavaPatch("Fisura de lava "+route+"-"+segment,centre,new Vector2(3.5f,11),
                        Quaternion.LookRotation(forward).eulerAngles.y,molten,route*31+segment);
                }
            }
        }

        void LavaPatch(string title,Vector3 centre,Vector2 size,float yaw,Material material,int seed)
        {
            const int rings=10,sides=48;
            var vertices=new Vector3[(rings+1)*(sides+1)];
            var colors=new Color[vertices.Length];
            var triangles=new List<int>();
            var turn=Quaternion.Euler(0,yaw,0);
            for(int ring=0;ring<=rings;ring++)
            {
                float radius=ring/(float)rings;
                for(int side=0;side<=sides;side++)
                {
                    float angle=side*Mathf.PI*2/sides;
                    float irregular=1+.14f*Mathf.Sin(angle*5+seed)+.08f*Mathf.Sin(angle*9-seed);
                    var p=centre+turn*new Vector3(Mathf.Cos(angle)*size.x,0,
                        Mathf.Sin(angle)*size.y)*radius*irregular;
                    p=IgnarothLayout.Ground(p)+Vector3.up*.09f;
                    int index=ring*(sides+1)+side;
                    vertices[index]=p;
                    float clear=Mathf.SmoothStep(0,1,Mathf.InverseLerp(5,9,IgnarothLayout.RoadDistance(p)));
                    clear*=Mathf.SmoothStep(0,1,Mathf.InverseLerp(41,49,
                        Vector3.ProjectOnPlane(p-IgnarothLayout.Refuge,Vector3.up).magnitude));
                    for(int site=0;site<4;site++)
                        clear*=Mathf.SmoothStep(0,1,Mathf.InverseLerp(5,10,
                            Vector3.ProjectOnPlane(p-IgnarothLayout.Mouth(site),Vector3.up).magnitude));
                    if(!Inside(IgnarothLayout.ToUV(p))) clear=0;
                    float cooledEdge=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.68f,1,radius));
                    colors[index]=new Color(0,0,clear*(1-cooledEdge),1);
                    if(ring==rings || side==sides) continue;
                    int next=index+sides+1;
                    triangles.AddRange(new[]{index,index+1,next,index+1,next+1,next});
                }
            }
            MeshObject(title,vertices,triangles.ToArray(),material,false)
                .GetComponent<MeshFilter>().sharedMesh.colors=colors;
        }

        void DressLandmarkDetails()
        {
            for(int site=0;site<4;site++)
            {
                var mouth=IgnarothLayout.Mouth(site);
                var path=IgnarothLayout.Routes[site+1];
                var forward=Vector3.ProjectOnPlane(mouth-IgnarothLayout.FromUV(path[path.Length-2]),
                    Vector3.up).normalized;
                var right=Vector3.Cross(Vector3.up,forward);
                var centre=mouth-forward*23+right*9;
                for(int piece=0;piece<7;piece++)
                {
                    float angle=piece*2.4f+site;
                    var p=IgnarothLayout.Ground(centre+new Vector3(Mathf.Cos(angle)*2.7f,0,
                        Mathf.Sin(angle)*2.7f));
                    if(IgnarothLayout.RoadDistance(p)<6.5f) continue;
                    float height=.9f+(piece%3)*.65f;
                    Shard("Cristal de obsidiana",p-Vector3.up*.18f,
                        new Vector3(.65f,height,1),iron,piece*43+site);
                    if(site>=2)
                        Shard("Nucleo mineral incandescente",p+Vector3.up*.18f,
                            new Vector3(.18f,height*.6f,.25f),crystal,piece*47+site);
                }
                var beacon=IgnarothLayout.Ground(mouth-forward*12-right*5.5f);
                Lathe("Baliza del sector",beacon,iron,8,new Vector2(.7f,-.4f),
                    new Vector2(.6f,.3f),new Vector2(.28f,1.3f),new Vector2(.65f,1.6f),
                    new Vector2(.52f,1.8f));
                Shard("Brasa de la baliza",beacon+Vector3.up*1.7f,
                    new Vector3(.65f,.65f,.65f),lava,site*83);
                var lamp=new GameObject("Luz de aproximacion");
                lamp.transform.SetParent(transform,false);
                lamp.transform.localPosition=beacon+Vector3.up*2;
                var light=lamp.AddComponent<Light>();
                light.type=LightType.Point;
                light.color=new Color(1,.34f,.08f);
                light.range=9;
                light.intensity=2;
                light.shadows=LightShadows.None;
            }
        }

        void BuildSectorApproaches()
        {
            for(int site=0;site<4;site++)
            {
                var mouth=IgnarothLayout.Mouth(site);
                var path=IgnarothLayout.Routes[site+1];
                var previous=IgnarothLayout.FromUV(path[path.Length-2]);
                var forward=Vector3.ProjectOnPlane(mouth-previous,Vector3.up).normalized;
                var right=Vector3.Cross(Vector3.up,forward);
                var rotation=Quaternion.LookRotation(forward);
                for(int bay=0;bay<5;bay++)
                {
                    var axis=mouth-forward*(8+bay*3.2f);
                    if(site==0)
                    {
                        var sleeper=Box("Traviesa de la aproximacion minera",IgnarothLayout.Ground(axis),
                            new Vector3(2.7f,.10f,.34f),kitMaterials[1],false);
                        sleeper.transform.localRotation=rotation;
                        foreach(int side in new[]{-1,1})
                            Beam("Carril hacia la mina",IgnarothLayout.Ground(axis+right*side*.85f)+Vector3.up*.12f,
                                IgnarothLayout.Ground(axis+forward*3.2f+right*side*.85f)+Vector3.up*.12f,
                                .11f,.12f,iron);
                    }
                    foreach(int side in new[]{-1,1})
                    {
                        var verge=IgnarothLayout.Ground(axis+right*side*(7.8f+bay*.65f));
                        if(IgnarothLayout.RoadDistance(verge)<5.5f) continue;
                        if(site==0)
                            Shard("Veta de carbon expuesta",verge-Vector3.up*.4f,
                                new Vector3(4.5f,2+bay*.2f,3),iron,bay*11+side);
                        else if(site==1)
                            Shard("Aguja de obsidiana del bastion",verge-Vector3.up*.5f,
                                new Vector3(2.5f,5+bay*.7f,2.8f),iron,bay*17+side);
                        else if(site==2 && bay%2==0)
                        {
                            Lathe("Crisol de escoria de la forja",verge,rock,12,
                                new Vector2(1.6f,-.6f),new Vector2(1.9f,1.1f),
                                new Vector2(1.6f,1.4f),new Vector2(1.1f,1.2f));
                            Shard("Escoria al rojo",verge+Vector3.up*.7f,
                                new Vector3(2.4f,.6f,2.4f),crystal,bay*23+side);
                            Beam("Conducto de fundicion",verge+Vector3.up*.4f,
                                verge-right*side*2.5f+Vector3.up*.6f,.36f,.36f,kitMaterials[1]);
                        }
                        else if(site==3)
                        {
                            Shard("Diente de la caldera",verge-Vector3.up*.4f,
                                new Vector3(2.8f,4+bay*.4f,2.7f),rock,bay*29+side);
                            Shard("Inclusion termica",verge+Vector3.up*.7f,
                                new Vector3(.4f,2.2f,.4f),crystal,bay*31+side);
                        }
                    }
                }
            }
        }

        void BuildCrater(Vector3 centre, float radius, float height, string title)
        {
            const int rings = 24, sides = 96;
            var vertices = new Vector3[(rings + 1) * (sides + 1)];
            var colors = new Color[vertices.Length];
            var triangles = new List<int>();
            for (int ring = 0; ring <= rings; ring++)
            {
                float distance = radius * ring / rings;
                float profile = Mathf.Exp(-Mathf.Pow((distance / radius - .47f) / .24f, 2));
                for (int side = 0; side <= sides; side++)
                {
                    float angle = side * Mathf.PI * 2 / sides;
                    var p = centre + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * distance;
                    float clearance = Mathf.SmoothStep(0, 1,
                        Mathf.InverseLerp(13, 31, IgnarothLayout.RoadDistance(p)));
                    for (int site = 0; site < 4; site++)
                        clearance *= Mathf.SmoothStep(0, 1,
                            Mathf.InverseLerp(23, 40, Vector3.Distance(p, IgnarothLayout.Mouth(site))));
                    float broken = .85f + .10f * Mathf.Sin(angle * 7) + .05f * Mathf.Sin(angle * 13);
                    int index = ring * (sides + 1) + side;
                    p.y = IgnarothLayout.Height(p.x, p.z) + .025f + height * profile * broken * clearance;
                    vertices[index] = p;
                    colors[index] = new Color(0, ring < 5 ? clearance * (1 - ring / 5f) : 0, 0, 1);
                    if (ring == rings || side == sides) continue;
                    int next = index + sides + 1;
                    triangles.AddRange(new[] { index, index + 1, next, index + 1, next + 1, next });
                }
            }
            var surface = Surface(title, new Color(.12f, .085f, .07f));
            surface.SetFloat("_Terrain", 1);
            surface.SetTexture("_Scoria", Resources.Load<Texture2D>("Ignaroth/Scoria"));
            surface.SetTexture("_BasaltDetail", Resources.Load<Texture2D>("Ignaroth/BasaltDetail"));
            MeshObject(title, vertices, triangles.ToArray(), surface, false)
                .GetComponent<MeshFilter>().sharedMesh.colors = colors;
        }

        void BuildLavaRiver(int river)
        {
            const int steps = 120, across = 8;
            var vertices = new Vector3[(steps + 1) * (across + 1)];
            var colors = new Color[vertices.Length];
            var triangles = new List<int>();
            for (int step = 0; step <= steps; step++)
            {
                float t = step / (float)steps;
                float z = river == 0 ? Mathf.Lerp(212, 360, t) : Mathf.Lerp(248, 309, t);
                float x = river == 0 ? 157 + 6 * Mathf.Sin(t * 9) - 24 * t * t * t
                    : Mathf.Lerp(-65, -118, t) + 8 * Mathf.Sin(t * Mathf.PI * 2);
                float width = 5 + 1.5f * Mathf.Sin(t * 19 + river);
                float bed = IgnarothLayout.Height(x, z);
                for (int band = 0; band <= across; band++)
                {
                    float edge = band / (float)across * 2 - 1;
                    var p = new Vector3(x + edge * width, 0, z);
                    // The molten surface stays low in the channel as the banks climb.
                    float bank = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.55f, 1, Mathf.Abs(edge)));
                    p.y = Mathf.Min(IgnarothLayout.Height(p.x, p.z), bed + bank * .65f) + .12f;
                    int index = step * (across + 1) + band;
                    vertices[index] = p;
                    float clearance = Mathf.SmoothStep(0, 1,
                        Mathf.InverseLerp(10, 18, IgnarothLayout.RoadDistance(p)));
                    colors[index] = new Color(0, 0, (1 - Mathf.Pow(Mathf.Abs(edge), 3)) * clearance, 1);
                    if (step == steps || band == across) continue;
                    int next = index + across + 1;
                    triangles.AddRange(new[] { index, next, index + 1, index + 1, next, next + 1 });
                }
                if(step%6!=0) continue;
                foreach(int side in new[]{-1,1})
                {
                    var shore = IgnarothLayout.Ground(new Vector3(x+side*(width+.8f),0,z));
                    if(IgnarothLayout.RoadDistance(shore)<12) continue;
                    Shard("Talud de lava enfriada",shore-Vector3.up*.35f,
                        new Vector3(2.8f+Mathf.Sin(step)*.7f,1.4f,4.6f),rock,step+river*151+side);
                }
            }
            var surface = Surface("Lava encauzada " + river, new Color(.07f, .035f, .025f), 1);
            surface.SetFloat("_River", 1);
            surface.SetTexture("_Scoria", Resources.Load<Texture2D>("Ignaroth/Scoria"));
            surface.SetTexture("_BasaltDetail", Resources.Load<Texture2D>("Ignaroth/BasaltDetail"));
            MeshObject("Rio de lava " + river, vertices, triangles.ToArray(), surface, false)
                .GetComponent<MeshFilter>().sharedMesh.colors = colors;
        }
    }
}
