using System;
using System.Collections.Generic;
using Edrath.Character;
using Edrath.CameraSystem;
using Edrath.Player;
using Edrath.UI;
using Edrath.Weapons;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace Edrath.Inventory
{
    public sealed partial class InventoryPanel:MonoBehaviour,Edrath.UI.ICampaignPage
    {
        int Edrath.UI.ICampaignPage.PageSlot=>0;
        string Edrath.UI.ICampaignPage.PageTitle=>"Mochila";
        bool Edrath.UI.ICampaignPage.OpenPage()=>Open();

        InventoryRuntimeBinding binding;ProtagonistController player;WeaponCombat combat;
        RectTransform panel;UnityEngine.UI.Text summary,detail,message,pageLabel;
        readonly List<UnityEngine.UI.Button> cells=new List<UnityEngine.UI.Button>();
        readonly List<UnityEngine.UI.Image> icons=new List<UnityEngine.UI.Image>();
        readonly List<UnityEngine.UI.Text> itemLabels=new List<UnityEngine.UI.Text>();
        readonly List<UnityEngine.UI.Text> attributeLabels=new List<UnityEngine.UI.Text>();
        readonly Dictionary<string,UnityEngine.UI.Button> buttons=new Dictionary<string,UnityEngine.UI.Button>();
        readonly List<UnityEngine.UI.Button> modeButtons=new List<UnityEngine.UI.Button>();
        UnityEngine.UI.Image preview;UnityEngine.UI.Text itemTitle,itemMeta,contextLabel;InventoryInputBinding controls;
        static readonly string[] AttributeNames={"Vitalidad","Resistencia","Fuerza","Arcano"};
        readonly List<ItemDefinition> visible=new List<ItemDefinition>();
        ItemCategory category=ItemCategory.Consumable;string selected="potion.health",discardPending;
        int page;bool open,dirty;string mode="Inventario";
        public Func<string,bool> AtStation;
        public Func<string,bool> ContextRequested;
        public event Action ContextClosed;
        bool externalContext,allCategories;
        public string LegendaryEquipmentQuestId;
        public bool IsOpen=>open;
        public bool InventoryVisible=>open&&!externalContext&&mode=="Inventario";
        public string Selected=>selected;
        public string LastResult=>message!=null?message.text:string.Empty;
        public Canvas Canvas{get;private set;}
        public string Mode=>mode;
        public InventoryInputBinding Controls=>controls;
        ProtagonistSceneBinding sceneBinding;ThirdPersonOrbitControl suspendedViewInput;
        bool restoreViewInput,ownsPointer;CursorLockMode previousPointerLock;bool previousPointerVisible;
        EventSystem interfaceEvents;bool previousNavigation;
        public static InventoryPanel Create(InventoryRuntimeBinding owner)
        {
            var canvas=PrototypeUiFactory.Overlay("InventoryUI",149);SceneManager.MoveGameObjectToScene(canvas.gameObject,owner.gameObject.scene);var shade=canvas.gameObject.AddComponent<UnityEngine.UI.Image>();shade.color=new Color32(5,9,12,210);shade.enabled=false;
            var view=canvas.gameObject.AddComponent<InventoryPanel>();view.Canvas=canvas;view.binding=owner;view.player=owner.GetComponent<ProtagonistController>();view.combat=owner.GetComponent<WeaponCombat>();
            foreach(var root in owner.gameObject.scene.GetRootGameObjects())foreach(var scene in root.GetComponentsInChildren<ProtagonistSceneBinding>(true))if(scene.Player==view.player)view.sceneBinding=scene;
            owner.Session.Changed+=view.Changed;view.Build();view.controls=canvas.gameObject.AddComponent<InventoryInputBinding>();view.controls.Configure(view,view.player);return view;
        }
        static RectTransform Rect(Transform parent,string id,float x,float y,float w,float h)=>PrototypeUiFactory.Rect(id,parent,new Vector2(0,1),new Vector2(0,1),new Vector2(x,-y-h),new Vector2(x+w,-y));
        void Button(Transform parent,string id,string label,float x,float y,float w,float h,UnityEngine.Events.UnityAction action)
        {var b=PrototypeUiFactory.Button(Rect(parent,id,x,y,w,h),id,label,action);b.GetComponentInChildren<UnityEngine.UI.Text>().fontSize=15;buttons[id]=b;}
        void Build()
        {
            var launch=PrototypeUiFactory.Rect("InventoryEntry",transform,Vector2.one,Vector2.one,new Vector2(-185,-275),new Vector2(-15,-235));
            var bagButton=PrototypeUiFactory.Button(launch,"OpenInventory","I · Mochila",()=>{if(open)Close();else Open();});
            Edrath.UI.PadPrompt.Attach(bagButton.GetComponentInChildren<UnityEngine.UI.Text>().transform,"Inventory","Mochila");
            panel=PrototypeUiFactory.Rect("InventoryPanel",transform,Vector2.one*.5f,Vector2.one*.5f,new Vector2(-520,-326),new Vector2(520,326));
            panel.gameObject.AddComponent<UnityEngine.UI.Image>().color=new Color32(20,25,30,255);
            var line=Rect(panel,"TopTrim",0,0,1040,3).gameObject.AddComponent<UnityEngine.UI.Image>();line.color=new Color32(149,126,77,255);line.raycastTarget=false;
            summary=PrototypeUiFactory.Label(Rect(panel,"Summary",20,12,1000,50),"Text","",18);
            string[] categories={"Armas","Armaduras","Consumibles","Materiales","Reliquias","Misión"};
            for(int i=0;i<6;i++){var kind=(ItemCategory)i;Button(panel,"Category"+i,categories[i],20+i*167,76,161,31,()=>{ExitLoadout();category=kind;allCategories=false;page=0;selected=null;Refresh();});}
            string[] modes={"Inventario","Comerciante","Fabricación","Herrero"};
            for(int i=0;i<4;i++){string tab=modes[i];Button(panel,"Mode"+i,tab,20+i*251,116,245,28,()=>{ExitLoadout();mode=tab;discardPending=null;page=0;Refresh();});modeButtons.Add(buttons["Mode"+i]);}
            Button(panel,"AllItems","Todos los objetos",20,116,245,28,()=>{ExitLoadout();allCategories=true;page=0;selected=null;Refresh();});
            for(int i=0;i<12;i++)
            {
                int slot=i;var row=Rect(panel,"Item"+i,20+(i%3)*193,160+(i/3)*91,185,84);var b=PrototypeUiFactory.Button(row,"SelectItem","",()=>SelectSlot(slot));
                b.GetComponentInChildren<UnityEngine.UI.Text>().fontSize=14;
                var image=Rect(row,"Icon",8,14,52,52).gameObject.AddComponent<UnityEngine.UI.Image>();image.raycastTarget=false;image.preserveAspect=true;
                var text=b.GetComponentInChildren<UnityEngine.UI.Text>();text.rectTransform.offsetMin=new Vector2(64,5);text.rectTransform.offsetMax=new Vector2(-4,-5);cells.Add(b);icons.Add(image);itemLabels.Add(text);
            }
            preview=Rect(panel,"Preview",624,160,96,96).gameObject.AddComponent<UnityEngine.UI.Image>();preview.raycastTarget=false;preview.preserveAspect=true;Edrath.UI.TravelOrnament.Add(preview.transform,"Relic");
            itemTitle=PrototypeUiFactory.Label(Rect(panel,"ItemTitle",738,160,282,60),"Text","",20);
            itemMeta=PrototypeUiFactory.Label(Rect(panel,"ItemMeta",738,224,282,60),"Text","",14);
            detail=PrototypeUiFactory.Label(Rect(panel,"Detail",624,284,396,140),"Text","",15);detail.alignment=TextAnchor.UpperLeft;
            Button(panel,"UseSelected","Usar",624,434,396,36,UseSelected);
            Button(panel,"BuySelected","Comprar 1",624,434,194,36,()=>Act(()=>Station("merchant")&&binding.Session.Buy(selected,1)));
            Button(panel,"SellSelected","Vender 1",826,434,194,36,()=>Act(()=>Station("merchant")&&binding.Session.Sell(selected,1)));
            Button(panel,"CraftSelected","Fabricar / refinar",624,434,396,36,()=>Act(()=>Station("workbench")&&binding.Session.Craft(selected.StartsWith("material.region.",StringComparison.Ordinal)?"refine.region."+ItemCatalogue.Get(selected).Continent:selected)));
            Button(panel,"DiscardSelected","Descartar una unidad",624,478,396,30,Discard);
            Button(panel,"Previous","‹ Anterior",20,534,125,28,()=>{if(loadout){binding.Session.NextStyle(false);Refresh();return;}page=Math.Max(0,page-1);Refresh();});
            pageLabel=PrototypeUiFactory.Label(Rect(panel,"Page",154,534,280,28),"Text","",14);
            Button(panel,"Next","Siguiente ›",470,534,121,28,()=>{if(loadout){binding.Session.NextStyle(true);Refresh();return;}if((page+1)*12<visible.Count)page++;Refresh();});
            for(int i=0;i<3;i++){var branch=(UpgradeBranch)i;string[] names={"Ofensiva","Técnica","Especial"};Button(panel,"Upgrade"+i,names[i],624+i*134,434,128,36,()=>Act(()=>Station("blacksmith")&&combat.Progression.TryUpgrade(combat.Equipped,branch,out _)));}
            Button(panel,"UpgradeArmor","Mejorar armadura",624,478,396,30,()=>Act(()=>Station("blacksmith")&&binding.Session.UpgradeArmor(selected,combat.Progression,LegendaryEquipmentQuestId)));
            contextLabel=PrototypeUiFactory.Label(Rect(panel,"Context",624,515,396,43),"Text","",13);
            string[] attrs={"Vitalidad","Resistencia","Fuerza","Arcano"};
            for(int i=0;i<4;i++)attributeLabels.Add(PrototypeUiFactory.Label(Rect(panel,"Attribute"+i,20+i*251,574,245,30),"Value",attrs[i],15));
            message=PrototypeUiFactory.Label(Rect(panel,"Result",86,607,868,32),"Text","Elige un objeto. I cierra la mochila.",13);
            Button(panel,"CloseInventory","Cerrar · I",826,609,194,30,Close);
            BuildPresentation();BuildExperience();
            panel.gameObject.SetActive(false);
        }
        bool Station(string id)=>AtStation?.Invoke(id)??false;
        bool CanMutate=>Time.timeScale>0&&binding!=null&&binding.GetComponent<CharacterVitals>().Alive&&!binding.GetComponent<CharacterActions>().Busy;
        public bool Open()
        {
            if(open||!CanMutate||player.InputSuspended)return false;ExitLoadout();message.text="";mode="Inventario";allCategories=true;open=true;Canvas.GetComponent<UnityEngine.UI.Image>().enabled=true;AcquirePointer();player.InputSuspended=true;player.ResetIntent();(player.InputSource as Edrath.InputSystem.GameplayInputReader)?.SetGameplayBlocked(true);panel.gameObject.SetActive(true);Refresh();
            if(EventSystem.current!=null)EventSystem.current.SetSelectedGameObject(visible.Count>0?cells[0].gameObject:buttons["CloseInventory"].gameObject);return true;
        }
        public bool BeginContext(string name){if(!Open())return false;externalContext=true;mode=name;panel.gameObject.SetActive(false);Canvas.GetComponent<UnityEngine.UI.Image>().enabled=false;return true;}
        public bool OpenStation(string station){if(!Station(station))return false;if(ContextRequested!=null)return ContextRequested(station);if(!Open())return false;mode=station=="merchant"?"Comerciante":station=="blacksmith"?"Herrero":"Fabricación";category=station=="blacksmith"?ItemCategory.Weapon:ItemCategory.Consumable;selected=station=="blacksmith"?InventoryRuntimeBinding.WeaponId(combat.Equipped):null;Refresh();return true;}
        public void Close(){if(!open)return;if(discardDialog!=null&&discardDialog.gameObject.activeSelf)CancelDiscard();open=false;bool notify=externalContext;externalContext=false;if(panel!=null)panel.gameObject.SetActive(false);if(Canvas!=null)Canvas.GetComponent<UnityEngine.UI.Image>().enabled=false;if(player!=null){player.InputSuspended=false;player.ResetIntent();var reader=player.InputSource as Edrath.InputSystem.GameplayInputReader;reader?.ConsumeCameraMenuPressed();reader?.SetGameplayBlocked(Time.timeScale<=0);reader?.DiscardPendingGameplay();}ReleasePointer();discardPending=null;if(notify)ContextClosed?.Invoke();}
        void AcquirePointer()
        {
            if(ownsPointer)return;ownsPointer=true;previousPointerLock=Cursor.lockState;previousPointerVisible=Cursor.visible;
            suspendedViewInput=sceneBinding!=null?sceneBinding.OrbitControl:null;restoreViewInput=suspendedViewInput!=null&&suspendedViewInput.enabled;
            // Temporarily yield the existing input owner through its own lifecycle.
            // The rig, Cinemachine, mode and settings remain unchanged.
            if(restoreViewInput)suspendedViewInput.enabled=false;
            interfaceEvents=EventSystem.current;previousNavigation=interfaceEvents!=null&&interfaceEvents.sendNavigationEvents;
            if(interfaceEvents!=null)interfaceEvents.sendNavigationEvents=true;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        }
        void ReleasePointer()
        {
            if(!ownsPointer)return;ownsPointer=false;if(interfaceEvents!=null)interfaceEvents.sendNavigationEvents=previousNavigation;interfaceEvents=null;
            if(restoreViewInput){if(suspendedViewInput!=null&&suspendedViewInput.gameObject.activeInHierarchy)suspendedViewInput.enabled=true;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
            else if(Time.timeScale>0&&player!=null&&player.gameObject.activeInHierarchy){Cursor.lockState=previousPointerLock;Cursor.visible=previousPointerVisible;}
            else{Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
            restoreViewInput=false;suspendedViewInput=null;
        }
        public void Select(string id){ExitLoadout();var item=ItemCatalogue.Get(id);if(!allCategories&&category!=item.Category){category=item.Category;page=0;}selected=id;compareEquipment=false;discardPending=null;if(mode=="Herrero"&&item.Category==ItemCategory.Weapon&&CanMutate)for(int i=0;i<4;i++)if(id==InventoryRuntimeBinding.WeaponId((WeaponKind)i))binding.EquipWeapon((WeaponKind)i);Refresh();
            // Keep the selection leaf in sync when a category or external shortcut changes the item.
            var system=EventSystem.current;
            if(open&&mode=="Inventario"&&system!=null&&(system.currentSelectedGameObject==null||system.currentSelectedGameObject.name=="SelectItem"||cells.Exists(c=>c.gameObject==system.currentSelectedGameObject))){
                int index=visible.FindIndex(d=>d.Id==selected)-12*page;
                if(index>=0&&index<cells.Count&&cells[index].isActiveAndEnabled)
                    system.SetSelectedGameObject(cells[index].gameObject);
            }
        }
        bool loadout;
        int loadoutIndex;
        void ExitLoadout()
        {if(loadout)message.text="";loadout=false;}
        void OpenLoadout()
        {
            if(!InventoryVisible||discardPending!=null)return;
            loadout=true;
            loadoutIndex=0;
            Refresh();
            EventSystem.current?.SetSelectedGameObject(cells[0].gameObject);
        }

        WeaponKind NextWeapon()
        {
            for(int n=1;n<4;n++)
            {
                var kind=(WeaponKind)(((int)combat.Equipped+n)%4);
                if(binding.Session.Count(InventoryRuntimeBinding.WeaponId(kind))>0)return kind;
            }
            return combat.Equipped;
        }

        void ChangeSlot(int index)
        {
            if(!CanMutate||index<0||index>9)return;
            loadoutIndex=index;
            bool changed;
            if(index==0)
            {
                var next=NextWeapon();
                changed=next!=combat.Equipped&&binding.EquipWeapon(next);
            }
            else changed=binding.Session.CycleSlot((GearSlot)(index-1));
            Refresh();
            if(!changed)message.text=index==0?"No hay otra arma disponible.":"No hay otra pieza disponible para este espacio.";
        }

        void DrawLoadout()
        {
            var bag=binding.Session;
            emptyInventory.text="";
            buttons["Previous"].interactable=buttons["Next"].interactable=bag.SealOwned(0);
            buttons["Previous"].GetComponentInChildren<UnityEngine.UI.Text>(true).text=new[]{"Atuendo","Bosque","Brasas","Iris"}[bag.OutfitStyle];
            buttons["Next"].GetComponentInChildren<UnityEngine.UI.Text>(true).text=new[]{"Acabado","Jade","Cobre","Iris"}[bag.WeaponFinish];
            pageLabel.text="Defensa física · "+bag.PhysicalGuard+"%";
            message.text=bag.SealOwned(0)?"Guardián "+bag.ForestSet+"/6 · 2 vida +10% · 4 evasión · 5 escudo · 6 defensa +5%":"Vencé al Vigía para cambiar atuendo y acabado.";
            for(int n=0;n<cells.Count;n++)
            {
                var cell=cells[n];
                cell.transform.parent.gameObject.SetActive(n<10);
                if(n>=10)continue;
                string label=n==0?"Arma principal":Gear.Label((GearSlot)(n-1));
                string id=n==0?InventoryRuntimeBinding.WeaponId(combat.Equipped):bag.Worn((GearSlot)(n-1));
                bool filled=!string.IsNullOrEmpty(id);
                string title=filled?ItemCatalogue.Get(id).Name:"Sin equipar";
                itemLabels[n].text="<color=#B5D6CF>"+label+"</color>\n"+title;
                icons[n].sprite=filled?InkboundArt.Item(id):null;
                icons[n].enabled=icons[n].sprite!=null;
                EdrathPanelStyle.Button(cell,n==loadoutIndex,filled?EdrathUiTheme.Hex(0x76B7AB):EdrathUiTheme.Hex(0x696C65));
                var nav=cell.navigation;
                nav.mode=UnityEngine.UI.Navigation.Mode.Explicit;
                nav.selectOnUp=n>=2?cells[n-2]:buttons["Loadout"];
                nav.selectOnDown=n<8?cells[n+2]:buttons[bag.SealOwned(0)?(n==8?"Previous":"Next"):"CloseInventory"];
                nav.selectOnLeft=n%2==1?cells[n-1]:buttons["AllItems"];
                nav.selectOnRight=n%2==0?cells[n+1]:buttons["CloseInventory"];
                cell.navigation=nav;
                if(n!=loadoutIndex)continue;
                itemTitle.text=filled?title:label;
                itemMeta.text=filled?label+" · Equipado":"Espacio libre";
                preview.sprite=icons[n].sprite;
                preview.enabled=icons[n].enabled;
                objectMedallion.Kind=filled?CategorySeal(ItemCatalogue.Get(id).Category):0;
                objectMedallion.color=new Color(1,.92f,.78f,preview.enabled?.24f:.8f);
                objectMedallion.SetVerticesDirty();
                detail.text=filled?ItemCatalogue.Get(id).Description:"";
                if(n==0)
                {
                    var next=NextWeapon();
                    var attack=combat.Progression.Resolve(combat.Definition,WeaponMove.Basic);
                    float damage=attack.Damage*binding.DamageMultiplier(combat.Equipped==WeaponKind.Staff);
                    detail.text=$"Daño básico {damage:0.#}   ·   Alcance {attack.Range:0.#} m\nResistencia {attack.Stamina*binding.StaminaCostMultiplier:0.#}   ·   Maná {attack.Mana*binding.ManaCostMultiplier:0.#}";
                    detail.text+="\n\n"+(next==combat.Equipped?"Es tu única arma.":"Cambiar a "+ItemCatalogue.Get(InventoryRuntimeBinding.WeaponId(next)).Name);
                }
                else
                {
                    string next=bag.NextSlotItem((GearSlot)(n-1));
                    string action=next==null?"No tenés piezas libres para este espacio.":next.Length==0?"Quitar pieza":"Equipar "+ItemCatalogue.Get(next).Name;
                    detail.text+=(filled?"\n\n":"")+action;
                }
            }
            itemTextLayout.preferredHeight=Mathf.Max(140,EdrathPanelGlyphs.PreferredHeight(detail,itemScroll.viewport.rect.width)+8);
            itemScroll.verticalNormalizedPosition=1;
        }
        void SelectSlot(int slot){if(loadout){ChangeSlot(slot);return;}int i=page*12+slot;if(i<visible.Count){Select(visible[i].Id);FocusItemActions();}}
        void UseSelected()
        {
            if(!CanMutate)return;var item=ItemCatalogue.Get(selected);bool ok=false;
            if(item.Category==ItemCategory.Weapon){for(int i=0;i<4;i++)if(selected==InventoryRuntimeBinding.WeaponId((WeaponKind)i))ok=binding.EquipWeapon((WeaponKind)i);}
            else if(Gear.Wearable(selected))ok=binding.Session.ToggleGear(selected);
            else{Close();ok=binding.Use.TryUse(selected);}
            message.text=ok?"Acción iniciada.":"No disponible: estado, cantidad, objetivo o recursos.";Refresh();
        }
        void Discard()=>ConfirmDiscard();
        void Act(Func<bool> action){if(!CanMutate)return;message.text=action()?"Operación completada.":"Operación rechazada: estación fuera de alcance, recursos, capacidad o requisito pendiente.";Refresh();}
        void Changed()=>dirty=true;
        void Update(){RefreshDeviceLabels();UpdateInspectorReading();var launch=transform.Find("InventoryEntry");if(launch!=null)launch.gameObject.SetActive(!open);if(binding==null){Close();return;}if(panel!=null){var size=((RectTransform)transform).rect.size;float fit=Mathf.Min(1,(size.x-24)/1040,(size.y-24)/652);panel.localScale=Vector3.one*Mathf.Max(.1f,fit);}if(open&&(Time.timeScale<=0||!binding.GetComponent<CharacterVitals>().Alive))Close();if(open&&dirty){dirty=false;Refresh();}}
        void Show(string id,bool show,bool enabled=true){var b=buttons[id];b.transform.parent.gameObject.SetActive(show);b.interactable=show&&enabled&&CanMutate;}
        public void Refresh()
        {
            if(binding==null||binding.Session==null||summary==null)return;var bag=binding.Session;
            foreach(var b in modeButtons)b.transform.parent.gameObject.SetActive(false);
            buttons["Loadout"].transform.parent.gameObject.SetActive(mode=="Inventario");
            buttons["AllItems"].transform.parent.gameObject.SetActive(mode=="Inventario");
            summary.text=$"Nv. {bag.Level}/40   ·   {bag.ExperienceReadout}\n{bag.UsedSlots}/{bag.Capacity} espacios   |   {bag.Count("material.coins")} monedas   |   {combat.Ammunition.Count} flechas   |   {combat.Definition.DisplayName}"+(InventoryVisible?"   ·   F / R3 favorito":"");
            visible.Clear();
            foreach(var d in ItemCatalogue.All)
            {
                if(!allCategories&&d.Category!=category)continue;
                bool recipe=CraftingCatalogue.Get(d.Id)!=null||d.Id.StartsWith("material.region.",StringComparison.Ordinal);
                if(mode=="Inventario"&&bag.Count(d.Id)==0)continue;
                if(mode=="Fabricación"&&!recipe)continue;
                if(mode=="Comerciante"&&(d.Price<=0||d.Category==ItemCategory.Relic&&d.Price<=0||d.Category==ItemCategory.Quest||d.Wallet.HasValue||d.Continent!=0&&d.Continent!=bag.Continent&&bag.Count(d.Id)==0))continue;
                if(mode=="Herrero"&&bag.Count(d.Id)==0)continue;
                visible.Add(d);
            }
            visible.Sort(CompareItems);page=Math.Min(page,Math.Max(0,(visible.Count-1)/12));
            if(selected==null||!visible.Exists(d=>d.Id==selected))selected=visible.Count>0?visible[0].Id:null;
            for(int i=0;i<cells.Count;i++)
            {
                int n=page*12+i;cells[i].transform.parent.gameObject.SetActive(n<visible.Count);
                if(n>=visible.Count)continue;var d=visible[n];itemLabels[i].text=new[]{"","<color=#99EDAD>♦ </color>","<color=#86D4FF>♦♦ </color>","<color=#DFABFF>♦♦♦ </color>","<color=#FFCC72>♦♦♦♦ </color>","<color=#FF87C4>♦♦♦♦♦ </color>"}[(int)d.Rarity]+(Fav(d.Id)?"<color=#F5BD83>+ </color>":"")+d.Name+"\n"+(bag.IsWorn(d.Id)?"Equipado":"×"+bag.Count(d.Id));
                icons[i].sprite=Edrath.UI.InkboundArt.Item(d.Id);icons[i].enabled=icons[i].sprite!=null;
                cells[i].targetGraphic.color=d.Id==selected?new Color32(94,79,49,255):RarityColor(d.Rarity);
            }
            bool merchant=Station("merchant"),bench=Station("workbench"),smith=Station("blacksmith");
            modeButtons[1].interactable=merchant;modeButtons[2].interactable=bench;modeButtons[3].interactable=smith;
            for(int i=0;i<6;i++)buttons["Category"+i].targetGraphic.color=i==(int)category?new Color32(94,79,49,255):new Color32(40,53,52,255);
            for(int i=0;i<modeButtons.Count;i++)modeButtons[i].targetGraphic.color=new[]{"Inventario","Comerciante","Fabricación","Herrero"}[i]==mode?new Color32(94,79,49,255):new Color32(40,53,52,255);
            foreach(string id in new[]{"CompareSelected","UseSelected","BuySelected","SellSelected","CraftSelected","DiscardSelected","Upgrade0","Upgrade1","Upgrade2","UpgradeArmor"})Show(id,false);
            var vitals=binding.GetComponent<CharacterVitals>();
            string[] stats={"Vida "+vitals.Health.Maximum,"Resistencia "+vitals.Stamina.Maximum,"Daño físico +"+Mathf.RoundToInt((binding.DamageMultiplier(false)-1)*100)+"%","Maná "+vitals.Mana.Maximum+" · mágico +"+Mathf.RoundToInt((binding.DamageMultiplier(true)-1)*100)+"%"};
            for(int i=0;i<4;i++){attributeLabels[i].fontSize=13;attributeLabels[i].text=stats[i]+" · "+new[]{"Vit.","Res.","Fue.","Arc."}[i]+" "+bag.Attribute(i);}
            pageLabel.text=visible.Count+" objetos  ·  "+(page+1)+"/"+Math.Max(1,(visible.Count+11)/12);
            buttons["Previous"].transform.parent.gameObject.SetActive(true);buttons["Previous"].GetComponentInChildren<UnityEngine.UI.Text>(true).text="‹ Anterior";
            buttons["Next"].transform.parent.gameObject.SetActive(true);buttons["Next"].GetComponentInChildren<UnityEngine.UI.Text>(true).text="Siguiente ›";
            buttons["Previous"].interactable=page>0;buttons["Next"].interactable=(page+1)*12<visible.Count;
            contextLabel.text=mode=="Inventario"?EdrathMenuInputHints.Current:mode=="Comerciante"?"Compra y vende con el comerciante cercano.":mode=="Fabricación"?"La receta consume los materiales indicados.":"Selecciona tu arma o armadura para mejorarla.";
            if(loadout){RefreshPresentation();return;}
            if(selected==null){preview.enabled=false;itemTitle.text="Sin objetos";itemMeta.text="Esta categoría está vacía.";detail.text="Obtén objetos al explorar o visita una estación.";RefreshPresentation();return;}
            var item=ItemCatalogue.Get(selected);int owned=bag.Count(selected);bool armor=Gear.Wearable(selected),weapon=item.Category==ItemCategory.Weapon;
            bool equipped=armor?bag.IsWorn(selected):weapon&&InventoryRuntimeBinding.WeaponId(combat.Equipped)==selected;
            preview.sprite=Edrath.UI.InkboundArt.Item(selected);preview.enabled=preview.sprite!=null;
            itemMeta.color=new Color32[]{new(215,214,201,255),new(147,232,169,255),new(131,208,255,255),new(217,156,255,255),new(255,203,103,255),new(255,124,194,255)}[(int)item.Rarity];itemTitle.text=item.Name;itemMeta.text=new[]{"Común","Poco común","Raro","Épico","Legendario","Mandato"}[(int)item.Rarity]+" · "+owned+(owned==1?" disponible":" disponibles")+(equipped?"\nEQUIPADO":"");
            detail.text=item.Description;if(selected.StartsWith("find."))detail.text+="\nDesmontaje · "+(1+(int)item.Rarity)+" esquirlas";if(item.Wallet.HasValue)detail.text+="\nBanco compartido: no ocupa espacios.";
            if(Gear.Chest(selected))detail.text+="\nMejora "+bag.ArmorLevel(selected)+"/4 · protección física "+(bag.ChestGuard(selected))+"%.";
            if(mode=="Inventario")
            {
                Show("UseSelected",armor||weapon||item.Effect!=ItemEffect.None,owned>0&&(!equipped||armor)&&(armor||weapon||binding.Use.CanUse(selected)));
                buttons["UseSelected"].GetComponentInChildren<UnityEngine.UI.Text>().text=equipped?(armor?"Desequipar":"Equipado"):armor||weapon?"Equipar":selected.StartsWith("scroll.",StringComparison.Ordinal)?"Leer pergamino":"Usar consumible";
                buttons["DiscardSelected"].GetComponentInChildren<UnityEngine.UI.Text>(true).text=selected.StartsWith("find.")?"Desmontar":"Descartar una unidad";Show("DiscardSelected",!item.Protected&&owned>0&&!weapon&&!item.Wallet.HasValue&&item.Category!=ItemCategory.Relic&&item.Category!=ItemCategory.Quest&&!equipped&&!(armor&&bag.ArmorLevel(selected)>0&&owned<=1));
            }
            if(mode=="Comerciante")
            {
                detail.text+="\n\nCompra: "+item.Price+" monedas"+(item.Protected?" · Protegida":"\nVenta: "+Math.Max(1,item.Price/3)+" monedas");
                Show("BuySelected",true,merchant&&(!armor||owned==0)&&item.Price>0&&!item.Wallet.HasValue&&(item.Continent==0||item.Continent==bag.Continent)&&bag.Count("material.coins")>=item.Price);
                Show("SellSelected",!item.Protected,merchant&&!item.Protected&&owned>0&&!equipped&&!weapon&&!item.Wallet.HasValue&&!(armor&&bag.ArmorLevel(selected)>0&&owned<=1));
            }
            if(mode=="Fabricación")
            {
                string recipeId=selected.StartsWith("material.region.",StringComparison.Ordinal)?"refine.region."+item.Continent:selected;var recipe=CraftingCatalogue.Get(recipeId);
                if(recipe!=null){detail.text+="\n\nNecesitas:";foreach(var cost in recipe.Cost)detail.text+="\n"+cost.count+" "+ItemCatalogue.Get(cost.id).Name+" ("+bag.Count(cost.id)+")";Show("CraftSelected",true,bench&&bag.CanForge(selected));}
            }
            if(mode=="Herrero")
            {
                if(weapon){detail.text="Mejoras de "+combat.Definition.DisplayName+"\n";for(int i=0;i<3;i++){int level=combat.Progression.Level(combat.Equipped,(UpgradeBranch)i);detail.text+=new[]{"Ofensiva","Técnica","Especial"}[i]+": "+level+"/4";if(level<4){detail.text+=" · ";var costs=combat.Progression.Costs(level+1);for(int k=0;k<costs.Length;k++)if(costs[k]>0)detail.text+=costs[k]+new[]{"m "," bás. "," bioma "," herr. "," élite "," jefe "," núcleo "}[k];}detail.text+="\n";Show("Upgrade"+i,true,smith&&level<4);}detail.text+="Legendario: requiere misión certificada y núcleo.";}
                if(Gear.Chest(selected)){int level=bag.ArmorLevel(selected);if(level<4){detail.text+="\nSiguiente mejora:";var costs=combat.Progression.Costs(level+1);for(int k=0;k<costs.Length;k++)if(costs[k]>0)detail.text+=" "+costs[k]+" "+ItemCatalogue.Get("material."+((UpgradeMaterial)k).ToString().ToLowerInvariant()).Name;}Show("UpgradeArmor",true,smith&&level<4);}
            }
            RefreshPresentation();
        }
        static Color RarityColor(ItemRarity rarity){Color32[] colors={new Color32(42,48,51,255),new Color32(36,64,49,255),new Color32(37,50,76,255),new Color32(65,41,78,255),new Color32(87,65,32,255),new Color32(96,38,110,255)};return colors[(int)rarity];}
        void OnDisable()=>Close();
        void OnDestroy(){Close();if(binding!=null&&binding.Session!=null)binding.Session.Changed-=Changed;}
    }
}
