using System;
using UnityEngine;

namespace Edrath.Ignaroth
{
    public sealed partial class IgnarothLandscape
    {
        // All dimensions are local campaign metres. The facade fronts face the approach from the south.
        void ScatterGeology()
        {
            var random = new System.Random(12407);
            for (int cluster = 0; cluster < 76; cluster++)
            {
                var centre = IgnarothLayout.FromUV(new Vector2((float)random.NextDouble(), (float)random.NextDouble()));
                for (int i = 0; i < 4; i++)
                {
                    var p = centre + new Vector3(random.Next(-8,9), 0, random.Next(-8,9));
                    if (!Inside(IgnarothLayout.ToUV(p)) || IgnarothLayout.RoadDistance(p)<12) continue;
                    if (Vector3.ProjectOnPlane(p-IgnarothLayout.Refuge,Vector3.up).sqrMagnitude<45*45) continue;
                    float size = random.Next(2,8);
                    bool glass = p.x > 55 && p.z > 140;
                    Shard(glass ? "Fractura de vidrio" : "Estrato erosionado", IgnarothLayout.Ground(p),
                        new Vector3(size,glass ? size*2 : size*.8f,size*1.5f),glass ? iron : rock,cluster*4+i);
                }
            }
        }

        GameObject Beam(string title,Vector3 a,Vector3 b,float width,float depth,Material mat)
        {
            var piece=Box(title,(a+b)*.5f,new Vector3(width,(b-a).magnitude,depth),mat,false);
            piece.transform.localRotation=Quaternion.FromToRotation(Vector3.up,(b-a).normalized);
            return piece;
        }

        // Profiles in radius/height pairs allow open chimney mouths, oversailing eaves and tapered kilns.
        void Lathe(string title,Vector3 basePoint,Material mat,int sides,params Vector2[] profile)
        {
            var vertices=new Vector3[sides*profile.Length];
            var indices=new int[(profile.Length-1)*sides*6];
            int t=0;
            for(int ring=0;ring<profile.Length;ring++)
                for(int j=0;j<sides;j++)
                {
                    float angle=j*2*Mathf.PI/sides;
                    int a=ring*sides+j;
                    vertices[a]=new Vector3(Mathf.Cos(angle)*profile[ring].x,profile[ring].y,Mathf.Sin(angle)*profile[ring].x);
                    if(ring+1==profile.Length) continue;
                    int b=ring*sides+(j+1)%sides;
                    indices[t++]=a;indices[t++]=a+sides;indices[t++]=b;
                    indices[t++]=b;indices[t++]=a+sides;indices[t++]=b+sides;
                }
            MeshObject(title,vertices,indices,mat,false).transform.localPosition=basePoint;
        }

        void Vault(string title,Vector3 p,float radius,float spring,float depth,Material stone)
        {
            const int blocks=13;
            for(int i=0;i<blocks;i++)
            {
                float a=(i+.5f)*Mathf.PI/blocks;
                var block=Box(title,p+new Vector3(Mathf.Cos(a)*radius,spring+Mathf.Sin(a)*radius,0),
                    new Vector3(radius*Mathf.PI/blocks+.08f,1.25f,depth),stone,false);
                block.transform.localRotation=Quaternion.Euler(0,0,a*Mathf.Rad2Deg-90);
            }
            foreach(int side in new[]{-1,1})
                Box(title,p+new Vector3(side*radius,spring*.5f,0),new Vector3(1.4f,spring,depth),stone,false);
        }

