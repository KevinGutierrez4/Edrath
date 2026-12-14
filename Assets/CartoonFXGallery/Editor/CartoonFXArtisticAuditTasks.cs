using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Edrath.CartoonFXGallery.Editor
{
    public static partial class CartoonFXGalleryTasks
    {
        internal const string ArtEvidence="Docs/Phase4/Evidence/CartoonFXArtisticAudit";
        [Serializable] sealed class Inspection {public List<EffectInfo> effects=new List<EffectInfo>();}
        [Serializable] sealed class EffectInfo {public string id,title;public List<SystemInfoRow> systems=new List<SystemInfoRow>();}
        [Serializable] sealed class SystemInfoRow
        {
            public string path,mode,mesh,shape;public float size,speed,life,rate;public int cap;public string[] materials;
        }
        static void InspectArt()
        {
            var c=AssetDatabase.LoadAssetAtPath<CartoonFXCatalogue>(CataloguePath);var result=new Inspection();
            foreach(var e in c.entries.Where(e=>e.selected))
            {
                var row=new EffectInfo{id=e.id,title=e.title};
                foreach(var p in e.adaptation.GetComponentsInChildren<ParticleSystem>(true))
                {
                    var r=p.GetComponent<ParticleSystemRenderer>();var main=p.main;string name=p.name;
                    for(var t=p.transform.parent;t!=null;t=t.parent)name=t.name+"/"+name;
                    row.systems.Add(new SystemInfoRow{path=name,mode=r.renderMode.ToString(),mesh=r.mesh!=null?r.mesh.name:"",shape=p.shape.shapeType.ToString(),size=main.startSize.constantMax,speed=main.startSpeed.constantMax,life=main.startLifetime.constantMax,rate=p.emission.rateOverTime.constantMax,cap=main.maxParticles,materials=r.sharedMaterials.Select(m=>m==null?"[unused]":m.name+" | "+string.Join("; ",Enumerable.Range(0,m.shader.GetPropertyCount()).Where(i=>m.shader.GetPropertyType(i)==ShaderPropertyType.Color||m.shader.GetPropertyType(i)==ShaderPropertyType.Texture).Select(i=>{string k=m.shader.GetPropertyName(i);return k+"="+(m.shader.GetPropertyType(i)==ShaderPropertyType.Color?m.GetColor(k).ToString():m.GetTexture(k)?.name??"null");}))).ToArray()});
                }
                result.effects.Add(row);
            }
            Directory.CreateDirectory(ArtEvidence);File.WriteAllText(ArtEvidence+"/VariantInspection.json",JsonUtility.ToJson(result,true));
        }
        [Serializable] sealed class ArtPlan {public ArtChoice[] entries;}
        [Serializable] sealed class ArtChoice
        {
            public string id,title,decision,weapon,preset,color,reason,changes;
            public float scale,duration,opacity,previewHeight;
        }
        static void ApplyArtisticPlan()
        {
            var plan=JsonUtility.FromJson<ArtPlan>(File.ReadAllText(ArtEvidence+"/ArtisticPlan.json"));var c=AssetDatabase.LoadAssetAtPath<CartoonFXCatalogue>(CataloguePath);
            if(plan.entries.Length!=24||plan.entries.Select(e=>e.id).Distinct().Count()!=24)throw new InvalidDataException("24 distinct reviewed entries required");
            var gate=new GameObject("Inactive artistic refinement");gate.SetActive(false);
            try
            {
                foreach(var a in plan.entries)
                {
                    var e=c.entries.Single(x=>x.id==a.id&&x.selected);
                    if(a.decision!="CONSERVAR"&&a.decision!="AJUSTAR"&&a.decision!="DESCARTAR")throw new InvalidDataException("Invalid artistic decision");
                    e.decision=a.decision;e.weapon=a.weapon;e.artisticReason=a.reason;e.changes=a.changes;e.recommended=a.decision!="DESCARTAR";e.adjustmentApplied=a.decision=="AJUSTAR";e.previewHeight=a.previewHeight;
                    if(a.decision!="AJUSTAR")continue;
                    e.scale=a.scale;e.duration=a.duration;e.opacity=a.opacity;ColorUtility.TryParseHtmlString(a.color,out e.tint);
                    var copy=UnityEngine.Object.Instantiate(e.original,gate.transform);copy.name=e.id;copy.transform.localScale*=e.scale;
                    foreach(var b in copy.GetComponentsInChildren<MonoBehaviour>(true))if(b!=null&&b.GetType().FullName=="CartoonFX.CFXR_Effect")b.enabled=false;
                    foreach(var light in copy.GetComponentsInChildren<Light>(true))light.enabled=false;
                    GalleryVisualAdaptation.Tint(copy,e.tint,e.opacity);GalleryVisualAdaptation.Limit(copy,e.duration);CopyMaterials(copy,e.id);
                    RefineShape(copy,a.preset);
                    e.adaptation=PrefabUtility.SaveAsPrefabAsset(copy,GalleryRoot+"/Variants/"+e.id+".prefab");UnityEngine.Object.DestroyImmediate(copy);
                }
                foreach(var e in c.entries.Where(e=>!e.selected)){e.decision="REFERENCIA";e.weapon="Referencia";e.recommended=false;e.adjustmentApplied=false;}
                c.humanArtisticApproval="PENDIENTE";EditorUtility.SetDirty(c);AssetDatabase.SaveAssets();
                string json=JsonUtility.ToJson(c,true);File.WriteAllText(Evidence+"/Selection.json",json);File.WriteAllText(ArtEvidence+"/AfterSelection.json",json);
                InspectArt();
            }
            finally{UnityEngine.Object.DestroyImmediate(gate);}
        }
        static void Hide(ParticleSystem p){var e=p.emission;e.enabled=false;p.GetComponent<ParticleSystemRenderer>().enabled=false;}
        static void Burst(ParticleSystem p,int count,float delay=0)
        {
            var e=p.emission;e.enabled=true;e.rateOverTime=0;e.rateOverDistance=0;e.SetBursts(new[]{new ParticleSystem.Burst(delay,(short)Mathf.Min(12,count))});var m=p.main;m.startDelay=0;m.loop=false;
        }
        static void Size(ParticleSystem p,float value){var m=p.main;m.startSize3D=false;m.startSize=value;}
        static void Life(ParticleSystem p,float low,float high){var m=p.main;m.startLifetime=new ParticleSystem.MinMaxCurve(low,high);}
        static void Speed(ParticleSystem p,float low,float high){var m=p.main;m.startSpeed=new ParticleSystem.MinMaxCurve(low,high);}
        static void Colorise(ParticleSystem p,string hex,float alpha){ColorUtility.TryParseHtmlString(hex,out var color);color.a=alpha;var m=p.main;m.startColor=color;}
        static void Texture(Material material,string property,string filename)
        {
            if(material==null||!material.HasProperty(property))return;
            if(!AssetDatabase.GetAssetPath(material).StartsWith(GalleryRoot+"/Materials/"))throw new InvalidOperationException("Only derived gallery materials may be changed");
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(VendorRoot+"/CFXR Assets/Graphics/"+filename+".png");if(texture==null)throw new InvalidDataException("Existing texture missing: "+filename);
            material.SetTexture(property,texture);EditorUtility.SetDirty(material);
        }
        static void RefineShape(GameObject root,string preset)
        {
            foreach(var p in root.GetComponentsInChildren<ParticleSystem>(true))
            {
                bool parent=p.transform==root.transform;string name=p.name;var m=p.main;var renderer=p.GetComponent<ParticleSystemRenderer>();
                switch(preset)
                {
                    case "parry":
                        if(parent||name.StartsWith("Arcs")){Hide(p);break;}
                        Burst(p,name=="Sparks"?8:4,name=="Sparks"?0:.055f);Size(p,.15f);Life(p,.14f,.22f);Speed(p,3,5);m.maxParticles=12;
                        renderer.lengthScale=.65f;renderer.velocityScale=0;var sheet=p.textureSheetAnimation;sheet.enabled=false;
                        Texture(renderer.sharedMaterial,"_MainTex","cfxr stretch trait");break;
                    case "sparks":
                        Burst(p,10);Size(p,.09f);Life(p,.18f,.30f);Speed(p,3,5);m.maxParticles=12;m.gravityModifier=1.2f;p.transform.localRotation=Quaternion.identity;
                        var cone=p.shape;cone.angle=50;cone.radius=.03f;cone.rotation=new Vector3(-75,0,0);renderer.lengthScale=1;renderer.velocityScale=.1f;break;
                    case "poison":
                        m.maxParticles=Mathf.Min(m.maxParticles,parent?18:6);m.startSpeed=parent ? .45f : .15f;Life(p,.6f,.9f);
                        var em=p.emission;em.rateOverTime=parent?6:2;Size(p,parent?1.6f:1.8f);Colorise(p,parent?"#A3B18B":"#A0AD81",parent ? .55f : .14f);
                        var sh=p.shape;sh.radius=.35f;var vel=p.velocityOverLifetime;vel.enabled=true;vel.space=ParticleSystemSimulationSpace.Local;vel.x=0;vel.y=.08f;vel.z=0;break;
                    case "bowburst":
                        if(name=="Lines"){Hide(p);break;}
                        if(parent){Size(p,3);Life(p,.12f,.16f);}
                        if(name=="Impact small")Size(p,2.3f);
                        if(name=="Smoke"){Burst(p,3);Size(p,1.2f);Life(p,.35f,.48f);Speed(p,1,2);Colorise(p,"#9A856F",.22f);}
                        if(name=="Sparks"){Burst(p,8);Speed(p,5,8);}
                        if(name=="Ring"){Size(p,2.8f);Colorise(p,"#B99461",.8f);}break;
                    case "dust":
                        if(!parent){Hide(p);break;}Burst(p,8);Speed(p,1.5f,3);Life(p,.35f,.49f);Size(p,.7f);var trails=p.trails;trails.enabled=false;break;
                    case "critical":Size(p,3.2f);Life(p,.12f,.15f);break;
                    case "bossash":
                        if(parent||name=="Circle"){Hide(p);break;}
                        if(name=="Smoke"){Burst(p,8);Size(p,1.35f);Life(p,.65f,.95f);Speed(p,.5f,1.2f);Colorise(p,"#8A8397",.75f);}
                        if(name=="Sparks small"){Burst(p,12);Size(p,.12f);Life(p,.28f,.45f);Speed(p,2,3);Colorise(p,"#D0A970",.95f);renderer.lengthScale=1.3f;renderer.velocityScale=0;var emberCone=p.shape;emberCone.shapeType=ParticleSystemShapeType.Cone;emberCone.angle=50;emberCone.rotation=new Vector3(-90,0,0);}break;
                    case "runes":
                        if(parent){Hide(p);break;}
                        if(name=="Rays"){var emission=p.emission;emission.rateOverTime=12;Size(p,.08f);Life(p,.4f,.6f);Colorise(p,"#B8ABC9",.35f);renderer.lengthScale=.8f;}
                        break;
                    case "motes":
                        m.maxParticles=12;m.startSize3D=false;m.startSize=new ParticleSystem.MinMaxCurve(.18f,.24f);Colorise(p,"#A1B9B1",.95f);Life(p,.6f,.9f);Speed(p,.02f,.06f);var emissionM=p.emission;emissionM.rateOverTime=6;emissionM.SetBursts(Array.Empty<ParticleSystem.Burst>());
                        var box=p.shape;box.shapeType=ParticleSystemShapeType.Box;box.scale=new Vector3(.7f,1,.5f);box.position=new Vector3(0,.35f,0);break;
                    case "seal":
                        if(name=="Flare"){Hide(p);break;}if(parent)Size(p,2.8f);if(name=="Glow"){Size(p,3.6f);Colorise(p,"#A89BC4",.28f);}break;
                    case "ember":
                        if(parent){Size(p,1.2f);Colorise(p,"#D39A63",.95f);}else{Speed(p,3,5);Colorise(p,"#CF8753",.8f);}break;
                    case "souls":
                        if(name=="Rays"){Hide(p);break;}
                        if(parent){Burst(p,5);Speed(p,1.1f,1.5f);Life(p,.95f,.95f);var trail=p.trails;trail.sizeAffectsWidth=false;trail.widthOverTrail=.18f;Texture(renderer.sharedMaterials.Length>1?renderer.sharedMaterials[1]:null,"_MainTex","cfxr stretch triangle fade");}
                        if(name=="Smoke"){Burst(p,3);Size(p,1.2f);Colorise(p,"#AABDBA",.3f);}break;
                    case "bowmagic":if(parent||name=="Stars remains")Hide(p);break;
                    case "arrow":if(!parent){Hide(p);break;}Burst(p,6);Size(p,.055f);Speed(p,4,6);Life(p,.16f,.23f);m.maxParticles=12;renderer.lengthScale=1.3f;renderer.velocityScale=.1f;break;
                    default:throw new InvalidDataException("Unknown shape refinement: "+preset);
                }
            }
        }
    }
}
