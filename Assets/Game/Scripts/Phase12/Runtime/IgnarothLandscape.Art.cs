using System;
using System.Collections.Generic;
using UnityEngine;

namespace Edrath.Ignaroth
{
    public sealed partial class IgnarothLandscape
    {
        [Serializable] private sealed class Kit { public Part[] models; }
        [Serializable] private sealed class Part
        {
            public string name;
            public Vector3[] v;
            public int[] m0, m1, m2, m3;
        }

        private readonly List<ParticleSystem> ventPlumes = new List<ParticleSystem>();
        private Mesh[] silhouettes;
        private Material[] kitMaterials;

        private void DressRegion()
        {
            var kit = JsonUtility.FromJson<Kit>(Resources.Load<TextAsset>("Ignaroth/VolcanicKit").text);
            silhouettes = new Mesh[kit.models.Length];
            kitMaterials = new[] { rock, Surface("Oxidized machinery", new Color(.43f,.25f,.15f)),
                Surface("Fractured volcanic glass", new Color(.24f,.17f,.29f)), lava };
            for (int i = 0; i < kit.models.Length; i++)
            {
                var part = kit.models[i];
                var mesh = new Mesh { name = part.name, vertices = part.v, subMeshCount = 4 };
                var faces = new[] { part.m0, part.m1, part.m2, part.m3 };
                for (int m = 0; m < faces.Length; m++) mesh.SetTriangles(faces[m], m);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                meshes.Add(mesh);
                silhouettes[i] = mesh;
            }
            var texture = Resources.Load<Texture2D>("Ignaroth/Scoria");
            foreach (var material in materials) material.SetTexture("_Scoria", texture);

            // The four thresholds occupy the original atlas sites. Their industrial remains
            // extend backwards into the land, leaving the interaction points in the foreground.
            for (int i=0;i<3;i++) AddPlume(IgnarothLayout.Vent(i));
            AddRegionalAtmosphere();
            BuildDistricts();
            BuildThermalPools();
            InstallLandscapeKits();
        }

        private void DressThreshold(int site, Vector3 mouth)
        {
            // Render-only structures follow the same continuous walkable ground.
            for (int bay = 0; bay < 6; bay++)
            {
                var p = IgnarothLayout.Ground(mouth + Vector3.forward * (2 + bay * 2.4f));
                if (site == 0)
                {
                    Box("Rail sleeper", p, new Vector3(3.1f,.07f,.45f), kitMaterials[1], false);
                    foreach (int side in new[] {-1,1})
                    {
                        var brace = Box("Riveted mine brace", p + new Vector3(side*4.1f,4.8f,0),
                            new Vector3(.31f,3.2f,.45f), kitMaterials[1], false);
                        brace.transform.localRotation = Quaternion.Euler(0,0,side*42);
                    }
                }
                else if (site == 1)
                {
                    Box("Glass causeway slab",p,new Vector3(7,.08f,2.32f),kitMaterials[2],false);
                    foreach (int side in new[] {-1,1})
                        Box("Chipped parapet",p+new Vector3(side*4,.7f,0),
                            new Vector3(.8f,1.5f,2.1f),iron,false);
                }
                else if (site == 2)
                {
                    var q=p+Vector3.right*5.5f;
                    Box("Forge feed channel",q+Vector3.up*.12f,new Vector3(1,.22f,2.45f),iron,false);
                    Box("Forge ember slot",q+Vector3.up*.24f,new Vector3(.28f,.04f,2.2f),crystal,false);
                }
                else
                {
                    float angle=bay*60*Mathf.Deg2Rad;
                    var q=IgnarothLayout.Ground(mouth+new Vector3(Mathf.Sin(angle)*9,0,12+Mathf.Cos(angle)*9));
                    var conduit=Box("Buried seal conduit",q,new Vector3(.45f,.18f,7),crystal,false);
                    conduit.transform.localRotation=Quaternion.Euler(0,bay*60,0);
                }
            }
        }

        private void Place(int index, Vector3 p, float scale, float yaw)
        {
            var prop=new GameObject(silhouettes[index].name);
            prop.transform.SetParent(transform,false);
            prop.transform.localPosition=IgnarothLayout.Ground(p)-Vector3.up*.12f;
            prop.transform.localScale=Vector3.one*scale;
            prop.transform.localRotation=Quaternion.Euler(0,yaw,0);
            prop.AddComponent<MeshFilter>().sharedMesh=silhouettes[index];
            prop.AddComponent<MeshRenderer>().sharedMaterials=kitMaterials;
        }

