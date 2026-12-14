using Edrath.ArtTests;
using Edrath.Character;
using Edrath.Weapons;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
namespace Edrath.UI
{
    internal sealed class CreatorHorizontalMove : MonoBehaviour, IMoveHandler
    {
        public System.Action<int> Step;
        public void OnMove(AxisEventData data)
        {
            if(data.moveDir!=MoveDirection.Left && data.moveDir!=MoveDirection.Right)return;
            data.Use();
            Step(data.moveDir==MoveDirection.Left?-1:1);
        }
    }

    public sealed partial class CharacterCreatorView
    {
        static readonly int[] AppearancePages={2,4,5};
        static readonly string[] AppearanceTabs={"Atuendo","Paleta","Identidad"};
        public static readonly string[] HairNames={"Original","Recogido clásico","Corto clásico","Corto peinado","Corto irregular","Media melena","Coleta baja","Largo suelto","Trenza larga"};
        public static readonly string[] HairColors={"Original","Castaño claro","Ceniza","Negro","Cobrizo","Rubio apagado"};
        public static readonly string[] UpperNames={"Original","Camisa de viaje","Chaqueta","Cuero ligero","Túnica de mago","Jubón oscuro"};
        public static readonly string[] LowerNames={"Original","Pantalón holgado","Cuero cosido","Explorador","Faldones oscuros"};
        public int PreviewDirection=>view;
        public int PreviewMode { get; private set; }
        public Sprite PreviewSprite=>preview!=null?preview.sprite:null;
        private Transform optionHost; private UnityEngine.UI.Button previewModeButton;
        private WeaponVisualSet weaponPreviews; private float previewClock; private string lastPreviewKey;
        private static readonly string[] ModeNames={"reposo","caminar","correr","ataque","defensa","carga","especial","esquiva","daño","caída"};
        private readonly System.Collections.Generic.List<System.Action> appearanceLabels=new System.Collections.Generic.List<System.Action>();
        readonly System.Collections.Generic.List<Button> categories=new();
        readonly System.Collections.Generic.List<(Button value, Button previous, Button next)> rows=new();

        void EnterCategory(int page)
        {
            if(identityPage!=page) ShowAppearancePage(page);
            if(rows.Count>0) EventSystem.current?.SetSelectedGameObject(rows[0].value.gameObject);
        }

        // Keep navigation inside this modal even when the menu underneath is still active.
        void WireCreatorNavigation()
        {
            if(identityPanel==null || ConfirmButton==null || rows.Count==0)return;
            void Link(Selectable item,Selectable up,Selectable down,Selectable left=null,Selectable right=null)
            {
                item.navigation=new Navigation { mode=Navigation.Mode.Explicit,
                    selectOnUp=up,selectOnDown=down,selectOnLeft=left,selectOnRight=right };
            }
            Button At(string path)=>identityPanel.Find(path).GetComponentInChildren<Button>(true);
            var edit=At("Name/OpenNameKeyboard");
            var reset=previewHolder.Find("ResetAppearance").GetComponentInChildren<Button>(true);
            var turn=At("Rotate");
            var listen=At("VoicePreview");
            var weapon=At(apply==null?"StartingWeapon":"PreviewWeapon");
            var back=At("Actions/Cancel");
            var active=categories[System.Array.IndexOf(AppearancePages,identityPage)];
            Link(NameInput,back,categories[0],null,edit);
            Link(edit,back,categories[0],NameInput,compareButton);
            Link(compareButton,turn,turn,edit,reset);
            Link(reset,listen,listen,compareButton,rows[0].value);
            for(int i=0;i<categories.Count;i++)
                Link(categories[i],i==0?edit:categories[i-1],i+1<categories.Count?categories[i+1]:turn);
            for(int i=0;i<rows.Count;i++)
            {
                var up=i==0?active:rows[i-1].value;
                var down=i+1<rows.Count?rows[i+1].value:weapon;
                Link(rows[i].value,up,down);
                Link(rows[i].previous,up,down);
                Link(rows[i].next,up,down);
            }
            Link(turn,compareButton,back,categories[categories.Count-1],listen);
            Link(listen,reset,back,turn,weapon);
            Link(weapon,rows[rows.Count-1].value,ConfirmButton,listen);
            Link(back,turn,active,null,ConfirmButton);
            Link(ConfirmButton,weapon,active,back);
        }

