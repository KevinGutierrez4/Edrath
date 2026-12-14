using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Edrath.UI
{
    public sealed partial class CharacterCreatorView
    {
        CreatorNameKeyboard nameKeyboard;
        void BuildNameEntry()
        {
            NameInput.onValidateInput+=(text,index,c)=>CreatorNameKeyboard.Valid(c)?c:'\0';
            NameInput.gameObject.AddComponent<EdrathMenuCancelRelay>();
            var row=NameInput.transform.parent;
            var r=PrototypeUiFactory.Rect("OpenNameKeyboard",row,new Vector2(.64f,.66f),Vector2.one,Vector2.zero,Vector2.zero);
            PrototypeUiFactory.Button(r,"EditNameWithController","Editar",OpenNameKeyboard).GetComponentInChildren<Text>().fontSize=15;
        }
        public void OpenNameKeyboard()
        {
            if(nameKeyboard!=null)return;NameInput.DeactivateInputField();
            nameKeyboard=CreatorNameKeyboard.Open(transform,NameInput.text,value=>{NameInput.text=value;Draft.Name=value;},()=>nameKeyboard=null);
        }
    }
    public sealed class EdrathCharacterNameField:InputField
    {
        void Update(){if(EdrathMenuInputHints.UsesGamepad&&isFocused)DeactivateInputField();}
        public override void OnSelect(BaseEventData data)
        {
            // InputField normally enters text editing on selection, consuming dpad
            // navigation as caret movement. Gamepad selection must remain navigable.
            if(EdrathMenuInputHints.UsesGamepad){DoStateTransition(SelectionState.Selected,false);return;}
            base.OnSelect(data);
        }
        public override void OnSubmit(BaseEventData data)
        {if(EdrathMenuInputHints.UsesGamepad){DeactivateInputField();GetComponentInParent<CharacterCreatorView>()?.OpenNameKeyboard();return;}base.OnSubmit(data);}
    }

    public sealed class CreatorNameKeyboard:MonoBehaviour
    {
        readonly Dictionary<Selectable,bool> prior=new Dictionary<Selectable,bool>();
        string buffer;Text display,error;RectTransform board;Action<string> commit;Action closed;GameObject focus;
        readonly List<Button> letters=new List<Button>();bool upper=true;int born;
        const string Alphabet="ABCDEFGHIJKLMNÑOPQRSTUVWXYZÁÉÍÓÚÜ0123456789";
        public string Value=>buffer;
        public static bool Valid(char c)=>char.IsLetterOrDigit(c)||c==' '||c=='-'||c=='\'';
        public static bool ValidName(string value)
        {if(string.IsNullOrWhiteSpace(value)||value.Trim().Length>24)return false;bool letter=false;foreach(char c in value){if(!Valid(c))return false;letter|=char.IsLetterOrDigit(c);}return letter;}
        public static CreatorNameKeyboard Open(Transform parent,string initial,Action<string> accepted,Action dismissed)
        {
            var r=PrototypeUiFactory.Rect("TravelerNameKeyboard",parent,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
            r.gameObject.AddComponent<Image>().color=new Color32(5,10,13,245);
            var k=r.gameObject.AddComponent<CreatorNameKeyboard>();k.buffer=initial;k.commit=accepted;k.closed=dismissed;k.born=Time.frameCount;k.focus=EventSystem.current?.currentSelectedGameObject;
            foreach(var selectable in parent.GetComponentsInChildren<Selectable>(true)){k.prior[selectable]=selectable.interactable;selectable.interactable=false;}
            k.Build();if(Keyboard.current!=null)Keyboard.current.onTextInput+=k.Typed;return k;
        }
        static RectTransform R(Transform p,string id,float x,float y,float w,float h)=>PrototypeUiFactory.Rect(id,p,new Vector2(0,1),new Vector2(0,1),new Vector2(x,-y-h),new Vector2(x+w,-y));
        Button B(string id,string label,float x,float y,float w,Action action)
        {var b=PrototypeUiFactory.Button(R(board,id,x,y,w,47),id,label,()=>action());b.GetComponentInChildren<Text>().fontSize=22;return b;}
        void Build()
        {
            board=PrototypeUiFactory.Rect("KeyboardBoard",transform,Vector2.one*.5f,Vector2.one*.5f,new Vector2(-450,-315),new Vector2(450,315));
            EdrathUiTheme.Frame(board,EdrathUiTheme.Hex(0x101A1B),EdrathUiTheme.Brass);EdrathBotanicalOrnament.Attach(board);
            PrototypeUiFactory.Label(R(board,"Title",25,16,850,45),"Text","EL NOMBRE DEL VIAJERO",28);
            display=PrototypeUiFactory.Label(R(board,"Name",25,75,850,54),"Text",buffer,29);display.supportRichText=false;
            for(int i=0;i<Alphabet.Length;i++){char letter=Alphabet[i];letters.Add(B("Key"+i,letter.ToString(),25+(i%10)*85,150+(i/10)*54,78,()=>Add(upper?letter:char.ToLowerInvariant(letter))));}
            B("Case","Mayús",280,366,125,()=>{upper=!upper;for(int i=0;i<letters.Count;i++)letters[i].GetComponentInChildren<Text>().text=(upper?Alphabet[i]:char.ToLowerInvariant(Alphabet[i])).ToString();});
            B("Space","Espacio",415,366,225,()=>Add(' '));B("Delete","Borrar",650,366,225,Delete);
            error=PrototypeUiFactory.Label(R(board,"Validation",25,432,850,50),"Text","Hasta 24 caracteres · puedes usar también el teclado físico.",16);
            B("CancelName","Cancelar",25,525,245,Cancel);B("ConfirmName","Confirmar nombre",475,525,390,Accept);
            foreach(var text in GetComponentsInChildren<Text>())EdrathPanelGlyphs.Attach(text);
            EventSystem.current?.SetSelectedGameObject(letters[0].gameObject);
        }
        public void Add(char c){if(Valid(c)&&buffer.Length<24){buffer+=c;Refresh();}}
        public void Delete(){if(buffer.Length>0){buffer=buffer.Substring(0,buffer.Length-1);Refresh();}}
        void Typed(char c){if(!char.IsControl(c))Add(c);}
        void Refresh(){display.text=buffer;error.text=buffer.Length+" / 24 caracteres";}
        public void Accept(){string name=buffer.Trim();if(!ValidName(name)){error.text="Escribe un nombre de 1 a 24 caracteres con letras o números.";return;}commit?.Invoke(name);Finish();}
        public void Cancel()=>Finish();
        void Finish(){foreach(var item in prior)if(item.Key!=null)item.Key.interactable=item.Value;prior.Clear();closed?.Invoke();if(focus!=null&&focus.activeInHierarchy)EventSystem.current?.SetSelectedGameObject(focus);gameObject.SetActive(false);Destroy(gameObject);}
        void Update(){var rect=((RectTransform)transform).rect;board.localScale=Vector3.one*Mathf.Min(1,(rect.width-20)/900,(rect.height-20)/630);if(Time.frameCount<=born+1)return;if(Keyboard.current?.backspaceKey.wasPressedThisFrame==true)Delete();if(Keyboard.current?.escapeKey.wasPressedThisFrame==true||Gamepad.current?.buttonEast.wasPressedThisFrame==true)Cancel();else if(Keyboard.current?.enterKey.wasPressedThisFrame==true)Accept();}
        void OnDestroy(){if(Keyboard.current!=null)Keyboard.current.onTextInput-=Typed;foreach(var item in prior)if(item.Key!=null)item.Key.interactable=item.Value;}
    }
}
