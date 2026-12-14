using Edrath.ArtTests;
using Edrath.Weapons;
using UnityEngine;
namespace Edrath.Prologue
{
    [DefaultExecutionOrder(410)]
    public sealed class PrologueMarkPresentation:MonoBehaviour
    {
        PixelMotionAvatar avatar;WeaponHandSockets sockets;LineRenderer glyph;Material material;
        public float Strength=1;
        Sprite[] poses;Vector2[] anchors;
        public void BindPoses(Sprite[] frames,Vector2[] pixels){poses=frames;anchors=pixels;}
        public static PrologueMarkPresentation Attach(GameObject actor)=>actor.GetComponent<PrologueMarkPresentation>()??actor.AddComponent<PrologueMarkPresentation>();
        void Start()
        {
            avatar=GetComponent<PixelMotionAvatar>();sockets=GetComponent<WeaponHandSockets>();
            var node=new GameObject("Marca · Primera Voluntad");node.transform.SetParent(transform,false);glyph=node.AddComponent<LineRenderer>();
            material=new Material(Shader.Find("Edrath/Prologue/FirstWillFlow"));material.SetColor("_BaseColor",new Color(1.2f,.18f,2.4f,1));glyph.sharedMaterial=material;
            glyph.transform.localScale=Vector3.one*.5f;glyph.useWorldSpace=false;glyph.widthMultiplier=.018f;glyph.positionCount=7;glyph.SetPositions(new[]{new Vector3(-.035f,.08f,0),new Vector3(.025f,.04f,0),new Vector3(-.02f,.01f,0),new Vector3(.03f,-.03f,0),new Vector3(-.025f,-.07f,0),new Vector3(.04f,.005f,0),new Vector3(-.04f,.025f,0)});
        }
        void LateUpdate()
        {
            if(glyph==null||avatar==null||avatar.Portrait==null)return;
            glyph.enabled=Strength>0&&avatar.DirectionIndex<3;
            var camera=avatar.View;if(camera==null)return;
            Vector3 anchor=sockets!=null&&sockets.LeftHand!=null?sockets.LeftHand.position:avatar.transform.position+Vector3.up*.91f+avatar.Portrait.transform.right*-.19f;
            if(poses!=null&&anchors!=null){int index=System.Array.FindIndex(poses,p=>p!=null&&p.name==avatar.Portrait.sprite.name);if(index>=0&&index<anchors.Length){var sprite=avatar.Portrait.sprite;var p=anchors[index]-sprite.pivot;anchor=avatar.Portrait.transform.TransformPoint(new Vector3(p.x/sprite.pixelsPerUnit,p.y/sprite.pixelsPerUnit,0));}}
            glyph.transform.SetPositionAndRotation(anchor+(camera.transform.position-anchor).normalized*.025f,camera.transform.rotation);
            material.SetFloat("_Intensity",Strength*(Edrath.UI.EdrathUiTheme.ReducedMotion?.65f:.8f+.15f*Mathf.Sin(Time.time*2)));
            material.SetFloat("_FlowTime",Time.time);
        }
        void OnDestroy(){if(material!=null)Destroy(material);}
    }
}