        private void BuildAppearanceOptions(Transform panel)
        {
            var tabs=PrototypeUiFactory.Rect("AppearanceCategories",panel,new Vector2(0,.79f),new Vector2(.70f,.85f),new Vector2(12,0),new Vector2(-12,0));
            var labels=AppearanceTabs;
            for(int i=0;i<labels.Length;i++){int page=AppearancePages[i];var r=PrototypeUiFactory.Rect(labels[i],tabs,new Vector2(i/(float)labels.Length,0),new Vector2((i+1)/(float)labels.Length,1),new Vector2(1,0),new Vector2(-1,0));var button=PrototypeUiFactory.Button(r,"Tab",labels[i],()=>ShowAppearancePage(page));categories.Add(button);
                button.gameObject.AddComponent<CreatorHorizontalMove>().Step=delta=>{if(delta>0)EnterCategory(page);};
                button.GetComponentInChildren<UnityEngine.UI.Text>().fontSize=17;}
            optionHost=PrototypeUiFactory.Rect("AppearanceOptions",panel,new Vector2(0,.19f),new Vector2(.70f,.77f),new Vector2(12,0),new Vector2(-12,0));
            weaponPreviews=Resources.Load<WeaponVisualSet>("WeaponVisualSet");InitializeHeldPreview();ShowAppearancePage(2);
        }
        private void ShowAppearancePage(int page)
        {
            RefreshPagePersonality(page);
            appearanceLabels.Clear();
            rows.Clear();
            foreach(Transform child in optionHost){child.gameObject.SetActive(false);Destroy(child.gameObject);}
            int row=0;
            void Choice(string label,string[] labels,System.Func<int> get,System.Action<int> set){
                var r=PrototypeUiFactory.Rect(label,optionHost,new Vector2(0,1-(row+1)/5f),new Vector2(1,1-row/5f),new Vector2(0,3),new Vector2(0,-3));row++;
                var caption=PrototypeUiFactory.Label(r,"Caption",label,17);caption.color=EdrathUiTheme.Sap;caption.rectTransform.anchorMin=new Vector2(0,.58f);caption.rectTransform.anchorMax=Vector2.one;UnityEngine.UI.Text text=null;
                string CurrentLabel()
                {
                    if(labels==CompleteOutfitLibrary.Profiles && AppearanceCompatibility.TryHistorical(Draft,out var saved))
                        return saved=="forest-h0"?"Histórico · Azabache":"Histórico · Ceniza";
                    int index=get();
                    return index>=0 && index<labels.Length?labels[index]:"Personalizado";
                }
                void Change(int delta)
                {
                    int index=get();
                    if(index<0 || index>=labels.Length) index=delta>0?-1:0;
                    set((index+delta+labels.Length)%labels.Length);
                    text.text=CurrentLabel();
                    // Outfit and palette setters already refresh the sprite cache.
                    if(page==5) RefreshPreview();
                }
                var b=PrototypeUiFactory.Button(r,"Select",CurrentLabel(),()=>Change(1));var value=b.GetComponent<RectTransform>();value.anchorMin=new Vector2(.12f,0);value.anchorMax=new Vector2(.88f,.56f);text=b.GetComponentInChildren<UnityEngine.UI.Text>();text.fontSize=21;
                appearanceLabels.Add(()=>{if(text!=null)text.text=CurrentLabel();});
                var previous=PrototypeUiFactory.Rect("Previous",r,Vector2.zero,new Vector2(.11f,.56f),Vector2.zero,Vector2.zero);var prevButton=PrototypeUiFactory.Button(previous,"PreviousChoice","‹",()=>Change(-1));
                var next=PrototypeUiFactory.Rect("Next",r,new Vector2(.89f,0),new Vector2(1,.56f),Vector2.zero,Vector2.zero);var nextButton=PrototypeUiFactory.Button(next,"NextChoice","›",()=>Change(1));
                rows.Add((b,prevButton,nextButton));
                foreach(var control in new[]{b,prevButton,nextButton})
                    control.gameObject.AddComponent<CreatorHorizontalMove>().Step=Change;
            }
            void GarmentChoice(GarmentSlot slot,string label){
                var catalog=WardrobeCatalogue.Load();if(catalog==null)return;
                var ids=new System.Collections.Generic.List<string>();var names=new System.Collections.Generic.List<string>();
                if(slot==GarmentSlot.Outerwear||(int)slot>3){ids.Add("");names.Add("Ninguno");}
                foreach(var g in catalog.garments)if(g.slot==slot){ids.Add(g.id);names.Add(g.name);}
                Choice(label,names.ToArray(),()=>System.Math.Max(0,ids.IndexOf((Draft.HasWardrobe?Draft.Wardrobe[0]:WardrobeState.FromLegacy(Draft)).Selection(slot).id)),v=>{if(!SelectGarment(slot,ids[v],out var reason))status.text=reason;else status.text=string.IsNullOrEmpty(reason)?"Prenda sustituida. Los cambios son cosméticos.":reason;});
            }
            var sets=new[]{"Ninguno","Viajero","Explorador","Mago"};
            switch(page){
                case 0:case 1:case 4:
                    Choice("Perfil completo",CompleteOutfitLibrary.Profiles,()=>CompleteOutfitLibrary.ProfileFor(Draft),v=>SelectPaletteProfile(v));
                    var note=PrototypeUiFactory.Rect("CompleteProfileNotice",optionHost,new Vector2(0,.10f),new Vector2(1,.69f),Vector2.zero,Vector2.zero);
                    PrototypeUiFactory.Label(note,"Text","Elige un perfil para todos tus atuendos.\n\nNudo de plata recoge el flequillo con una cinta carmesí y un broche de cobre. Gira al Errante para ver el detalle.",18);break;
                case 2:Choice("Atuendo y peinado",CompleteOutfitLibrary.BaseNames,()=>System.Array.IndexOf(CompleteOutfitLibrary.BaseIds,CompleteOutfitLibrary.BaseFor(CompleteOutfitLibrary.OutfitFor(Draft))),v=>SelectCompleteOutfit(CompleteOutfitLibrary.LookId(CompleteOutfitLibrary.BaseIds[v],CompleteOutfitLibrary.ProfileFor(Draft))));break;

                case 5:Choice("Marca prevista",new[]{"Trazo","Runa","Anillo"},()=>Draft.Mark,v=>Draft.Mark=v);Choice("Voz",new[]{"Original","Grave","Suave"},()=>Draft.Voice,v=>Draft.Voice=v);break;
            }
            foreach(var text in optionHost.GetComponentsInChildren<UnityEngine.UI.Text>())EdrathPanelGlyphs.Attach(text);
            WireCreatorNavigation();
        }
        public void SetPreviewDirection(int direction){view=(direction%8+8)%8;RefreshPreview();}
        public void SetPreviewMode(int mode){PreviewMode=(mode%ModeNames.Length+ModeNames.Length)%ModeNames.Length;previewClock=0;lastPreviewKey=null;previewModeButton.GetComponentInChildren<UnityEngine.UI.Text>(true).text="Animación: "+ModeNames[PreviewMode];ShowPreviewFrame();}
        private void Update(){previewClock+=Time.unscaledDeltaTime;ShowPreviewFrame();}
        // Frame 3 contains both hands, the drawn string and the bow in all eight views.
        private bool DrawnBowPortrait => PreviewMode==0 && StartingWeapon==WeaponKind.Bow;
        private void ShowPreviewFrame()
        {
            if(library==null||Draft==null||preview==null)return;
            int frame=DrawnBowPortrait?3:Mathf.FloorToInt(previewClock*(PreviewMode==0?5:PreviewMode==1?10:14))%8;
            string key=view+":"+PreviewMode+":"+frame+":"+StartingWeapon;if(key==lastPreviewKey)return;lastPreviewKey=key;
            Sprite source;
            if(DrawnBowPortrait)source=weaponPreviews.Pose(WeaponKind.Bow,view,frame);
            else if(PreviewMode<=2)source=library.Motion.Frame((PixelGait)PreviewMode,view,frame);
            else if(PreviewMode>=7)source=library.Actions.Frame(PreviewMode==7?CharacterAction.Dodge:PreviewMode==8?CharacterAction.Hurt:CharacterAction.Death,view,frame);
            else if(PreviewMode==4)source=library.Motion.Frame(PixelGait.Idle,view,0);
            // Inspect modular equipment on the existing unarmed action poses. Weapon
            // combat PNGs already contain a weapon (sometimes in the other hand), so
            // adding a right-hand prop to those would duplicate it. Gameplay keeps its
            // complete weapon-specific animation set; this panel never simulates combat.
            else source=library.Actions.Frame(CharacterAction.Attack,view,PreviewMode==5?3:frame);
            previewRawSprite=source;preview.sprite=previewCache.Resolve(source,view);
        }
    }
}