        void BuildDistricts()
        {
            var refuge=IgnarothLayout.Refuge;
            BuildSettlement(refuge,false);
            BuildSettlement(IgnarothLayout.Ground(IgnarothLayout.FromUV(new Vector2(.52f,.63f))),true);
            BuildCauseway();
            if (PlaceStudioFacades()) return;
            var mine=IgnarothLayout.Mouth(0);
            for(int i=0;i<4;i++)
                Vault("Galería de extracción",mine+Vector3.forward*(5+i*3.5f),4.4f,3,1.8f,kitMaterials[1]);
            var hoist=IgnarothLayout.Ground(mine+new Vector3(10,0,8));
            foreach(int side in new[]{-1,1})
            {
                var foot=hoist+Vector3.right*side*3;
                Beam("Pata del castillete",foot,hoist+new Vector3(side*1.5f,13,1),.6f,.7f,kitMaterials[1]);
                Beam("Arriostramiento",foot+Vector3.up*3,hoist+new Vector3(-side*2,10,1),.32f,.4f,iron);
            }
            Place(1,hoist,1.8f,12);
            var bastion=IgnarothLayout.Mouth(1);
            foreach(int side in new[]{-1,1})
            {
                var tower=IgnarothLayout.Ground(bastion+new Vector3(side*8,0,12));
                Lathe("Torre de vidrio negro",tower,iron,5,new Vector2(5,-2),new Vector2(4,10),new Vector2(4.6f,11),new Vector2(2.8f,15),new Vector2(.05f,21));
                Beam("Arco apuntado",bastion+new Vector3(side*5,4,8),bastion+new Vector3(0,12,8),1.6f,3,iron);
            }
            var forge=IgnarothLayout.Mouth(2);
            Vault("Atrio de fundición",forge+Vector3.forward*7,4.2f,3,5,kitMaterials[1]);
            for(int i=0;i<3;i++)
            {
                var p=IgnarothLayout.Ground(forge+new Vector3(i==1?0:(i-1)*11,0,i==1?21:13));
                Lathe("Horno de ladrillo refractario",p,kitMaterials[1],18,new Vector2(4.6f,-2),new Vector2(4.8f,3),new Vector2(4.4f,5),new Vector2(3.4f,7),new Vector2(1.6f,8.5f),new Vector2(1.2f,14+i),new Vector2(1.55f,15+i),new Vector2(.95f,15+i));
                Box("Boca incandescente",p+new Vector3(0,2,-4.65f),new Vector3(1.5f,1.4f,.22f),lava,false);
            }
            var seal=IgnarothLayout.Mouth(3)+Vector3.forward*11;
            var wheel=seal+Vector3.up*6;
            for(int i=0;i<24;i++)
            {
                float a=i*Mathf.PI/12,b=(i+1)*Mathf.PI/12;
                Vector3 u=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0),v=new Vector3(Mathf.Cos(b),Mathf.Sin(b),0);
                Beam("Anillo del sello",wheel+u*5.6f,wheel+v*5.6f,1.6f,2,kitMaterials[1]);
                Beam("Inscripción térmica",wheel+u*5.2f-Vector3.forward*1.05f,wheel+v*5.2f-Vector3.forward*1.05f,.22f,.2f,crystal);
            }
            foreach(int side in new[]{-1,1})
            {
                var p=seal+Vector3.right*side*11;
                Beam("Cuerno exterior",p,p+new Vector3(side*2,9,1),3,4,iron);
                Beam("Cuerno curvado",p+new Vector3(side*2,9,1),p+new Vector3(-side*3,16,2),1.9f,2.6f,iron);
            }
        }

