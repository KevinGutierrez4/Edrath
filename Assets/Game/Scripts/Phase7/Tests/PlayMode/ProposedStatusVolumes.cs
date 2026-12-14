#if UNITY_EDITOR
using Edrath.Enemies;
using UnityEngine;
namespace Edrath.Veldrath.Tests
{
    public sealed partial class ProposedAttackVideoGallery
    {
        AttackStatusIdentityVfx statusSourcePreview,statusTargetPreview;
        string previousStatusMove;float firstStatusContact=-1;
        AttackStatusIdentityVfx StatusPreview(string name)
        {var go=new GameObject(name);go.layer=31;go.transform.SetParent(root.transform,false);return go.AddComponent<AttackStatusIdentityVfx>();}
        void PresentStatusVolume(Subject subject,Move move,int stage,float p)
        {
            if(previousStatusMove!=move.pattern){previousStatusMove=move.pattern;firstStatusContact=-1;}
            if(string.IsNullOrEmpty(move.debuff)){statusSourcePreview?.HidePreview();statusTargetPreview?.HidePreview();return;}
            if(statusSourcePreview==null){statusSourcePreview=StatusPreview("3D source identity");statusTargetPreview=StatusPreview("3D status identity");}
            Feature("spatial-status-mesh-no-billboard");
            if(stage==1)statusSourcePreview.Preview(subject.id,p,body.transform.position,(aim-body.transform.position).sqrMagnitude>.01f?aim-body.transform.position:Vector3.right);
            else statusSourcePreview.HidePreview();
            if(stage==1&&previewContact&&firstStatusContact<0)firstStatusContact=p;
            if(firstStatusContact>=0&&stage==1){statusTargetPreview.Preview(subject.id,.15f+Mathf.Clamp01((p-firstStatusContact)/Mathf.Max(.01f,1-firstStatusContact))*.6f,aim,Vector3.forward,.65f);hint.text="VFX 3D | ESTADO PROPUESTO\n"+move.debuff;if(move.pattern=="new_auto_wolf_roar"){pawn.color=new Color(1,.7f,.3f);subtitle.text=move.name+" / DEFENSA REDUCIDA - SIN DANO";}}
            else statusTargetPreview.HidePreview();
        }
    }
}
#endif
