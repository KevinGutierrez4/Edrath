using Edrath.Weapons;
using UnityEngine;
namespace Edrath.UI
{
    public sealed partial class CharacterCreatorView
    {
        private Sprite previewRawSprite,previewGripPatch,patchSource;
        private Rect previousPatchRect;
        private WeaponGripLibrary previewGrips;
        private UnityEngine.UI.Image heldPreview,heldFist;
        private void InitializeHeldPreview()
        {
            previewGrips=Resources.Load<WeaponGripLibrary>("WeaponGripLibrary");
            heldPreview=PrototypeUiFactory.Rect("HeldWeaponPreview",previewHolder,new Vector2(.5f,.5f),new Vector2(.5f,.5f),Vector2.zero,Vector2.zero).gameObject.AddComponent<UnityEngine.UI.Image>();heldPreview.raycastTarget=false;
            heldFist=PrototypeUiFactory.Rect("HeldGripPreview",previewHolder,new Vector2(.5f,.5f),new Vector2(.5f,.5f),Vector2.zero,Vector2.zero).gameObject.AddComponent<UnityEngine.UI.Image>();heldFist.raycastTarget=false;
        }
        private void UpdateHeldPreview(float ratio)
        {
            bool show=previewGrips!=null&&previewRawSprite!=null&&previewGrips.TryFrame(previewRawSprite,out var frame)&&!frame.Embedded;
            heldPreview.enabled=heldFist.enabled=show;if(!show)return;
            previewGrips.TryFrame(previewRawSprite,out var registered);var binding=previewGrips.Binding(StartingWeapon,view);bool left=StartingWeapon==WeaponKind.Bow&&binding.LeftHand;var point=left?registered.Left:registered.Right;
            // Match the carrying hand and place the far arm behind the torso.
            bool farHand=left?view>=5&&view<=7:view>=1&&view<=3;
            heldPreview.transform.SetSiblingIndex(farHand?0:preview.transform.GetSiblingIndex()+1);heldFist.transform.SetAsLastSibling();
            bool mirror=WeaponHandSockets.CarryMirrorForHand(previewGrips,library.Motion,binding,view,left);
            var sprite=weaponPreviews.Equipment[(int)StartingWeapon*8+view];heldPreview.sprite=sprite;var grip=binding.Grip-sprite.rect.size*.5f;if(mirror)grip.x=-grip.x;
            var gait=previewRawSprite.name.StartsWith("Run_")?Edrath.ArtTests.PixelGait.Run:previewRawSprite.name.StartsWith("Walk_")?Edrath.ArtTests.PixelGait.Walk:Edrath.ArtTests.PixelGait.Idle;
            float tilt=StartingWeapon==WeaponKind.Bow?WeaponHandSockets.BowCarryTarget(previewGrips,library.Motion,binding,view,gait):0;
            var rotation=Quaternion.Euler(0,0,binding.Angle+tilt);var center=previewRawSprite.rect.size*.5f;
            float gearRatio=ratio*binding.Scale*WeaponHandSockets.CarrySize(StartingWeapon);
            heldPreview.rectTransform.sizeDelta=sprite.rect.size*gearRatio;heldPreview.rectTransform.localScale=new Vector3(mirror?-1:1,1,1);heldPreview.rectTransform.localRotation=rotation;
            heldPreview.rectTransform.anchoredPosition=(point-center)*ratio-(Vector2)(rotation*(Vector3)grip)*gearRatio;
            var rect=WeaponHandSockets.PatchRect(previewRawSprite,point);
            if(patchSource!=preview.sprite||previousPatchRect!=rect){if(previewGripPatch!=null)Destroy(previewGripPatch);var atlasRect=rect;atlasRect.position+=preview.sprite.rect.position;previewGripPatch=Sprite.Create(preview.sprite.texture,atlasRect,Vector2.one*.5f,preview.sprite.pixelsPerUnit,0,SpriteMeshType.FullRect);patchSource=preview.sprite;previousPatchRect=rect;}
            heldFist.sprite=previewGripPatch;heldFist.rectTransform.sizeDelta=rect.size*ratio;heldFist.rectTransform.anchoredPosition=(rect.center-center)*ratio;
        }
        private void ReleaseHeldPreview(){if(previewGripPatch!=null)Destroy(previewGripPatch);}
    }
}
