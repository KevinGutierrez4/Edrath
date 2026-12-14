using System.IO;
using Edrath.Enemies;
using Edrath.Character;
using Edrath.Nivoria;
using UnityEngine;

namespace Edrath.Veldrath.Tests
{
    public static class NivoriaSilhouetteCapture
    {
        public static void Enemy(EnemyActor enemy,Camera gameplay,string path)
        {
            var go=new GameObject("NivoriaAttackReviewCamera");var camera=go.AddComponent<Camera>();camera.CopyFrom(gameplay);
            camera.transform.position=enemy.transform.position+new Vector3(-3,2,-4);
            camera.transform.LookAt(enemy.transform.position+Vector3.up*(enemy.Definition.Height*.5f));
            camera.fieldOfView=40;
            try{NivoriaDiagnosticCapture.Render(camera,path);}finally{Object.DestroyImmediate(go);}
        }
        public static void Render(string folder)
        {
            Directory.CreateDirectory(folder);
            var root=new GameObject("NivoriaSilhouetteReview");var camera=root.AddComponent<Camera>();
            camera.orthographic=true;camera.orthographicSize=11.5f;camera.backgroundColor=new Color(.075f,.09f,.12f);
            camera.clearFlags=CameraClearFlags.SolidColor;camera.cullingMask=1<<31;
            camera.transform.position=new Vector3(0,9,-30);
            var material=new Material(Resources.Load<Shader>("Nivoria/RegionalSprite"));
            var target=new RenderTexture(2048,1536,24);var previous=RenderTexture.active;
            try
            {
                for(int set=0;set<3;set++)for(int pose=0;pose<3;pose++)
                {
                    var objects=new GameObject("Views");objects.transform.SetParent(root.transform,false);
                    for(int family=0;family<(set==1?4:6);family++)
                    {
                        ActorDirectionalArt art;
                        if(set!=1)art=NivoriaFamilies.Art(family);
                        else if(family>0)art=NivoriaFamilies.BossArt(family);
                        else{try{var profile=NivoriaRegionalActors.Profile(true);art=profile.DirectionalArt;Object.DestroyImmediate(profile.Vitals);Object.DestroyImmediate(profile);}catch(System.ArgumentException error){var missing=new System.Collections.Generic.List<string>();for(int r=0;r<4;r++)for(int d=0;d<8;d++)if(NivoriaSpriteSlices.Frame("Captain",4,r,d,1.95f,0)==null)missing.Add(r+":"+d);throw new System.InvalidOperationException("Captain preview provenance failed; missing cached slices="+string.Join(",",missing),error);}}
                        int framePose=set==0?(pose==0?0:pose==1?2:3):(pose==0?0:pose==1?4:5);
                        for(int d=0;d<8;d++)
                        {
                            var go=new GameObject("Family_"+family+"_Direction_"+d);go.layer=31;
                            go.transform.SetParent(objects.transform,false);go.transform.position=new Vector3((d-3.5f)*3.6f,(5-family)*3.6f,0);
                            var renderer=go.AddComponent<SpriteRenderer>();renderer.sharedMaterial=material;renderer.sprite=set==2&&pose>0?NivoriaFamilies.AttackFrame(family,d,pose==2):art.Frames[framePose*8+d];NivoriaSilhouetteMask.Bind(renderer,new MaterialPropertyBlock());
                        }
                        Object.DestroyImmediate(art);
                    }
                    camera.targetTexture=target;camera.Render();RenderTexture.active=target;
                    var capture=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
                    capture.ReadPixels(new Rect(0,0,target.width,target.height),0,0);capture.Apply();
                    File.WriteAllBytes(Path.Combine(folder,(set==0?"Families-":set==1?"Bosses-":"FamilyAttacks-")+pose+".png"),capture.EncodeToPNG());Object.DestroyImmediate(capture);Object.DestroyImmediate(objects);
                }
            }
            finally{camera.targetTexture=null;RenderTexture.active=previous;target.Release();Object.DestroyImmediate(target);Object.DestroyImmediate(material);Object.DestroyImmediate(root);}
        }
    }
}
