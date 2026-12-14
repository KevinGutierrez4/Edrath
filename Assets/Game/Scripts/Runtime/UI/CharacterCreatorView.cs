using Edrath.Character;
using Edrath.SceneFlow;
using Edrath.Weapons;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Edrath.UI
{
    public sealed partial class CharacterCreatorView : MonoBehaviour
    {
        public CharacterIdentity Draft { get; private set; }
        public UnityEngine.UI.Button ConfirmButton { get; private set; }
        public UnityEngine.UI.InputField NameInput { get; private set; }
        private UnityEngine.UI.Text status;
        private System.Action cancel;
        private System.Action<CharacterIdentity> apply;
        private readonly CompleteOutfitSpriteCache previewCache = new CompleteOutfitSpriteCache();
        private UnityEngine.UI.Image preview;
        private UnityEngine.UI.Text previewNote;
        private CharacterVisualLibrary library;
        private int view;
        public WeaponKind StartingWeapon { get; private set; }
        public bool LaunchCampaign { get; set; }
        private RectTransform previewHolder;
        public static CharacterCreatorView Open(CharacterIdentity initial, System.Action onCancel, System.Action<CharacterIdentity> onApply = null)
        {
            var canvas = PrototypeUiFactory.Overlay("CharacterCreator", 170);
            var creator = canvas.gameObject.AddComponent<CharacterCreatorView>(); creator.Draft = initial.Copy(); creator.cancel = onCancel; creator.apply = onApply; creator.Build(); return creator;
        }
        private void Build()
        {
            var bg = gameObject.AddComponent<UnityEngine.UI.Image>(); bg.color = PrototypeUiFactory.Ink;
            var panel = PrototypeUiFactory.Rect("CreatorPanel", transform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-420, -340), new Vector2(420, 340));
            var previewRect = PrototypeUiFactory.Rect("AppearancePreview", panel, new Vector2(.72f, .51f), new Vector2(1, .94f), Vector2.zero, new Vector2(-12, 0));
            previewHolder = previewRect;
            var spriteRect = PrototypeUiFactory.Rect("Sprite", previewRect, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-80, -80), new Vector2(80, 80));
            preview = spriteRect.gameObject.AddComponent<UnityEngine.UI.Image>(); preview.preserveAspect = true; preview.raycastTarget = false;
            library = Resources.Load<CharacterVisualLibrary>("CharacterVisualLibrary");
            var rotateRect = PrototypeUiFactory.Rect("Rotate", panel, new Vector2(.73f, .35f), new Vector2(.99f, .42f), Vector2.zero, Vector2.zero);
            PrototypeUiFactory.Button(rotateRect, "Turn", "Girar vista", () => { view = (view + 1) % 8; RefreshPreview(); });
            var motionRect=PrototypeUiFactory.Rect("PreviewMode",panel,new Vector2(.73f,.43f),new Vector2(.99f,.50f),Vector2.zero,Vector2.zero);
            motionRect.gameObject.SetActive(false);
            previewModeButton=PrototypeUiFactory.Button(motionRect,"CyclePreview","Animación: reposo",()=>SetPreviewMode((PreviewMode+1)%ModeNames.Length));
            var voiceRect = PrototypeUiFactory.Rect("VoicePreview", panel, new Vector2(.73f, .26f), new Vector2(.99f, .33f), Vector2.zero, Vector2.zero);
            PrototypeUiFactory.Button(voiceRect, "Listen", "Escuchar voz", () => CharacterVoice.Preview(Draft.Voice));
            if (apply == null)
            {
                var weaponRect = PrototypeUiFactory.Rect("StartingWeapon", panel, new Vector2(.73f, .17f), new Vector2(.99f, .24f), Vector2.zero, Vector2.zero);
                UnityEngine.UI.Text weaponText = null;
                var weaponButton = PrototypeUiFactory.Button(weaponRect, "ChooseWeapon", "Arma: Bastón", () => { StartingWeapon = (WeaponKind)(((int)StartingWeapon + 1) % 4); weaponText.text = "Arma: " + new[] { "Bastón", "Hacha", "Estoque", "Arco" }[(int)StartingWeapon]; });
                weaponText = weaponButton.GetComponentInChildren<UnityEngine.UI.Text>();
            }
            else
            {
                var current=FindAnyObjectByType<WeaponCombat>();if(current!=null)StartingWeapon=current.Equipped;
                var weaponRect=PrototypeUiFactory.Rect("PreviewWeapon",panel,new Vector2(.73f,.17f),new Vector2(.99f,.24f),Vector2.zero,Vector2.zero);
                UnityEngine.UI.Text label=null;var button=PrototypeUiFactory.Button(weaponRect,"ChoosePreviewWeapon","Vista: "+StartingWeapon,()=>{StartingWeapon=(WeaponKind)(((int)StartingWeapon+1)%4);label.text="Vista: "+StartingWeapon;lastPreviewKey=null;});label=button.GetComponentInChildren<UnityEngine.UI.Text>();
            }
            var noteRect = PrototypeUiFactory.Rect("PreviewNote", panel, new Vector2(.73f, .01f), new Vector2(.99f, .16f), Vector2.zero, Vector2.zero);
            previewNote = PrototypeUiFactory.Label(noteRect, "Text", "", 17);
            var title = Row(panel, "Title", 0); PrototypeUiFactory.Label(title, "Heading", "CREAR PROTAGONISTA", 28);
            var nameRow = Row(panel, "Name", 1); PrototypeUiFactory.Label(nameRow, "Caption", "Nombre").rectTransform.anchorMax = new Vector2(.35f, 1);
            var fieldRect = PrototypeUiFactory.Rect("NameInput", nameRow, new Vector2(.36f, 0), Vector2.one, Vector2.zero, Vector2.zero);
            fieldRect.gameObject.AddComponent<UnityEngine.UI.Image>().color = new Color32(48, 57, 64, 255);
            NameInput = fieldRect.gameObject.AddComponent<EdrathCharacterNameField>(); NameInput.textComponent = PrototypeUiFactory.Label(fieldRect, "Text", Draft.Name);
            NameInput.characterLimit = 24; NameInput.text = Draft.Name; NameInput.onValueChanged.AddListener(v => Draft.Name = v);
            BuildAppearanceOptions(panel);
            status = PrototypeUiFactory.Label(Row(panel, "Status", 11), "Text", "Opciones cosméticas. La marca aparecerá en la introducción.", 17);
            var buttons = Row(panel, "Actions", 12);
            var back = PrototypeUiFactory.Button(buttons, "Cancel", apply==null?"Volver":"Cancelar", () => { cancel?.Invoke(); Destroy(gameObject); });
            back.GetComponent<RectTransform>().anchorMax = new Vector2(.3f, 1);
            ConfirmButton = PrototypeUiFactory.Button(buttons, "Confirm", apply==null?"Comenzar":"Guardar", Confirm);
            ConfirmButton.GetComponent<RectTransform>().anchorMin = new Vector2(.35f, 0);
            BuildWardrobeTools();BuildPersonality(panel);BuildNameEntry();
            WireCreatorNavigation();
            EventSystem.current?.SetSelectedGameObject(categories[0].gameObject);
            RefreshPreview();
        }
        private static RectTransform Row(Transform parent, string name, int index)
        {
            float top = -index * 50;
            return PrototypeUiFactory.Rect(name, parent, new Vector2(0, 1), new Vector2(.7f, 1), new Vector2(12, top - 44), new Vector2(-12, top));
        }
        private void Option(Transform panel, int index, string label, string[] names, System.Func<int> get, System.Action<int> set)
        {
            var row = Row(panel, label, index);
            PrototypeUiFactory.Label(row, "Caption", label).rectTransform.anchorMax = new Vector2(.4f, 1);
            UnityEngine.UI.Text text = null;
            var b = PrototypeUiFactory.Button(row, "Select", names[get()], () => { set((get() + 1) % names.Length); text.text = names[get()]; RefreshPreview(); });
            b.GetComponent<RectTransform>().anchorMin = new Vector2(.42f, 0); text = b.GetComponentInChildren<UnityEngine.UI.Text>();
        }
        public void Confirm()
        {
            try
            {
                Draft.Name = Draft.Name?.Trim();if(!CreatorNameKeyboard.ValidName(Draft.Name))throw new System.ArgumentException("Escribe un nombre de 1 a 24 caracteres, con letras o números.");if(AppearanceCompatibility.Resolve(Draft).Exact){Draft.CompleteOutfit=CompleteOutfitLibrary.OutfitFor(Draft);Draft.FullLookVersion=1;} Draft.Validate();if(!Draft.HasWardrobe)Draft.Wardrobe=new[]{WardrobeState.FromLegacy(Draft)};
                AppearanceProfileStore.Save(Draft);
                if (apply != null) { apply(Draft.Copy()); Destroy(gameObject); return; }
                var boot = Bootstrap.Instance; boot.SetCharacter(Draft); boot.SetStartingWeapon(StartingWeapon);
                if (!(LaunchCampaign?boot.BeginPrologue():boot.BeginPrototype())) { status.text = "No se pudo abrir el escenario; vuelve a intentarlo."; return; }
                Destroy(gameObject);
            }
            catch (System.ArgumentException e) { status.text = e.Message; }
            catch (System.IO.IOException e) { status.text = "No se pudo guardar la apariencia: " + e.Message; }
            catch (System.UnauthorizedAccessException) { status.text = "No hay acceso al perfil; cambios sin confirmar."; }
        }
        private void RefreshPreview()
        {
            var display = PreviewIdentity(); display.Name = "Vista previa"; previewCache.SetIdentity(display);
            lastPreviewKey=null; ShowPreviewFrame();
            previewNote.text = "Marca prevista: " + new[] { "Trazo |", "Runa +", "Anillo O" }[Draft.Mark] + "\n"+(compareInitial?"Comparación: aspecto al abrir.":"La protección equipada conserva tu aspecto.");
            var compatibility=AppearanceCompatibility.Resolve(Draft);if(!compatibility.Exact)previewNote.text+="\n"+compatibility.Notice;
            foreach(var refresh in appearanceLabels)refresh();
        }
        private void OnDestroy(){previewCache.Dispose();ReleaseHeldPreview();}
        private void LateUpdate()
        {
            LayoutPersonality();
            var backdrop=transform.Find("IdentityBackdrop");if(backdrop!=null&&backdrop.gameObject.activeSelf)backdrop.gameObject.SetActive(false);
            if (preview == null || preview.sprite == null) return;
            float scale = GetComponent<Canvas>().scaleFactor;
            var size=preview.sprite.rect.size;
            // Weapon frames include extra transparent margins. Align the feet to the
            // idle pose and keep the same integer pixel scale when switching weapons.
            var reference=DrawnBowPortrait?library.Motion.Frame(Edrath.ArtTests.PixelGait.Idle,view,0):preview.sprite;
            var bounds=reference.rect.size;
            int pixels=Mathf.Max(1,Mathf.FloorToInt(Mathf.Min(previewHolder.rect.width*scale/bounds.x,previewHolder.rect.height*scale/bounds.y)));
            float ratio=pixels/Mathf.Max(.01f,scale);
            preview.rectTransform.sizeDelta=size*ratio;
            preview.rectTransform.anchoredPosition=DrawnBowPortrait
                ? (reference.pivot-bounds*.5f-preview.sprite.pivot+size*.5f)*ratio : Vector2.zero;
            UpdateHeldPreview(ratio);
        }
    }
}
