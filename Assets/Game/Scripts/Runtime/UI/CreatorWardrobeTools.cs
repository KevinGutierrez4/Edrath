using Edrath.Character;using UnityEngine;
namespace Edrath.UI
{
    public sealed partial class CharacterCreatorView
    {
        private CharacterIdentity initialAppearance;
        private bool compareInitial;
        private UnityEngine.UI.Button compareButton;
        private void BuildWardrobeTools()
        {
            initialAppearance=Draft.Copy();
            var before=PrototypeUiFactory.Rect("CompareAppearance",previewHolder,new Vector2(.035f,.91f),new Vector2(.33f,.99f),Vector2.zero,Vector2.zero);
            compareButton=PrototypeUiFactory.Button(before,"Compare","Ver antes",()=>{compareInitial=!compareInitial;compareButton.GetComponentInChildren<UnityEngine.UI.Text>().text=compareInitial?"Ver cambios":"Ver antes";RefreshPreview();});
            var reset=PrototypeUiFactory.Rect("ResetAppearance",previewHolder,new Vector2(.345f,.91f),new Vector2(.65f,.99f),Vector2.zero,Vector2.zero);
            PrototypeUiFactory.Button(reset,"Reset","Original",RestoreOriginalAppearance);
        }
        public void RestoreOriginalAppearance()
        {
            Draft=new CharacterIdentity{Name=Draft.Name};compareInitial=false;
            if(compareButton!=null)compareButton.GetComponentInChildren<UnityEngine.UI.Text>().text="Ver antes";
            RefreshPreview();ShowAppearancePage(2);status.text="Aspecto original restaurado en la vista previa. Guarda para confirmar; el equipo de la mochila se conserva.";
        }
        private CharacterIdentity PreviewIdentity()
        {
            var look=(compareInitial?initialAppearance:Draft).Copy();
            return look.Copy();
        }
    }
}
