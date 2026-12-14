using System.Collections.Generic;
using Edrath.InputSystem;
using Edrath.UI;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace Edrath.Inventory
{
    // Only the identity of seen items is retained. InventoryUseController owns payment and interruption.
    internal sealed class ConsumableBelt
    {
        readonly InventoryRuntimeBinding actor;
        readonly List<ItemDefinition> entries=new();
        readonly RectTransform root;
        readonly Image[] icons=new Image[3];
        readonly Text[] counts=new Text[3];
        readonly Text title,help;
        readonly string[] shown=new string[3];
        int cursor;
        bool dirty=true;
        public ConsumableBelt(Transform owner,InventoryRuntimeBinding source)
        {
            actor=source;
            root=PrototypeUiFactory.Rect("ConsumableBelt",owner,Vector2.zero,Vector2.zero,new Vector2(16,12),new Vector2(252,116));
            InkboundArt.Wash(root,"Wash",EdrathUiTheme.Hex(0x0A1219,.94f));
            RectTransform Box(string id,Transform parent,float x,float y,float w,float h)=>
                PrototypeUiFactory.Rect(id,parent,Vector2.zero,Vector2.zero,new Vector2(x,y),new Vector2(x+w,y+h));
            Text Caption(RectTransform rect,int size){
                var t=PrototypeUiFactory.Label(rect,"Text","",size);
                t.alignment=TextAnchor.MiddleCenter;t.raycastTarget=false;t.resizeTextForBestFit=true;t.resizeTextMinSize=10;t.resizeTextMaxSize=size;
                return t;
            }
            title=Caption(Box("SelectedItem",root,5,79,226,23),16);
            help=Caption(Box("Commands",root,4,2,228,21),14);
            for(int i=0;i<3;i++){
                int side=i-1,w=i==1?56:40;
                var slot=Box("Pocket"+i,root,118+side*70-w/2,51-w/2,w,w);
                var halo=Box("Glow",slot,-6,-6,w+12,w+12);
                InkboundArt.Wash(halo,i==1?"Bloom":"Aura",i==1?Color.white:EdrathUiTheme.Hex(0x476064,.56f));
                int inset=i==1?4:0;
                var image=Box("Item",slot,inset,inset,w-2*inset,w-2*inset).gameObject.AddComponent<Image>();
                image.preserveAspect=true;image.raycastTarget=false;icons[i]=image;
                var tag=Box("Quantity",slot,w-8,-1,22,20);
                InkboundArt.Wash(tag,"Wash",EdrathUiTheme.Ink);
                counts[i]=Caption(tag,14);
            }
            actor.Session.Changed+=Changed;
        }
        void Changed()=>dirty=true;
        public void Dispose(){if(actor!=null&&actor.Session!=null)actor.Session.Changed-=Changed;}
        public void Tick(GameplayInputReader reader,bool visible)
        {
            var bag=actor.Session;
            if(dirty){
                dirty=false;
                foreach(var d in ItemCatalogue.All)
                    if(d.Category==ItemCategory.Consumable&&d.Effect!=ItemEffect.None&&bag.Count(d.Id)>0&&!entries.Contains(d))entries.Add(d);
            }
            visible&=entries.Count>0;
            if(root.gameObject.activeSelf!=visible)root.gameObject.SetActive(visible);
            if(!visible)return;
            var map=reader?.RuntimeActions?.FindActionMap(GameplayInputReader.MapName);
            bool Press(string action)=>reader!=null&&!reader.GameplayBlocked&&map?.FindAction(action)?.WasPressedThisFrame()==true;
            if(Press("BeltPrevious"))cursor=(cursor+entries.Count-1)%entries.Count;
            else if(Press("BeltNext"))cursor=(cursor+1)%entries.Count;
            var item=entries[cursor];
            if(Press("BeltUse"))actor.Use.TryUse(item.Id);
            bool pad=EdrathMenuInputHints.UsesGamepad;
            string Key(string name){
                var action=map?.FindAction(name);
                if(action!=null)for(int j=0;j<action.bindings.Count;j++){
                    var b=action.bindings[j];if(!EdrathControlPreferences.IsDevice(b,pad)||string.IsNullOrEmpty(b.effectivePath))continue;
                    switch(b.effectivePath){
                        case "<Gamepad>/dpad/left":return "←";
                        case "<Gamepad>/dpad/right":return "→";
                        case "<Gamepad>/dpad/down":return "↓";
                        default:return pad?(EdrathDeviceUsage.PadButton(b.effectivePath)??action.GetBindingDisplayString(j)):action.GetBindingDisplayString(j);
                    }
                }
                return "—";
            }
            bool ready=actor.Use.CanUse(item.Id);
            title.text=item.Name;title.color=ready?EdrathUiTheme.Ivory:EdrathUiTheme.Muted;
            string status=actor.Use.Phase==InventoryUsePhase.Preparing?"Usando…":bag.Count(item.Id)==0?"Agotado":ready?"Usar":actor.Use.UnavailableHint(item.Effect);
            var previous=Key("BeltPrevious");
            var next=Key("BeltNext");
            var use=Key("BeltUse");
            string cycle=previous=="—"&&next=="—"?"":previous+" / "+next+"  ·  ";
            help.text=cycle+(use=="—"?(ready?"Sin asignar":status):use+"  "+status);
            for(int i=0;i<3;i++){
                bool active=i==1||entries.Count>=3||i==2&&entries.Count==2;
                var slot=icons[i].transform.parent.gameObject;
                if(slot.activeSelf!=active)slot.SetActive(active);
                if(!active)continue;
                var d=entries[(cursor+i-1+entries.Count)%entries.Count];
                if(shown[i]!=d.Id){
                    shown[i]=d.Id;icons[i].sprite=Edrath.UI.InkboundArt.Item(d.Id);
                    icons[i].enabled=icons[i].sprite!=null;
                }
                int count=bag.Count(d.Id);
                counts[i].text=count.ToString();counts[i].color=count>0?EdrathUiTheme.Ivory:Color.red;
                icons[i].color=count==0?Color.gray:i==1?Color.white:EdrathUiTheme.Sap;
            }
        }
    }
}