        bool PlaceStudioFacades()
        {
            const string folder = "Ignaroth/StudioFacades/";
            string[] names = { "Mine","Bastion","Forge","Seal" };
            var models = Array.ConvertAll(names,name => Resources.Load<GameObject>(folder+name));
            if(Array.Exists(models,model => model==null)) return false;
            var surface=new Material(Shader.Find("Universal Render Pipeline/Lit"));
            surface.SetTexture("_BaseMap",Resources.Load<Texture2D>(folder+"model_basecolor"));
            surface.SetTexture("_BumpMap",Resources.Load<Texture2D>(folder+"model_normal"));
            surface.EnableKeyword("_NORMALMAP");
            surface.SetTexture("_MetallicGlossMap",Resources.Load<Texture2D>(folder+"MetalSmooth"));
            surface.EnableKeyword("_METALLICSPECGLOSSMAP");
            surface.SetFloat("_Smoothness",.78f);
            materials.Add(surface);
            for(int i=0;i<models.Length;i++)
            {
                var facade=Instantiate(models[i],transform,false);
                facade.name="Fachada - "+names[i];
                var mouth=IgnarothLayout.Mouth(i);
                var renderers=facade.GetComponentsInChildren<MeshRenderer>();
                var size=renderers[0].bounds;
                foreach(var renderer in renderers){size.Encapsulate(renderer.bounds);renderer.sharedMaterial=surface;}
                var frontPivot=transform.InverseTransformPoint(new Vector3(size.center.x,size.min.y,size.min.z));
                facade.transform.localPosition=mouth+Vector3.forward*3.5f-frontPivot-Vector3.up*.65f;
                var footing=mouth+Vector3.forward*(3.5f+size.extents.z);
                Box("Cimiento de fachada",footing-Vector3.up*1.8f,
                    new Vector3(size.size.x*.83f,3.4f,size.size.z*.78f),rock,false);
                // The accessible sill remains in front of the inspection point. The back
                // and sides have simple physical walls until interiors enter production.
                var rear=footing+Vector3.forward*size.extents.z*.65f;
                var wall=new GameObject("Fondo del acceso");
                wall.transform.SetParent(transform,false);
                wall.transform.localPosition=rear+Vector3.up*2;
                wall.AddComponent<BoxCollider>().size=new Vector3(size.size.x*.68f,5,1.4f);
            }
            return true;
        }

        void BuildSettlement(Vector3 hub,bool outpost)
        {
            if(!outpost)
            {
                BuildTownWalls(hub);
                foreach(int side in new[]{-1,1})
                {
                    var gate=IgnarothLayout.Ground(hub+new Vector3(side*5.7f,0,-26));
                    Lathe("Baliza de llegada",gate,iron,7,new Vector2(1.5f,-1),new Vector2(1.4f,1),
                        new Vector2(.7f,3.8f),new Vector2(1.1f,4.25f),new Vector2(.85f,4.55f));
                    Lathe("Copa encendida",gate,lava,9,new Vector2(.8f,4.3f),new Vector2(.66f,4.8f),new Vector2(.01f,5.05f));
                    var beacon=new GameObject("Luz del refugio");
                    beacon.transform.SetParent(transform,false);
                    beacon.transform.localPosition=gate+Vector3.up*4.8f;
                    var light=beacon.AddComponent<Light>();
                    light.type=LightType.Point;light.color=new Color(1,.47f,.19f);
                    light.range=13;light.intensity=2.2f;light.shadows=LightShadows.None;
                }
            }
            Vector2[] plots=outpost ? new[]{new Vector2(-14,8),new Vector2(9,-15)} :
                new[]{new Vector2(-17,-14),new Vector2(16,-13),new Vector2(19,13),new Vector2(-27,21),new Vector2(29,22),new Vector2(-33,-16)};
            for(int i=0;i<plots.Length;i++)
            {
                var p=IgnarothLayout.Ground(hub+new Vector3(plots[i].x,0,plots[i].y));
                float r=i%3==0?4.3f:3.1f;
                Lathe("Albergue de basalto",p,ash,10,new Vector2(r+.4f,-3),new Vector2(r+.4f,.4f),new Vector2(r,1),new Vector2(r,4.1f));
                Lathe("Cubierta de escoria",p,iron,10,new Vector2(r+.7f,3.9f),new Vector2(r+.7f,4.25f),new Vector2(r*.65f,5.7f),new Vector2(.05f,6.4f));
                var door=p+Vector3.back*r;
                Box("Umbral de piedra",door+Vector3.up*1.3f,new Vector3(1.65f,2.6f,.22f),rock,false);
                Box("Tragaluz ámbar",door+new Vector3(0,2.75f,-.12f),new Vector3(1.3f,.26f,.15f),crystal,false);
                var start=IgnarothLayout.Ground(door-Vector3.forward);
                var end=IgnarothLayout.Ground(hub+Vector3.back*(outpost?3:7));
                int stones=Mathf.CeilToInt(Vector3.Distance(start,end)/1.4f);
                var yaw=Quaternion.LookRotation((end-start).normalized).eulerAngles.y;
                for(int j=0;j<stones;j++)
                {
                    var slab=IgnarothLayout.Ground(Vector3.Lerp(start,end,(j+.5f)/stones));
                    var step=Box("Losa del barrio",slab-Vector3.up*.04f,
                        new Vector3(1.6f+.16f*Mathf.Sin(j),.13f,1.25f),rock,false);
                    step.transform.localRotation=Quaternion.Euler(0,yaw+3*Mathf.Sin(i+j),0);
                }
                // Static wall proxy stays within the rendered walls, clear of regional roads.
                if(IgnarothLayout.RoadDistance(p)>r+2)
                {
                    var proxy=new GameObject("Muro del albergue");
                    proxy.transform.SetParent(transform,false);
                    proxy.transform.localPosition=p+Vector3.up*2;
                    proxy.AddComponent<BoxCollider>().size=new Vector3(r*1.5f,4,r*1.5f);
                }
            }
        }

