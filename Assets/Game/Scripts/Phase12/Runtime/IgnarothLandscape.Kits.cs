using UnityEngine;

namespace Edrath.Ignaroth
{
    public sealed partial class IgnarothLandscape
    {
        // A layout entry names a piece, a local position, its scale and rotation.
        // Sites are resolved from the atlas, so their props travel with the sector.
        void InstallLandscapeKits()
        {
            var mine=IgnarothLayout.Mouth(0);
            var bastion=IgnarothLayout.Mouth(1);
            var forge=IgnarothLayout.Mouth(2);
            var caldera=IgnarothLayout.Mouth(3);
            var city=IgnarothLayout.Refuge;
            foreach(string kit in new[]{"Geologia","Rocas","Ruinas","Geotermia","Detalles"})
            {
                string path="Ignaroth/RegionalKits/"+kit+"/";
                var texture=Resources.Load<Texture2D>(path+"Albedo");
                if(texture==null) continue;
                var surface=new Material(Shader.Find("Universal Render Pipeline/Lit"));
                surface.SetTexture("_BaseMap",texture);
                surface.SetTexture("_BumpMap",Resources.Load<Texture2D>(path+"Normal"));
                surface.EnableKeyword("_NORMALMAP");
                surface.SetTexture("_MetallicGlossMap",Resources.Load<Texture2D>(path+"MetalSmooth"));
                surface.EnableKeyword("_METALLICSPECGLOSSMAP");
                surface.SetFloat("_Smoothness",kit=="Geotermia"?.43f:.23f);
                surface.enableInstancing=true;
                materials.Add(surface);
                var models=new GameObject[4];
                for(int idx=0;idx<4;idx++) models[idx]=Resources.Load<GameObject>(path+kit+idx);
                var sector=new GameObject("Conjunto - "+kit);
                sector.transform.SetParent(transform,false);
                void Set(int index,Vector3 at,float x,float z,float scale,float yaw)
                {
                    var p=at+new Vector3(x,0,z);
                    if(models[index]==null || !Inside(IgnarothLayout.ToUV(p)))return;
                    var obj=Instantiate(models[index],sector.transform,false);
                    obj.transform.localScale*=scale;
                    obj.transform.localRotation=Quaternion.Euler(0,yaw,0)*obj.transform.localRotation;
                    var renderers=obj.GetComponentsInChildren<MeshRenderer>();
                    var bounds=renderers[0].bounds;
                    foreach(var r in renderers){r.sharedMaterial=surface;bounds.Encapsulate(r.bounds);}
                    var pivot=transform.InverseTransformPoint(new Vector3(bounds.center.x,bounds.min.y,bounds.center.z));
                    float embed=.08f*scale;
                    if(kit=="Geologia" || kit=="Ruinas")
                    {
                        // A broad outcrop must meet the lowest side of its footprint.
                        float low=IgnarothLayout.Ground(p).y;
                        for(int sample=0;sample<16;sample++)
                        {
                            float angle=sample*Mathf.PI*2/16;
                            var offset=new Vector3(Mathf.Cos(angle)*bounds.extents.x,0,
                                Mathf.Sin(angle)*bounds.extents.z)*.88f;
                            low=Mathf.Min(low,IgnarothLayout.Ground(p+offset).y);
                        }
                        float drop=IgnarothLayout.Ground(p).y-low;
                        embed+=kit=="Geologia"?drop:Mathf.Min(bounds.size.y*.32f,drop);
                    }
                    obj.transform.localPosition=IgnarothLayout.Ground(p)-pivot-Vector3.up*embed;
                    if(kit=="Geologia" && IgnarothLayout.RoadDistance(p)>bounds.extents.magnitude+3)
                    {
                        var core=new GameObject("Núcleo rocoso");
                        core.transform.SetParent(sector.transform,false);
                        core.transform.localPosition=IgnarothLayout.Ground(p)
                            +Vector3.up*(bounds.size.y*.27f-embed);
                        core.AddComponent<BoxCollider>().size=Vector3.Scale(bounds.size,new Vector3(.64f,.54f,.66f));
                    }
                    var lod=obj.AddComponent<LODGroup>();
                    lod.SetLODs(new[]{new LOD(.014f,renderers)});
                    lod.RecalculateBounds();
                }
                if(kit=="Geologia")
                {
                    Set(0,mine,-17,19,1.6f,28);Set(0,mine,27,20,.94f,-41);
                    Set(1,caldera,22,-6,1.3f,17);Set(1,caldera,-24,23,1.9f,-53);
                    Set(2,forge,-21,8,1.2f,56);Set(2,city,32,34,.65f,-81);
                    Set(3,bastion,21,7,1.2f,24);Set(3,bastion,-27,24,1.5f,-49);
                }
                else if(kit=="Rocas")
                {
                    for(int route=0;route<IgnarothLayout.Routes.Length;route++)
                    {
                        var pathUV=IgnarothLayout.Routes[route];
                        for(int j=1;j<pathUV.Length;j++)
                        {
                            var a=IgnarothLayout.FromUV(pathUV[j-1]);
                            var b=IgnarothLayout.FromUV(pathUV[j]);
                            var side=Vector3.Cross(Vector3.up,(b-a).normalized);
                            for(int k=0;k<3;k++)
                            {
                                var p=Vector3.Lerp(a,b,.28f+k*.19f)+side*((j%2==0?1:-1)*(6.5f+k*2));
                                if(IgnarothLayout.RoadDistance(p)<6)continue;
                                if((p-bastion).sqrMagnitude<22*22 || (p-mine).sqrMagnitude<15*15)continue;
                                Set((route+j+k)%4,p,0,0,.75f+.25f*k,j*53+k*17);
                            }
                        }
                    }
                }
                else if(kit=="Ruinas")
                {
                    Set(0,bastion,-17,-12,1.2f,-15);Set(1,city,-18,18,.9f,62);
                    Set(2,forge,23,18,1.3f,74);Set(3,caldera,12,-8,1.25f,-28);
                    Set(2,IgnarothLayout.Vent(2),-13,6,.8f,9);
                    Set(1,mine,-12,-7,.62f,32);
                    Set(3,mine,14,-5,.62f,-16);
                    Set(0,bastion,15,-7,.78f,148);
                    Set(3,bastion,-14,-9,.64f,24);
                    Set(1,forge,16,-9,.7f,-35);
                    Set(3,forge,-13,-12,.58f,81);
                    Set(0,caldera,-17,-14,.65f,21);
                    Set(3,caldera,18,-18,.75f,-42);
                }
                else if(kit=="Geotermia")
                {
                    for(int j=0;j<3;j++)
                    {
                        var vent=IgnarothLayout.Vent(j);
                        Set(0,vent,3,2,1.1f,j*39);Set(1,vent,-2,2,1,j*23);
                        Set(2,vent,7,-2,.8f,j*42);Set(3,vent,-4,-2,1.2f,j*67);
                    }
                }
                else
                {
                    Set(0,mine,-8,1,1.4f,35);Set(3,mine,8,-3,1.6f,-27);
                    Set(1,forge,-7,-2,1.6f,72);Set(2,forge,8,2,1.4f,-15);
                    Set(0,city,13,7,.9f,55);Set(2,city,-8,-7,.8f,-21);
                    // Small work yards connect the town to the extraction and forging sites.
                    Set(0,city,16,-4,.64f,21);
                    Set(2,city,20,-4,.64f,83);
                    Set(3,city,23,0,.64f,-14);
                    Set(1,forge,-11,-8,.72f,43);
                    Set(0,mine,11,-13,.68f,68);
                    Set(3,mine,15,-11,.66f,-52);
                }
                if(kit!="Rocas") continue;
                var random=new System.Random(12523);
                for(int site=0;site<4;site++)
                {
                    var mouth=IgnarothLayout.Mouth(site);
                    for(int cluster=0;cluster<3;cluster++)
                    {
                        var centre=mouth+new Vector3(cluster%2==0?-10:12,0,-10-cluster*10);
                        for(int piece=0;piece<5;piece++)
                        {
                            var p=centre+new Vector3((float)random.NextDouble()*5-2.5f,0,
                                (float)random.NextDouble()*5-2.5f);
                            if(IgnarothLayout.RoadDistance(p)<6.5f || (p-mouth).sqrMagnitude<64) continue;
                            Set((site+piece)%4,p,0,0,.27f+.06f*piece,random.Next(360));
                        }
                    }
                }
            }
        }
    }
}
