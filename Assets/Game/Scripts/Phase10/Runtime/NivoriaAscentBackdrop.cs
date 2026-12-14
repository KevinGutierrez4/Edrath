using System.Collections.Generic;
using Edrath.Enemies;
using UnityEngine;
using UnityEngine.Rendering;
namespace Edrath.Nivoria
{
    public sealed partial class NivoriaFrontier
    {
        readonly List<MeshRenderer> ascentHiddenExterior=new List<MeshRenderer>();bool ascentExteriorHidden;
        void PresentAscentExterior(bool here)
        {
            if(here==ascentExteriorHidden)return;
            if(here)
            {
                ascentHiddenExterior.Clear();foreach(var renderer in sector.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if(!renderer.enabled||renderer.transform.IsChildOf(ascentRoot.transform)||(gallery!=null&&renderer.transform.IsChildOf(gallery.transform))||renderer.GetComponentInParent<EnemyActor>()!=null)continue;
                    bool interior=false;foreach(var room in regionalRooms)if(room!=null&&renderer.transform.IsChildOf(room.transform)){interior=true;break;}if(interior)continue;
                    ascentHiddenExterior.Add(renderer);renderer.enabled=false;
                }
            }
            else{foreach(var renderer in ascentHiddenExterior)if(renderer!=null)renderer.enabled=true;ascentHiddenExterior.Clear();}
            ascentExteriorHidden=here;
        }
    }
    public sealed partial class NivoriaLandscape
    {
        void MountainBackdrop(Vector3 offset)
        {
            // Scenery has no collider: the existing ramps and rails remain the only traversal owners.
            for(int i=0;i<7;i++)foreach(int side in new[]{-1,1})MountainPeak(offset+new Vector3(side*(55+i%2*9),-18, -5+i*25),new Vector3(46,45+i%3*10,48),i+side*22);
            foreach(int side in new[]{-1,1})MountainPeak(offset+new Vector3(side*24,-10,151),new Vector3(59,53,40),side+80);
            var v=new List<Vector3>();var t=new List<int>();const int nz=66;
            // Close the long-cut sides below the traversable mountain surface.
            foreach(int side in new[]{-1,1})for(int z=0;z<=nz;z++)
            {float pz=-8+z*2;for(int lower=0;lower<2;lower++)v.Add(offset+new Vector3(side*36,lower==0?pz*.15f-8:-45,pz));if(z<nz){int n=v.Count-2;t.AddRange(side==1?new[]{n,n+1,n+2,n+1,n+3,n+2}:new[]{n,n+2,n+1,n+1,n+2,n+3});}}
            Geometry("MountainDeepCliffSkirts",Vector3.zero,v.ToArray(),t.ToArray(),entranceStoneTex,false);
            var sky=new GameObject("AscentLocalWinterHorizon");sky.transform.SetParent(transform,false);sky.transform.localPosition=offset+new Vector3(0,5,60);sky.transform.localScale=Vector3.one*480;
            var primitive=GameObject.CreatePrimitive(PrimitiveType.Sphere);var mesh=primitive.GetComponent<MeshFilter>().sharedMesh;primitive.SetActive(false);Destroy(primitive);
            var shader=Resources.Load<Shader>("Nivoria/Entrances/AscentHorizon");if(shader==null)throw new System.InvalidOperationException("Ascent horizon shader missing");var material=new Material(shader);materials.Add(material);sky.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=sky.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
        }
        void MountainPeak(Vector3 p,Vector3 size,int seed)
        {
            const int sides=16;var v=new List<Vector3>();var lower=new List<int>();var upper=new List<int>();for(int ring=0;ring<2;ring++)for(int i=0;i<sides;i++){float a=i*Mathf.PI*2/sides,scale=ring==0?1:.52f;v.Add(new Vector3(Mathf.Cos(a)*size.x*.5f*scale,ring==0?0:size.y*(.62f+.08f*Mathf.Sin(i*1.8f+seed)),Mathf.Sin(a)*size.z*.5f*scale));}
            v.Add(new Vector3(size.x*.06f*Mathf.Sin(seed),size.y,size.z*.12f*Mathf.Cos(seed)));for(int i=0;i<sides;i++){int k=(i+1)%sides;lower.AddRange(new[]{i,i+sides,k,k,i+sides,k+sides});upper.AddRange(new[]{i+sides,sides*2,k+sides});}
            var rock=new Material(entranceStoneTex);rock.SetColor("_BaseColor",new Color(.61f,.68f,.76f));materials.Add(rock);Geometry("LayeredAlpineRockPeak",p,v.ToArray(),lower.ToArray(),rock,false);Geometry("AlpineSnowCrown",p,v.ToArray(),upper.ToArray(),Snow,false);
        }
    }
}