        void BuildTownWalls(Vector3 hub)
        {
            // Break the enclosing curtain at each actual road, including the western
            // mine track, and step the masonry down to the natural ground.
            const int bays=48;
            Vector3 Ring(int k)
            {
                float a=k*2*Mathf.PI/bays;
                return IgnarothLayout.Ground(hub+new Vector3(38*Mathf.Cos(a),0,30*Mathf.Sin(a)));
            }
            for(int k=0;k<bays;k++)
            {
                var a=Ring(k);var b=Ring(k+1);var midpoint=(a+b)*.5f;
                if(IgnarothLayout.RoadDistance(midpoint)<7) continue;
                var along=b-a;
                var facing=Quaternion.LookRotation(Vector3.ProjectOnPlane(along,Vector3.up));
                float bottom=Mathf.Min(a.y,b.y)-1.5f,top=Mathf.Max(a.y,b.y)+3;
                midpoint.y=(bottom+top)*.5f;
                var curtain=Box("Muralla sobre el escarpe",midpoint,new Vector3(1.15f,top-bottom,along.magnitude+.18f),ash);
                curtain.transform.localRotation=facing;
                var cap=Box("Cornisa de la muralla",new Vector3(midpoint.x,top,midpoint.z),
                    new Vector3(1.5f,.32f,along.magnitude+.25f),rock,false);
                cap.transform.localRotation=facing;
                if(k%4!=0)continue;
                Lathe("Atalaya escalonada",a,rock,8,new Vector2(2.1f,-2),new Vector2(1.85f,4.6f),
                    new Vector2(2.25f,4.9f),new Vector2(2.2f,5.5f),new Vector2(1.55f,5.5f));
            }
            Vector2[] sheds={ new Vector2(-28,-8),new Vector2(-21,-23),new Vector2(23,-21),
                new Vector2(28,-12),new Vector2(9,16),new Vector2(5,22),new Vector2(24,5) };
            for(int i=0;i<sheds.Length;i++)
            {
                var p=IgnarothLayout.Ground(hub+new Vector3(sheds[i].x,0,sheds[i].y));
                if(IgnarothLayout.RoadDistance(p)<4.8f)continue;
                float h=3.2f+(i%3)*.55f;
                Box("Taller de mampostería",p+Vector3.up*(h*.5f-.6f),new Vector3(4.4f,h+1.2f,4.6f),ash);
                for(int side=-1;side<=1;side+=2)
                {
                    var roof=Box("Teja volcánica",p+new Vector3(side*1.2f,h+.45f,0),
                        new Vector3(2.8f,.22f,5.2f),iron,false);
                    roof.transform.localRotation=Quaternion.Euler(0,0,-side*25);
                }
                Box("Ventana de taller",p+new Vector3(.7f,1.7f,-2.32f),new Vector3(.7f,.9f,.06f),crystal,false);
            }
        }

