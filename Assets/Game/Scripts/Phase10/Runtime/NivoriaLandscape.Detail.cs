using System.Collections.Generic;
using UnityEngine;

namespace Edrath.Nivoria
{
    public sealed partial class NivoriaLandscape
    {
        Material RegionalMaterial(string name,Color color)
        {
            float kind=name=="Snow"||name=="PackedSnow"?0:name=="BlueIce"||name=="MeltWater"?1:name=="FrozenSlate"||name=="Masonry"||name=="RoofSlate"||name=="OldIron"?2:name=="WreckTimber"||name=="BlueCloth"?3:-1;
            var shader=kind<0?Shader.Find("Universal Render Pipeline/Lit"):Resources.Load<Shader>("Nivoria/FrozenSurface");
            if(shader==null)throw new System.InvalidOperationException("Nivoria surface shader missing");
            var material=new Material(shader){name="Nivoria_"+name,color=color};if(kind>=0){material.SetFloat("_SurfaceKind",kind);material.SetFloat("_PaintBlend",name=="FrozenSlate"?.12f:.72f);material.SetFloat("_AtlasCell",name=="RoofSlate"?4:name=="OldIron"?5:name=="BlueCloth"?6:name=="MeltWater"?7:kind);var atlas=Resources.Load<Texture2D>("Nivoria/SurfaceAtlas");if(atlas!=null)material.SetTexture("_SurfaceAtlas",atlas);}materials.Add(material);return material;
        }
        void ShipHull(Vector3 p,float scale)
        {
            const int segments=12;var vertices=new Vector3[(segments+1)*5];var triangles=new List<int>();
            for(int i=0;i<=segments;i++){
                float u=i/(float)segments,z=Mathf.Lerp(-9,9,u),width=.3f+4.4f*Mathf.Sin(u*Mathf.PI),rise=.6f+1.5f*Mathf.Pow(Mathf.Abs(u*2-1),2);
                for(int j=0;j<5;j++){
                    float side=(j-2)/2f;vertices[i*5+j]=new Vector3(width*side,.15f+Mathf.Abs(side)*Mathf.Abs(side)*(2.6f+rise),z)*scale;
                    if(i<segments&&j<4){int n=i*5+j;triangles.AddRange(new[]{n,n+5,n+1,n+1,n+5,n+6});}}
                if(i%2==1)for(int side=-1;side<=1;side+=2){var rib=Box("HullRib",p+new Vector3(side*width*.75f,1.7f,z)*scale,new Vector3(.18f,3.1f,.25f)*scale,Wood,false);rib.transform.localRotation=Quaternion.Euler(0,0,-side*24);}
            }
            var hullMaterial=new Material(Wood){name="Nivoria_HullTwoSided"};hullMaterial.SetFloat("_Cull",0);materials.Add(hullMaterial);
            Geometry("CurvedShipHull",p,vertices,triangles.ToArray(),hullMaterial,true);
            for(int i=0;i<5;i++){
                float z=-5+i*2.3f;var beam=Box("BrokenDeckBeam",p+new Vector3(i%2==0?-.6f:.5f,.5f,z)*scale,new Vector3(5.3f, .2f,.65f)*scale,Wood,false);beam.transform.localRotation=Quaternion.Euler(i*2,0,i%2==0?5:-8);}
            var mast=Box("BrokenMast",p+new Vector3(0,3,-2)*scale,new Vector3(.4f,6,.4f)*scale,Wood);mast.transform.localRotation=Quaternion.Euler(8,0,-12);
            Box("Spar",p+new Vector3(-.5f,4.4f,-2)*scale,new Vector3(5,.16f,.16f)*scale,Wood,false);
            // A torn sail is geometry, not an imported texture or a new package.
            var sailMaterial=new Material(Cloth){name="Nivoria_TornSail"};sailMaterial.SetFloat("_Cull",0);materials.Add(sailMaterial);
            Geometry("TornSail",p,new[]{new Vector3(-2.5f,4.3f,-2),new Vector3(1.8f,4.3f,-2),new Vector3(1.1f,2.5f,-2.2f),new Vector3(-.6f,3.1f,-2.1f),new Vector3(-2,2.2f,-2.3f)},new[]{0,1,3,1,2,3,0,3,4},sailMaterial,false).transform.localScale=Vector3.one*scale;
        }
        void Entrance(Vector3 p,bool gallery)
        {
            var root=new GameObject(gallery?"GalleryCoastalEntrance":"CryptApproachEntrance");root.transform.SetParent(transform,false);root.transform.localPosition=p;
            int first=transform.childCount;
            Arch(p,8,4.3f);
            for(int i=transform.childCount-1;i>=first;i--)transform.GetChild(i).SetParent(root.transform,true);
            // The approach runs along X; the aperture's normal faces the incoming path.
            root.transform.localRotation=Quaternion.Euler(0,90,0);
            for(int side=-1;side<=1;side+=2)Boulder("EntranceIceShoulder",p+new Vector3(-2,2.2f,side*8),new Vector3(6,7,6),Ice,side+31);
            DeepEntrance(p);
            for(int side=-1;side<=1;side+=2){var post=Box("EntranceLanternPost",p+new Vector3(1,1.2f,side*4),new Vector3(.22f,2.4f,.22f),Wood);Box("EntranceLantern",post.transform.localPosition+Vector3.up*1.3f,new Vector3(.35f,.45f,.35f),Ember,false);}
        }
        void DetailLandmarks()
        {
            // Edge markers stand beyond the clear walking corridor, not in its centre.
            foreach(float z in new[]{12f,44f,94f,116f,168f})foreach(int side in new[]{-1,1}){
                float x=side*6;Box("TrailGuideStake",new Vector3(x,.65f,z),new Vector3(.14f,1.3f,.14f),Wood);
                Box("TrailGuideCap",new Vector3(x,1.35f,z),new Vector3(.3f,.15f,.3f),Snow,false);}
            // Campsite details stay outside the central route and supply interaction radius.
            Box("ShelterBench",new Vector3(4,.5f,35),new Vector3(2,.22f,.7f),Wood);
            for(int i=0;i<3;i++)Box("StackedFirewood",new Vector3(4+i*.3f,.3f,36.5f),new Vector3(.22f,.5f,1.2f),Wood,false);
        }
    }
}
