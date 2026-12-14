using UnityEngine;
namespace Edrath.Prologue
{
    public sealed class PrologueContactVfx:MonoBehaviour
    {
        LineRenderer[] rings;Material energy;Light flash;float age=-1;
        public bool Released=>age>=0;
        float ground;
        public void Release(Vector3 point,float floor)
        {
            ground=floor-point.y;
            Release(point);
        }
        public void Release(Vector3 point)
        {
            if(Released)return;transform.position=point;age=0;energy=new Material(Shader.Find("Edrath/Prologue/FirstWillFlow"));energy.SetColor("_BaseColor",new Color(1.9f,.1f,3.1f,1));
            rings=new LineRenderer[7];for(int k=0;k<rings.Length;k++){var node=new GameObject("Eco tridimensional "+k);node.transform.SetParent(transform,false);var line=node.AddComponent<LineRenderer>();line.sharedMaterial=energy;line.useWorldSpace=false;line.positionCount=97;line.widthMultiplier=k<3?.065f:.035f;rings[k]=line;}
            flash=new GameObject("Pulso violeta local").AddComponent<Light>();flash.transform.SetParent(transform,false);flash.type=LightType.Point;flash.color=new Color(.52f,.08f,1);flash.range=7;flash.shadows=LightShadows.None;
        }
        void Update()
        {
            if(age<0||Time.deltaTime<=0)return;if(age>=5)return;age+=Time.deltaTime;
            bool reduced=Edrath.UI.EdrathUiTheme.ReducedMotion;
            for(int k=0;k<rings.Length;k++)
            {
                float t=Mathf.Max(0,age-k*.17f),r=k<3?t*(reduced?1.4f:3.5f):.4f+t*.3f;
                rings[k].enabled=t>0&&t<3.5f;if(!rings[k].enabled)continue; if(k<3)rings[k].widthMultiplier=Mathf.Lerp(.155f,.018f,Mathf.Clamp01(t/1.9f));var color=new Color(1,.6f,1,Mathf.Clamp01(1-t/3.5f));rings[k].startColor=rings[k].endColor=color;
                for(int i=0;i<97;i++){float a=i/96f*Mathf.PI*2;Vector3 p=k<3?new Vector3(Mathf.Cos(a)*r,Mathf.Lerp(0,ground+.085f+k*.055f,Mathf.SmoothStep(0,1,t/.23f)),Mathf.Sin(a)*r):new Vector3(Mathf.Cos(a)*r,Mathf.Sin(a)*r*.8f,Mathf.Sin(a*3+k)*.2f);rings[k].SetPosition(i,p);}
            }
            flash.intensity=Mathf.Exp(-age*3)*(reduced?.8f:3.5f);energy.SetFloat("_FlowTime",age);energy.SetFloat("_Intensity",Mathf.Clamp01(1-age/5)*1.8f);
        }
        void OnDestroy(){if(energy!=null)Destroy(energy);}
    }
}
