using System.Collections.Generic;
using UnityEngine;
namespace Edrath.Veldrath
{
    // Sculpted low-poly ruins and roots; collision proxies are invisible.
    public static class CanonicalSanctuaryGeometry
    {
        static Material Material(string name,Color color)
        {
            var content=CanonicalVeldrathContent.Active;
            if(content!=null){var asset=name=="Bark"?content.Bark:name=="Sap"?content.Sap:content.Stone;if(asset!=null)return asset;}
            var material=new Material(Shader.Find("Universal Render Pipeline/Lit"));material.name="Canonical"+name;material.color=color;return material;
        }
        public static Mesh Tube(Vector3[] points,float radius,int sides=7)
        {
            var vertices=new List<Vector3>();var triangles=new List<int>();
            for(int n=0;n<points.Length;n++)for(int i=0;i<sides;i++){float a=2*Mathf.PI*i/sides;float r=radius*(1-.55f*n/(points.Length-1));vertices.Add(points[n]+new Vector3(Mathf.Cos(a)*r,Mathf.Sin(a)*r,Mathf.Sin(a*2)*r*.2f));}
            for(int n=0;n<points.Length-1;n++)for(int i=0;i<sides;i++){int a=n*sides+i,b=n*sides+(i+1)%sides,c=a+sides,d=b+sides;triangles.AddRange(new[]{a,c,b,b,c,d});}
            var mesh=new Mesh{name="CurvedRoot"};mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();return mesh;
        }
        static GameObject Part(Transform parent,string name,Mesh mesh,Material material)
        {
            var go=new GameObject(name);go.transform.SetParent(parent,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=material;
            if(Application.isPlaying){var lifetime=parent.GetComponent<CanonicalGeometryLifetime>();if(lifetime==null)lifetime=parent.gameObject.AddComponent<CanonicalGeometryLifetime>();lifetime.Track(mesh);}return go;
        }
        public static GameObject RootBarrier(string name,Vector3 position,float width,Material unused)
        {
            var root=new GameObject(name);root.transform.position=position;var material=Material("Bark",new Color32(65,62,42,255));int count=Mathf.Max(4,Mathf.CeilToInt(width*1.1f));
            for(int i=0;i<count;i++)
            {
                float x=-width*.5f+width*i/(count-1),height=1.8f+(i%3)*.45f;
                Part(root.transform,"IntertwinedRoot"+i,Tube(new[]{new Vector3(x,0,0),new Vector3(x+.3f,height*.33f,.2f),new Vector3(x-.2f,height*.7f,-.25f),new Vector3(x+.45f,height,0)},width>3?.25f:.10f),material);
            }
            var collider=root.AddComponent<BoxCollider>();collider.center=Vector3.up*1.1f;collider.size=new Vector3(width,2.2f,.8f);return root;
        }
        public static GameObject Portal(string name,Vector3 position,Material unused,string label)
        {
            var root=new GameObject(name);root.transform.position=position;var stone=Material("Stone",new Color32(80,88,79,255));
            // These roots still own travel, labels and collision. Their old marker tubes
            // are no longer a visual fallback. Architectural RootVaults and other callers
            // retain their presentation; only the six named technical markers are retired.
            bool retiredMarker=name=="ReturnToVeldrath"||name=="SanctuaryPassage"||
                name=="RegionalDungeonEntrance_1"||name=="RegionalDungeonEntrance_2"||
                name=="RegionalDungeonEntrance_3"||name=="RegionalDungeonEntrance_4";
            for(int side=-1;side<=1;side+=2)
            {
                var pillar=Part(root.transform,"RootArchPillar",Tube(new[]{new Vector3(side*1.7f,0,0),new Vector3(side*1.8f,1.4f,0),new Vector3(side,2.9f,0),new Vector3(0,3.35f,0)},.33f,8),stone);
                pillar.GetComponent<MeshRenderer>().enabled=!retiredMarker;
                if(Application.isPlaying){var collider=pillar.AddComponent<CapsuleCollider>();collider.radius=.33f;collider.height=2.6f;collider.center=new Vector3(side*1.7f,1.3f,0);}
            }
            var text=new GameObject("PassageLabel");text.transform.SetParent(root.transform,false);text.transform.localPosition=Vector3.up*3.7f;var mesh=text.AddComponent<TextMesh>();mesh.text=label;mesh.characterSize=.10f;mesh.fontSize=40;mesh.anchor=TextAnchor.MiddleCenter;mesh.color=new Color32(196,210,164,255);text.AddComponent<CanonicalWorldLabel>();return root;
        }
        public static GameObject Totem(string name,Vector3 position,Material unused)
        {
            var root=new GameObject(name);root.transform.position=position;var material=Material("Bark",new Color32(65,62,42,255));
            Part(root.transform,"CarvedRootPillar",Tube(new[]{Vector3.zero,new Vector3(.05f,.7f,0),new Vector3(-.1f,1.3f,0),new Vector3(0,1.8f,0)},.35f,6),material);
            for(int n=0;n<3;n++)Part(root.transform,"SapSeal"+n,Tube(new[]{new Vector3(-.2f,.55f+n*.3f,-.28f),new Vector3(.2f,.55f+n*.3f,-.28f)},.045f),Material("Sap",new Color32(152,174,104,255)));
            var collider=root.AddComponent<CapsuleCollider>();collider.center=Vector3.up*.9f;collider.height=1.8f;collider.radius=.35f;return root;
        }
        public static GameObject SapCore(Vector3 position,Material unused)
        {
            var root=new GameObject("Núcleo de Savia");root.transform.position=position;Part(root.transform,"SapCrystal",Tube(new[]{new Vector3(0,.15f,0),new Vector3(0,.55f,0),new Vector3(0,1.1f,0)},.4f,6),Material("Sap",new Color32(152,174,104,255)));return root;
        }
    }
}
