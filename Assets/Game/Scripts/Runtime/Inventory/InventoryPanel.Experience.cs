using System;
using System.Text;
using Edrath.Character;
using Edrath.UI;
using Edrath.Weapons;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Edrath.Inventory
{
    public sealed partial class InventoryPanel
    {
        bool Fav(string id)=>id!=null&&PlayerPrefs.GetInt(EdrathOptionsSettings.KeyPrefix+"Fav."+id,0)==1;
        void ToggleFavorite()
        {
            if(selected==null)return;
            PlayerPrefs.SetInt(EdrathOptionsSettings.KeyPrefix+"Fav."+selected,Fav(selected)?0:1);
            PlayerPrefs.Save();Refresh();
        }
        int sortOrder;bool compareEquipment;RectTransform discardDialog;GameObject discardFocus;
        string lastDeviceGuide;
        string inspectedId;bool inspectedComparison;
        void UpdateInspectorReading()
        {
            if(!open||externalContext||itemScroll==null)return;
            if(InventoryVisible&&!loadout&&discardPending==null&&
               (UnityEngine.InputSystem.Keyboard.current?.fKey.wasPressedThisFrame==true||
                UnityEngine.InputSystem.Gamepad.current?.rightStickButton.wasPressedThisFrame==true))ToggleFavorite();
            var system=EventSystem.current;if(EdrathMenuInputHints.UsesGamepad&&system!=null&&system.currentSelectedGameObject==null)
            {
                UnityEngine.UI.Button target=discardDialog.gameObject.activeSelf?buttons["CancelDiscard"]:FirstItemAction();
                if(loadout)target=cells[loadoutIndex];
                if(target==null){int n=visible.FindIndex(d=>d.Id==selected)-page*12;target=n>=0&&n<cells.Count?cells[n]:buttons["CloseInventory"];}
                if(target.IsActive()&&target.IsInteractable())system.SetSelectedGameObject(target.gameObject);
            }
            if(discardDialog.gameObject.activeSelf)return;float axis=EdrathReadingInput.Axis();if(Mathf.Abs(axis)<.01f)return;
            float overflow=Mathf.Max(1,itemScroll.content.rect.height-itemScroll.viewport.rect.height);
            itemScroll.verticalNormalizedPosition=Mathf.Clamp01(itemScroll.verticalNormalizedPosition+axis*300*Time.unscaledDeltaTime/overflow);
        }
        void RefreshDeviceLabels()
        {
            string guide=EdrathMenuInputHints.Current;
            var reader=player!=null?player.InputSource as Edrath.InputSystem.GameplayInputReader:null;
            string close=Edrath.Learning.GuideControls.Display(reader,"Inventory",EdrathMenuInputHints.UsesGamepad);
            bool assigned=reader?.RuntimeActions?.FindActionMap(Edrath.InputSystem.GameplayInputReader.MapName)?.FindAction("Inventory")!=null;
            string key=guide+"\n"+close;if(key==lastDeviceGuide)return;lastDeviceGuide=key;
            var launch=transform.Find("InventoryEntry");if(launch!=null){var text=launch.GetComponentInChildren<UnityEngine.UI.Text>();text.text=assigned?close+" · Mochila":"Mochila";text.fontSize=15;}
            if(message!=null)message.text=assigned?"Elige un objeto · "+close+": cerrar":"Elige un objeto";
            if(contextLabel!=null)contextLabel.text=guide;
        }
        void BuildExperience()
        {
            Button(panel,"Loadout","Equipamiento",388,137,192,29,OpenLoadout);
            Button(panel,"SortItems","Orden: nombre",214,137,166,29,()=>{ExitLoadout();sortOrder=(sortOrder+1)%4;page=0;Refresh();});
            Button(panel,"CompareSelected","Comparar",812,434,186,36,()=>{compareEquipment=!compareEquipment;Refresh();});
            discardDialog=Rect(panel,"DiscardConfirmation",210,207,620,235);
            EdrathPanelStyle.Plate(discardDialog,"ConfirmationBorder",0,0,620,235,EdrathUiTheme.Hex(0x151D1C));
            var shade=discardDialog.gameObject.AddComponent<UnityEngine.UI.Image>();shade.color=new Color32(12,19,18,255);shade.raycastTarget=true;
            var text=PrototypeUiFactory.Label(Rect(discardDialog,"DiscardQuestion",24,22,572,112),"Text","",20);EdrathPanelGlyphs.Attach(text);
            Button(discardDialog,"CancelDiscard","Conservar",24,160,275,45,CancelDiscard);
            Button(discardDialog,"ConfirmDiscard","Descartar 1",321,160,275,45,()=>{string id=discardPending;CancelDiscard();if(id==selected)Act(()=>id.StartsWith("find.")?binding.Session.Recycle(id):binding.Session.Discard(id,1,true));});
            discardDialog.gameObject.SetActive(false);
        }
        void ConfirmDiscard()
        {
            if(selected==null||!CanMutate)return;var d=ItemCatalogue.Get(selected);
            if(d.Protected||d.Category==ItemCategory.Weapon||binding.Session.IsWorn(selected))return;
            discardPending=selected;discardFocus=EventSystem.current?.currentSelectedGameObject;
            bool recycle=selected.StartsWith("find.");buttons["ConfirmDiscard"].GetComponentInChildren<UnityEngine.UI.Text>(true).text=recycle?"Desmontar":"Descartar 1";discardDialog.Find("DiscardQuestion/Text").GetComponent<UnityEngine.UI.Text>().text=recycle?"¿Desmontar "+d.Name+"?\nRecuperás "+(1+(int)d.Rarity)+" esquirlas de hierro.":"¿Descartar 1 × "+d.Name+"?\nEsta unidad se perderá. El resto de la pila se conserva.";
            discardDialog.SetAsLastSibling();discardDialog.gameObject.SetActive(true);
            foreach(var b in panel.GetComponentsInChildren<UnityEngine.UI.Selectable>(true))if(!b.transform.IsChildOf(discardDialog))b.interactable=false;
            EventSystem.current?.SetSelectedGameObject(buttons["CancelDiscard"].gameObject);
        }
        void CancelDiscard()
        {discardPending=null;if(discardDialog!=null)discardDialog.gameObject.SetActive(false);foreach(var b in panel.GetComponentsInChildren<UnityEngine.UI.Selectable>(true))b.interactable=true;Refresh();if(discardFocus!=null&&discardFocus.activeInHierarchy)EventSystem.current?.SetSelectedGameObject(discardFocus);discardFocus=null;}
        void RefreshExperience()
        {
            buttons["SortItems"].GetComponentInChildren<UnityEngine.UI.Text>().text="Orden: "+new[]{"nombre","rareza","cantidad","favoritos"}[sortOrder];
            int activeCategories=0;for(int i=0;i<6;i++)
            {
                bool any=mode!="Inventario";foreach(var d in ItemCatalogue.All)if((int)d.Category==i&&binding.Session.Count(d.Id)>0){any=true;break;}
                buttons["Category"+i].transform.parent.gameObject.SetActive(any);if(any)activeCategories++;
            }
            int tab=0;for(int i=0;i<6;i++)if(buttons["Category"+i].gameObject.activeInHierarchy){float width=992f/Mathf.Max(1,activeCategories);EdrathPanelStyle.Place((RectTransform)buttons["Category"+i].transform.parent,24+tab++*width,89,width-6,39);}
            if(loadout||selected==null)return;var item=ItemCatalogue.Get(selected);bool gear=item.Category==ItemCategory.Weapon||Gear.Wearable(selected);
            Show("CompareSelected",mode=="Inventario"&&gear);buttons["CompareSelected"].GetComponentInChildren<UnityEngine.UI.Text>().text=compareEquipment?"Ver descripción":"Comparar";
            if(mode=="Inventario")
            {
                EdrathPanelStyle.Place((RectTransform)buttons["UseSelected"].transform.parent,620,434,gear?180:378,36);
                if(gear&&compareEquipment)detail.text=Comparison(selected);
                else if(ForestSmith.Supply(selected))detail.text+="\n\nBolsa de materiales · no ocupa espacio.";
                else if(selected.StartsWith("forge."))detail.text+="\n\nPieza única de forja · protegida.";
                else if(item.Protected)detail.text+="\n\nObjeto protegido: conserva su función y registro de misión. No se vende ni se descarta.";
                else if(item.Category==ItemCategory.Material)detail.text+="\n\nFabricación y mejoras: visita una mesa de trabajo o herrería. Los materiales de la cartera no ocupan espacios.";
            }
            if(discardDialog.gameObject.activeSelf)foreach(var b in buttons.Values)if(!b.transform.IsChildOf(discardDialog))b.interactable=false;
            contextLabel.text=EdrathMenuInputHints.Current+"\n"+(EdrathMenuInputHints.UsesGamepad?"Stick derecho: leer la descripción":"Rueda / Re Pág / Av Pág: leer la descripción");
            if(inspectedId!=selected||inspectedComparison!=compareEquipment){itemScroll.verticalNormalizedPosition=1;inspectedId=selected;inspectedComparison=compareEquipment;}
            RefreshInventoryNavigation();
        }
        UnityEngine.UI.Button FirstItemAction()
        {foreach(string id in new[]{"UseSelected","CompareSelected","CraftSelected","BuySelected","SellSelected","DiscardSelected","Upgrade0","UpgradeArmor"}){var b=buttons[id];if(b.IsActive()&&b.IsInteractable())return b;}return null;}
        void FocusItemActions()
        {var action=FirstItemAction();if(action!=null&&!(Edrath.InputSystem.EdrathDeviceUsage.Device is UnityEngine.InputSystem.Mouse))EventSystem.current?.SetSelectedGameObject(action.gameObject);}
        void RefreshInventoryNavigation()
        {
            var actions=new System.Collections.Generic.List<UnityEngine.UI.Button>();foreach(string id in new[]{"UseSelected","CompareSelected","CraftSelected","BuySelected","SellSelected","DiscardSelected","Upgrade0","Upgrade1","Upgrade2","UpgradeArmor"})if(buttons[id].IsActive()&&buttons[id].IsInteractable())actions.Add(buttons[id]);
            int selectedRow=visible.FindIndex(d=>d.Id==selected)-page*12;var row=selectedRow>=0&&selectedRow<cells.Count?cells[selectedRow]:cells[0];
            for(int i=0;i<cells.Count;i++)if(cells[i].IsActive())
            {
                var nav=cells[i].navigation;nav.mode=UnityEngine.UI.Navigation.Mode.Explicit;nav.selectOnUp=i>=2?cells[i-2]:buttons[i==1&&InventoryVisible?"Loadout":"SortItems"];nav.selectOnDown=i+2<Mathf.Min(cells.Count,visible.Count-page*12)?cells[i+2]:buttons["AllItems"];nav.selectOnLeft=i%2==1?cells[i-1]:buttons["AllItems"];nav.selectOnRight=i%2==0&&cells[i+1].IsActive()?cells[i+1]:actions.Count>0?actions[0]:buttons["CloseInventory"];cells[i].navigation=nav;
            }
            for(int i=0;i<actions.Count;i++){var nav=actions[i].navigation;nav.mode=UnityEngine.UI.Navigation.Mode.Explicit;nav.selectOnLeft=row;nav.selectOnRight=actions[(i+1)%actions.Count];nav.selectOnUp=i>0?actions[i-1]:buttons["CloseInventory"];nav.selectOnDown=i+1<actions.Count?actions[i+1]:buttons["CloseInventory"];actions[i].navigation=nav;}
        }
        int CompareItems(ItemDefinition a,ItemDefinition b)
        {
            int order=sortOrder==3?Fav(b.Id).CompareTo(Fav(a.Id)):sortOrder==1?b.Rarity.CompareTo(a.Rarity):sortOrder==2?binding.Session.Count(b.Id).CompareTo(binding.Session.Count(a.Id)):0;
            return order!=0?order:string.Compare(a.Name,b.Name,StringComparison.CurrentCultureIgnoreCase);
        }
        public string Comparison(string id)
        {
            var bag=binding.Session;var item=ItemCatalogue.Get(id);var b=new StringBuilder("ACTUAL → SELECCIONADO\n");
            void Row(string label,float current,float next,string unit="",bool lowerBetter=false)
            {float delta=next-current;string color=Mathf.Abs(delta)<.001f?"BBB7A4":(delta>0)^lowerBetter?"AFC69A":"D69A88";b.Append(label).Append(": ").Append(current.ToString("0.##")).Append(" → ").Append(next.ToString("0.##")).Append(unit).Append("  <color=#").Append(color).Append(">").Append(delta>0?"+":"").Append(delta.ToString("0.##")).AppendLine("</color>");}
            if(Gear.Wearable(id)&&!Gear.Chest(id)){
                foreach(var slot in Gear.Slots)if(Gear.Fits(id,slot)){
                    var prior=bag.Worn(slot);
                    int piece=ForestSmith.Slot(id);
                    if(piece>=0){
                        float Stat(string key)=>key=="gear.heart"?6:key=="gear.echo"?6:key=="gear.boots"?5:ForestSmith.Value(key);
                        if(id.StartsWith("find.")||id=="forge.oath"||piece==1||piece==2){
                            if(!string.IsNullOrEmpty(prior)&&!prior.StartsWith("find.")&&prior!="forge.oath"&&prior!="forge.helm"&&prior!="forge.gloves"&&prior!="gear.heart"&&prior!="gear.echo"&&prior!="gear.boots")
                                b.AppendLine("Efectos distintos · revisá ambos atributos");
                            else Row(new[]{"Defensa","Vida","Daño físico","Defensa","Resistencia","Maná","Vida"}[piece],Stat(prior),Stat(id),piece==2||piece==3?"%":"");
                        }
                    }
                    b.AppendLine(Gear.Label(slot)+" · "+(string.IsNullOrEmpty(prior)?"Libre":ItemCatalogue.Get(prior).Name));
                    if(!string.IsNullOrEmpty(prior))b.AppendLine(ItemCatalogue.Get(prior).Description);
                }
                b.AppendLine("Selección · "+item.Description);
            }
            else if(Gear.Chest(id))
            {
                float Protection(string armor)=>string.IsNullOrEmpty(armor)?0:bag.ChestGuard(armor);
                Row("Protección física",Protection(bag.EquippedArmor),Protection(id),"%");Row("Protección contra frío",bag.EquippedArmor=="armor.nivoria"?45:0,id=="armor.nivoria"?45:0,"%");
                b.AppendLine("La protección es reducción de daño; no modifica la vida máxima.");
            }
            else if(item.Category==ItemCategory.Weapon)
            {
                WeaponKind target=WeaponKind.Staff;foreach(WeaponKind kind in Enum.GetValues(typeof(WeaponKind)))if(id==InventoryRuntimeBinding.WeaponId(kind))target=kind;
                b.AppendLine(combat.Definition.DisplayName+" → "+combat.Catalogue.Get(target).DisplayName);
                var now=combat.Progression.Resolve(combat.Definition,WeaponMove.Basic);var next=combat.Progression.Resolve(combat.Catalogue.Get(target),WeaponMove.Basic);
                Row("Daño básico",now.Damage*binding.DamageMultiplier(combat.Equipped==WeaponKind.Staff),next.Damage*binding.DamageMultiplier(target==WeaponKind.Staff));
                Row("Alcance",now.Range,next.Range," m");Row("Resistencia",now.Stamina*binding.StaminaCostMultiplier,next.Stamina*binding.StaminaCostMultiplier,"",true);Row("Maná",now.Mana*binding.ManaCostMultiplier,next.Mana*binding.ManaCostMultiplier,"",true);
                Row("Duración",now.Duration,next.Duration," s",true);b.AppendLine("Valores del golpe básico, con mejoras y atributos; combos, cargas y críticos tienen reglas propias.");
            }
            return b.ToString();
        }
    }
}