        void BuildThermalPools()
        {
            var haze = new Material(Resources.Load<Shader>("Ignaroth/ThermalPlume"));
            materials.Add(haze);
            for(int i=0;i<IgnarothLayout.VentUV.Length;i++)
            {
                var p=IgnarothLayout.Vent(i);
                // Two crossing ribbons keep the rising distortion visible at grazing angles.
                for(int j=0;j<2;j++)
                {
                    var ribbon=MeshObject("Refracción térmica",
                        new[]{new Vector3(-1,0,0),new Vector3(1,0,0),new Vector3(-1.8f,4,0),new Vector3(1.8f,4,0)},
                        new[]{0,2,1,1,2,3},haze,false);
                    ribbon.transform.localPosition=p+Vector3.up*.2f;
                    ribbon.transform.localRotation=Quaternion.Euler(0,35+j*90,0);
                }
                var bubbles=new GameObject("Burbujas de magma");
                bubbles.transform.SetParent(transform,false);
                bubbles.transform.localPosition=p;
                var system=bubbles.AddComponent<ParticleSystem>();
                system.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                var main=system.main;
                main.startLifetime=.85f;
                main.startSpeed=0;
                main.startSize=new ParticleSystem.MinMaxCurve(.15f,.55f);
                main.maxParticles=16;
                var shape=system.shape;
                shape.shapeType=ParticleSystemShapeType.Circle;
                shape.rotation=new Vector3(90,0,0);
                shape.radius=2;
                var velocity=system.velocityOverLifetime;
                velocity.enabled=true;
                velocity.y=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,2,1,-2));
                velocity.x=velocity.z=new ParticleSystem.MinMaxCurve(0,AnimationCurve.Linear(0,0,1,0));
                var size=system.sizeOverLifetime;
                size.enabled=true;
                size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.EaseInOut(0,1,1,0));
                var renderer=bubbles.GetComponent<ParticleSystemRenderer>();
                renderer.renderMode=ParticleSystemRenderMode.Mesh;
                renderer.mesh=transform.Find("VentBasaltLip").GetComponent<MeshFilter>().sharedMesh;
                renderer.sharedMaterial=lava;
                system.Play();
                ventPlumes.Add(system);
            }
        }

        void BuildCauseway()
        {
            var centre=IgnarothLayout.BastionBridgeCentre;
            var forward=IgnarothLayout.BastionBridgeAxis;
            var right=Vector3.Cross(Vector3.up,forward);
            centre.y=1+centre.z*.012f;
            var turn=Quaternion.LookRotation(forward);
            var deck=Box("Puente de los baluartes",centre-Vector3.up*.2f,new Vector3(7,.5f,26),iron);
            deck.transform.localRotation=turn;
            for(int i=-2;i<=2;i++)
                foreach(int side in new[]{-1,1})
                {
                    var p=centre+forward*i*5+right*side*3.7f;
                    Box("Machón de basalto",p-Vector3.up*1.9f,new Vector3(.95f,6.4f,1.1f),rock,false).transform.localRotation=turn;
                    if(i<2) Beam("Pretil",p+Vector3.up,p+Vector3.up+forward*5,.45f,.62f,iron);
                }
            for(int i=-6;i<=6;i++)
            {
                var p=IgnarothLayout.Ground(centre+right*i*2.3f);
                Shard("Costra del cauce",p,new Vector3(6,.8f,7),lava,i+83);
            }
        }
    }
}