        private void AddRegionalAtmosphere()
        {
            var gas = new Material(Resources.Load<Shader>("Ignaroth/VolcanicGas")) { name = "Ignaroth airborne minerals" };
            materials.Add(gas);
            var volume = transform.Find("VentBasaltLip").GetComponent<MeshFilter>().sharedMesh;
            void Cloud(string title, Vector3 origin, Color tint, float radius, float rate, float size, float rise)
            {
                var host = new GameObject(title);
                host.transform.SetParent(transform,false);
                host.transform.localPosition = origin;
                var particles = host.AddComponent<ParticleSystem>();
                particles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = particles.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(3,6);
                main.startSpeed = 0;
                main.startColor = tint;
                main.startSize = new ParticleSystem.MinMaxCurve(size*.6f,size*1.4f);
                main.maxParticles = Mathf.CeilToInt(rate*6)+2;
                var shape = particles.shape;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = radius;
                var emission = particles.emission;
                emission.rateOverTime = rate;
                var drift = particles.velocityOverLifetime;
                drift.enabled = true;
                drift.x = .7f;
                drift.y = rise;
                drift.z = .25f;
                var noise = particles.noise;
                noise.enabled = true;
                noise.strength = .35f;
                var fade = particles.colorOverLifetime;
                fade.enabled = true;
                var gradient = new Gradient();
                gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                    new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.22f),new GradientAlphaKey(.7f,.68f),new GradientAlphaKey(0,1)});
                fade.color = gradient;
                var grow = particles.sizeOverLifetime;
                grow.enabled = true;
                grow.size = new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,.45f,1,1.6f));
                var renderer = host.GetComponent<ParticleSystemRenderer>();
                renderer.renderMode = ParticleSystemRenderMode.Mesh;
                renderer.mesh = volume;
                renderer.sharedMaterial = gas;
                particles.Play();
                ventPlumes.Add(particles);
            }
            Cloud("Gas sulfuroso",IgnarothLayout.Vent(0)+Vector3.up*.8f,new Color(.65f,.56f,.32f,.44f),.8f,3,2.3f,.85f);
            Cloud("Vapor geotermico",IgnarothLayout.Vent(1)+Vector3.up,new Color(.77f,.80f,.76f,.56f),1,5,2.7f,1.8f);
            Cloud("Penacho de ceniza",IgnarothLayout.Vent(2)+Vector3.up,new Color(.31f,.28f,.29f,.66f),1.8f,4,3.4f,1.15f);
            Cloud("Humo de los hornos",IgnarothLayout.Mouth(2)+new Vector3(10,18,9),new Color(.30f,.24f,.21f,.6f),.65f,5,3.6f,1.6f);
            Cloud("Ceniza en suspension",IgnarothLayout.Entry+new Vector3(0,6,13),new Color(.76f,.69f,.62f,.75f),8,12,.13f,-.4f);
            Cloud("Columna eruptiva de la Caldera",IgnarothLayout.Ground(new Vector3(132,0,390))+Vector3.up*9,
                new Color(.23f,.19f,.18f,.7f),4,8,9,3.2f);
            Cloud("Humo del cono central",IgnarothLayout.Ground(new Vector3(14,0,248))+Vector3.up*8,
                new Color(.34f,.28f,.23f,.6f),2,5,6,2.3f);
        }

        private void AddPlume(Vector3 p)
        {
            var source=new GameObject("Fumarola - pavesas");
            source.transform.SetParent(transform,false);
            source.transform.localPosition=p+Vector3.up*.4f;
            source.transform.localRotation=Quaternion.Euler(-90,0,0);
            var plume=source.AddComponent<ParticleSystem>();
            plume.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=plume.main;
            main.startLifetime=new ParticleSystem.MinMaxCurve(1.6f,3.5f);
            main.startSpeed=new ParticleSystem.MinMaxCurve(1.1f,3.2f);
            main.startSize=new ParticleSystem.MinMaxCurve(.035f,.13f);
            main.maxParticles=70;
            var emission=plume.emission; emission.rateOverTime=14;
            var shape=plume.shape; shape.shapeType=ParticleSystemShapeType.Cone; shape.radius=2.2f; shape.angle=14;
            var noise=plume.noise; noise.enabled=true; noise.strength=.55f;
            var renderer=source.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode=ParticleSystemRenderMode.Mesh;
            renderer.mesh=transform.Find("VentBasaltLip").GetComponent<MeshFilter>().sharedMesh;
            renderer.sharedMaterial=lava;
            plume.Play();
            ventPlumes.Add(plume);
        }

        private void TickPlumes(bool active)
        {
            foreach(var plume in ventPlumes)
                if(active && !plume.isPlaying) plume.Play();
                else if(!active && plume.isPlaying) plume.Pause();
        }
    }
}
