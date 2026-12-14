using System;
using System.Collections.Generic;
using Edrath.Inventory;
using Edrath.Character;
using Edrath.UI;
using Edrath.Weapons;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
namespace Edrath.Phase6
{
    // Context views share the existing modal input lease, never a second input owner.
    public sealed partial class InventoryStationPanel:MonoBehaviour
    {
        public InventoryDemoHost Host{get;private set;}
        InventoryRuntimeBinding Owner;InventoryPanel Modal;
        public InventoryWorldSource Source{get;private set;}
        public ResourceSourceKind? ActiveKind=>Source!=null?(ResourceSourceKind?)Source.Kind:null;
        public Canvas Canvas{get;private set;}
        readonly Dictionary<ResourceSourceKind,RectTransform> panels=new Dictionary<ResourceSourceKind,RectTransform>();
        RectTransform content;UnityEngine.UI.Text feedback;UnityEngine.UI.InputField quantity;
        string selected;int page;bool dirty;
        public string LastResult{get;private set;}="";
        public string Selected=>selected;
        InventorySession Bag=>Owner.Session;
        WeaponCombat Combat=>Owner.GetComponent<WeaponCombat>();
        public static InventoryStationPanel Create(InventoryDemoHost host)=>Create(host.Panel,host.Actor,host);
        public static InventoryStationPanel Create(InventoryPanel modal,InventoryRuntimeBinding owner,InventoryDemoHost host=null)
        {
            var canvas=PrototypeUiFactory.Overlay("InventoryStationUI",150);SceneManager.MoveGameObjectToScene(canvas.gameObject,owner.gameObject.scene);
            var shade=canvas.gameObject.AddComponent<UnityEngine.UI.Image>();shade.color=new Color32(5,9,12,210);shade.enabled=false;
            var view=canvas.gameObject.AddComponent<InventoryStationPanel>();view.Canvas=canvas;view.Host=host;view.Owner=owner;view.Modal=modal;
            foreach(var kind in new[]{ResourceSourceKind.Chest,ResourceSourceKind.Workbench,ResourceSourceKind.Blacksmith,ResourceSourceKind.Merchant,ResourceSourceKind.Quest})
            {
                var panel=PrototypeUiFactory.Rect(kind+"Panel",canvas.transform,Vector2.one*.5f,Vector2.one*.5f,new Vector2(-520,-326),new Vector2(520,326));
                Edrath.UI.InkboundArt.ReadingSurface(panel);
                var border=R(panel,"GoldTrim",0,0,1040,4).gameObject.AddComponent<UnityEngine.UI.Image>();border.color=new Color32(154,129,79,255);border.raycastTarget=false;
                panel.gameObject.SetActive(false);view.panels.Add(kind,panel);
            }
            modal.ContextClosed+=view.Closed;owner.Session.Changed+=view.Changed;return view;
        }
        static RectTransform R(Transform t,string n,float x,float y,float w,float h)=>PrototypeUiFactory.Rect(n,t,new Vector2(0,1),new Vector2(0,1),new Vector2(x,-y-h),new Vector2(x+w,-y));
        UnityEngine.UI.Text Label(string id,string text,float x,float y,float w,float h,int size=17)=>PrototypeUiFactory.Label(R(content,id,x,y,w,h),"Text",text,size);
        UnityEngine.UI.Button Button(string id,string text,float x,float y,float w,float h,Action act,bool enabled=true)
        {
            var b=PrototypeUiFactory.Button(R(content,id,x,y,w,h),id,text,()=>act());b.interactable=enabled;b.GetComponentInChildren<UnityEngine.UI.Text>().fontSize=16;return b;
        }
        public bool Open(InventoryWorldSource source)
        {
            if(source==null||source.ShopClosed||!panels.ContainsKey(source.Kind)||!source.InReach(Owner)||Modal.IsOpen)return false;
            if(source.Kind==ResourceSourceKind.Chest&&!Bag.EnsureContainer(source.PersistentId,source.Grants))return false;
            string context=source.Kind==ResourceSourceKind.Merchant?"Comerciante":source.Kind==ResourceSourceKind.Workbench?"Fabricación":source.Kind==ResourceSourceKind.Blacksmith?"Herrero":source.Kind==ResourceSourceKind.Chest?"Cofre":"Misiones";
            if(!Modal.BeginContext(context))return false;
            Source=source;Canvas.GetComponent<UnityEngine.UI.Image>().enabled=true;selected=null;page=0;requestedQuantity=1;LastResult="";Refresh();
            if(source.Kind==ResourceSourceKind.Chest)source.GetComponent<InventoryPropView>()?.SetClaimed(true);
            return true;
        }
        void Closed(){if(Source!=null&&Source.Kind==ResourceSourceKind.Chest)Source.GetComponent<InventoryPropView>()?.SetClaimed(false);Source=null;Canvas.GetComponent<UnityEngine.UI.Image>().enabled=false;foreach(var p in panels.Values)p.gameObject.SetActive(false);}
        public void Close()=>Modal.Close();
        public void Select(string id){if(Source==null||!ItemCatalogue.Exists(id))return;selected=id;Refresh();}
        void Changed()=>dirty=true;
        void Update()
        {
            foreach(var panel in panels.Values){var size=((RectTransform)transform).rect.size;panel.localScale=Vector3.one*Mathf.Max(.1f,Mathf.Min(1,(size.x-24)/1040,(size.y-24)/652));}
            if(Source==null)return;if(!Source.InReach(Owner)){Close();return;}if(dirty){dirty=false;Refresh();}
        }
        bool Allowed=>Source!=null&&Modal.IsOpen&&Source.InReach(Owner)&&Owner.GetComponent<CharacterVitals>().Alive;
        void Do(Func<bool> action){if(!Allowed)return;LastResult=action()?"✓ Operación completada.":"Operación rechazada: cantidad, materiales, capacidad o requisito.";Refresh();}
        int Quantity=>quantity!=null&&int.TryParse(quantity.text,out int n)&&n>0&&n<=100?n:0;
        void Amount()
        {
            Label("QuantityLabel","Cantidad (1–100)",620,489,190,27,15);
            var go=R(content,"Quantity",812,485,190,35).gameObject;go.AddComponent<UnityEngine.UI.Image>().color=new Color32(43,54,56,255);
            quantity=go.AddComponent<UnityEngine.UI.InputField>();quantity.textComponent=PrototypeUiFactory.Label(R(go.transform,"Value",8,0,170,35),"Text","1",17);quantity.contentType=UnityEngine.UI.InputField.ContentType.IntegerNumber;quantity.characterLimit=3;quantity.text=requestedQuantity.ToString();quantity.onValueChanged.AddListener(QuantityChanged);
        }
        public void Refresh()
        {
            if(Source==null)return;
            string previousFocus=EventSystem.current?.currentSelectedGameObject?.name;pageCount=1;tradeTotal=null;buyAction=null;sellAction=null;
            foreach(var pair in panels)pair.Value.gameObject.SetActive(pair.Key==Source.Kind);
            var panel=panels[Source.Kind];if(content!=null){content.gameObject.SetActive(false);Destroy(content.gameObject);}content=R(panel,"Contents",0,0,1040,652);
            string title=Source.Kind==ResourceSourceKind.Chest?"COFRE · ALMACENAMIENTO":Source.Kind==ResourceSourceKind.Workbench?"MESA · FABRICACIÓN Y ALQUIMIA":Source.Kind==ResourceSourceKind.Blacksmith?"HERRERÍA · MEJORAS":Source.Kind==ResourceSourceKind.Merchant?"COMERCIANTE · COMPRA Y VENTA":"PEDESTAL · ENTREGA DE ENSAYO";
            Label("Title",title,24,18,985,35,23);Label("Wallet",Bag.Count("material.coins")+" monedas · Mochila "+Bag.UsedSlots+"/"+Bag.Capacity,24,58,985,30,16);
            if(Source.Kind==ResourceSourceKind.Chest)Chest();else if(Source.Kind==ResourceSourceKind.Workbench)Craft();else if(Source.Kind==ResourceSourceKind.Blacksmith)Smith();else if(Source.Kind==ResourceSourceKind.Merchant)Merchant();else Quest();
            feedback=Label("Feedback",LastResult,24,566,760,60,15);Button("CloseStation","Cerrar · Esc / I",804,586,212,40,Close);
            DressStation();
            if(EventSystem.current!=null)EventSystem.current.SetSelectedGameObject(PreferredFocus(previousFocus));
        }
        List<string> Owned(){var ids=new List<string>();foreach(var item in ItemCatalogue.All)if(Bag.Count(item.Id)>0)ids.Add(item.Id);ids.Sort(StringComparer.Ordinal);return ids;}
        void List(List<string> ids,float x,float width,string prefix,Func<string,int> count,Action<string> click)
        {
            pageCount=Math.Max(pageCount,Math.Max(1,(ids.Count+7)/8));int p=Math.Max(0,Math.Min(page,Math.Max(0,(ids.Count-1)/8)));
            for(int i=p*8;i<Math.Min(ids.Count,(p+1)*8);i++){string id=ids[i];int n=i-p*8;var b=Button(prefix+"_"+id,ItemCatalogue.Get(id).Name+(count==null?"":"   ×"+count(id)),x,132+n*43,width,38,()=>click(id));var icon=R(b.transform,"Icon",4,3,32,32).gameObject.AddComponent<UnityEngine.UI.Image>();icon.sprite=Edrath.UI.InkboundArt.Item(id);icon.enabled=icon.sprite!=null;icon.preserveAspect=true;icon.raycastTarget=false;var text=b.GetComponentInChildren<UnityEngine.UI.Text>();text.rectTransform.offsetMin=new Vector2(40,text.rectTransform.offsetMin.y);}
            if(ids.Count==0)Label(prefix+"Empty","Sin objetos",x,146,width,35,16);
        }
        void Pages(){Button("Previous","‹",24,520,55,32,()=>{page=Math.Max(0,page-1);Refresh();});Label("Page","Página "+(page+1),88,520,140,32,15);Button("Next","›",228,520,55,32,()=>{page=Math.Min(pageCount-1,page+1);Refresh();});}
        void Chest()
        {
            Label("PlayerInventory","MOCHILA · depositar",24,95,480,30);Label("ChestInventory","COFRE · retirar",536,95,480,30);
            var stored=Bag.Stored(Source.PersistentId);var storage=new List<string>();foreach(var p in stored)storage.Add(p.id);
            List(Owned(),24,480,"Deposit",Bag.Count,id=>{selected=id;Do(()=>Bag.Transfer(Source.PersistentId,id,Quantity,true));});
            List(storage,536,480,"Withdraw",id=>Array.Find(stored,p=>p.id==id).count,id=>{selected=id;Do(()=>Bag.Transfer(Source.PersistentId,id,Quantity,false));});Pages();Amount();
            Label("StorageRules","Equipo equipado/mejorado y objetos protegidos no se depositan.",310,520,706,30,14);
        }
        void Craft()
        {
            Label("Recipes","RECETAS DISPONIBLES",24,95,560,30);var ids=new List<string>();foreach(var d in ItemCatalogue.All)if(CraftingCatalogue.Get(d.Id) is CraftingRecipe pattern&&(pattern.Continent==0||pattern.Continent==Bag.Continent)||d.Id.StartsWith("material.region.",StringComparison.Ordinal))ids.Add(d.Id);ids.Sort(StringComparer.Ordinal);
            ids.RemoveAll(id=>id.StartsWith("forge.",StringComparison.Ordinal));
            List(ids,24,560,"Recipe",null,id=>{selected=id;Refresh();});Pages();if(selected==null&&ids.Count>0)selected=ids[0];if(selected==null)return;
            string recipeId=selected.StartsWith("material.region.",StringComparison.Ordinal)?"refine.region."+ItemCatalogue.Get(selected).Continent:selected;var recipe=CraftingCatalogue.Get(recipeId);if(recipe==null)return;
            string text=ItemCatalogue.Get(recipe.Output).Name+" ×"+recipe.Count+"\n\nMateriales necesarios:\n";bool can=recipe.Continent==0||recipe.Continent==Bag.Continent;
            foreach(var c in recipe.Cost){text+="\n"+c.count+" "+ItemCatalogue.Get(c.id).Name+" · disponibles "+Bag.Count(c.id);can&=Bag.Count(c.id)>=c.count;}
                if(Gear.Wearable(recipe.Output)){
                text+="\n\n"+ItemCatalogue.Get(recipe.Output).Description;
                if(Bag.Count(recipe.Output)>0){text+="\nYa tenés esta pieza.";can=false;}
                else text+="\nDiario · Oficios para encontrar materiales.";
            }
        if(recipeId.StartsWith("forge.")){PatternDetail(recipeId);return;}Label("RecipeRequirements",text,620,132,396,286,18);Button("CraftRecipe","Fabricar",620,434,396,42,()=>Do(()=>Bag.Craft(recipeId)),can);
        }
        bool Affordable(int[] costs){for(int i=0;i<costs.Length;i++)if(Combat.Progression.Material((UpgradeMaterial)i)<costs[i])return false;return true;}
        string Costs(int[] costs){string text="";for(int i=0;i<costs.Length;i++)if(costs[i]>0)text+=costs[i]+" "+ItemCatalogue.Get("material."+((UpgradeMaterial)i).ToString().ToLowerInvariant()).Name+"  ";return text;}
        void PatternDetail(string id)
        {
            var recipe=CraftingCatalogue.Get(id);
            bool can=Bag.CanForge(id)&&Bag.Count(id)==0;
            string info=ItemCatalogue.Get(id).Description+"\n"+Bag.ForgeHint(id)+"\n";
            foreach(var c in recipe.Cost){
                int n=Bag.Count(c.id);
                string origin=ForestSmith.Supply(c.id)?ForestSmith.Sources[Array.IndexOf(ForestSmith.Parts,c.id.Substring(7))]:c.id=="material.ore"?"Cantera muda":c.id=="material.plant"?"Vergel violeta":c.id=="material.region.1"?"Mesa de trabajo":"";
                info+="\n"+ItemCatalogue.Get(c.id).Name+"   "+n+"/"+c.count+"   "+origin;
                can&=n>=c.count;
            }
            if(id!="forge.mark"&&id!="forge.oath")info+="\n\n2 · Vida +10%   4 · Esquiva perfecta: −25% daño, 2 s\n5 · Bajo 30% de vida: −50% daño, 4 s cada 40 s   6 · Defensa +5%";
            Label("PatternName",ItemCatalogue.Get(id).Name,620,100,396,38,21);
            Label("Pattern",info,620,142,396,294,16);
            Button("CraftRecipe",Bag.Count(id)>0?"Ya la tenés":"Forjar pieza",620,445,396,42,()=>Do(()=>Bag.Craft(id)),can);
        }
        void Smith()
        {
            Label("Equipment","GUARDIÁN MARCHITO   /   MEJORAS",24,95,560,30);var ids=Owned();ids.RemoveAll(id=>{var c=ItemCatalogue.Get(id).Category;return c!=ItemCategory.Weapon&&!Gear.Chest(id);});
            if(Bag.Continent==1){
                var designs=new List<string>(ForestSmith.Forged);designs.RemoveAll(id=>ids.Contains(id));ids.InsertRange(0,designs);
                Button("Hunt","Renovar rastros · "+Bag.PatrolCycle,301,520,275,32,()=>{if(!Allowed)return;Bag.RenewPatrol();LastResult="Rastros en rutas despejadas · mojón, arboleda, resina y testimonio. Solo botín.";Refresh();},Bag.PatrolCycle<500&&(Bag.HasClaimed("veldrath:watch:0")||Bag.VeldrathFact("r.routeMarked")));
            }
            List(ids,24,560,"SmithItem",Bag.Count,id=>{selected=id;Refresh();});Pages();if(selected==null&&ids.Count>0){string equipped=InventoryRuntimeBinding.WeaponId(Combat.Equipped);selected=ids.Contains(equipped)?equipped:ids[0];}if(selected==null)return;
            if(selected.StartsWith("forge.")&&(!Gear.Chest(selected)||Bag.Count(selected)==0)){PatternDetail(selected);return;}Label("UpgradeItem",ItemCatalogue.Get(selected).Name,620,110,396,32,21);
            if(ItemCatalogue.Get(selected).Category==ItemCategory.Weapon)
            {
                WeaponKind weapon=WeaponKind.Staff;foreach(WeaponKind k in Enum.GetValues(typeof(WeaponKind)))if(InventoryRuntimeBinding.WeaponId(k)==selected)weapon=k;
                for(int i=0;i<3;i++){var branch=(UpgradeBranch)i;int level=Combat.Progression.Level(weapon,branch);var costs=level<4?Combat.Progression.Costs(level+1):new int[7];var target=weapon;
                    Label("Branch"+i,new[]{"Ofensiva","Técnica","Especial"}[i]+" · "+level+" → "+Math.Min(4,level+1)+"\n"+(level==4?"Máximo":Costs(costs)),620,150+i*116,396,64,15);
                    Button("UpgradeBranch"+i,"Confirmar mejora",620,216+i*116,396,34,()=>Do(()=>Combat.Progression.TryUpgrade(target,branch,out _)),level<4&&Affordable(costs)&&(level<3||Combat.CaptureState(Time.time).LegendaryQuestCertified[(int)target]));
                }
            }
            else{int level=Bag.ArmorLevel(selected);var costs=level<4?Combat.Progression.Costs(level+1):new int[7];Label("ArmorRequirements","Protección · nivel "+level+" → "+Math.Min(4,level+1)+"\n\n"+Costs(costs),620,160,396,180);Button("UpgradeArmor","Confirmar mejora de equipo",620,372,396,42,()=>Do(()=>Bag.UpgradeArmor(selected,Combat.Progression,Modal.LegendaryEquipmentQuestId)),level<4&&Affordable(costs)&&(level<3||Bag.QuestComplete(Modal.LegendaryEquipmentQuestId)));}
            Label("LegendaryRule","Legendario: núcleo y certificación de entrega.",620,524,396,35,14);
        }
        void Merchant()
        {
            Label("Merchandise","MERCANCÍAS",24,95,560,30);var ids=new List<string>();foreach(var d in ItemCatalogue.All)if(d.Price>0&&!d.Wallet.HasValue&&(!d.Protected||Gear.Wearable(d.Id))&&(d.Continent==0||d.Continent==Bag.Continent||Bag.Count(d.Id)>0))ids.Add(d.Id);ids.Sort(StringComparer.Ordinal);
            List(ids,24,560,"Product",Bag.Count,id=>{selected=id;Refresh();});Pages();Amount();if(selected==null&&ids.Count>0)selected=ids[0];if(selected==null)return;var item=ItemCatalogue.Get(selected);
            Label("ProductDetails",item.Name+"\n\n"+item.Description+"\n\nCompra: "+item.Price+" monedas/unidad"+(item.Protected?"\nNo se puede vender":"\nVenta: "+Math.Max(1,item.Price/3)+" monedas/unidad")+"\nPosees: "+Bag.Count(selected),620,132,396,260,18);
            Button("BuyProduct",Gear.Wearable(selected)?"Comprar pieza":"Comprar cantidad",620,403,396,36,()=>Do(()=>Bag.Buy(selected,Gear.Wearable(selected)?1:Quantity)),(!Gear.Wearable(selected)||Bag.Count(selected)==0)&&Bag.Count("material.coins")>=item.Price&&(item.Continent==0||item.Continent==Bag.Continent));
            Button("SellProduct","Vender cantidad",620,444,396,36,()=>Do(()=>Bag.Sell(selected,Quantity)),Bag.Count(selected)>0&&item.Category!=ItemCategory.Weapon&&!Bag.IsWorn(selected)&&!item.Protected);
            if(Host!=null)Button("BuyArrows","Flechas: +10 por 5 monedas · "+Combat.Ammunition.Count,620,528,396,30,()=>Do(Host.RestockArrows),Bag.Count("material.coins")>=5&&Combat.Ammunition.Count<Combat.Ammunition.Maximum);
        }
        void Quest()
        {
            const string id="trial:legendary-certification";bool accepted=Bag.QuestAccepted(id),done=Bag.QuestComplete(id);
            Label("QuestDetails","ENTREGA DE ENSAYO\n\nObjetivo: presentar un comprobante de ensayo.\nRequisito: 1 comprobante de misión.\nRecompensa: acceso a mejoras legendarias.\nEl núcleo y los costes de la forja siguen siendo necesarios.\n\nEstado: "+(done?"Entregada":accepted?"Aceptada":"Disponible")+"\nComprobantes: "+Bag.Count("quest.proof"),40,116,960,260,20);
            Button("AcceptQuest","Aceptar entrega de ensayo",40,412,460,45,()=>Do(()=>Bag.AcceptQuest(id)),!accepted&&!done);
            Button("CollectQuestProof","Recoger comprobante disponible",536,412,460,45,()=>Do(()=>Source.TryCollect(Owner)),accepted&&!done&&!Bag.HasClaimed(Source.PersistentId));
            Button("DeliverQuest","Confirmar entrega",40,481,956,45,()=>Do(()=>Host!=null&&Host.CompleteTrialQuest()),accepted&&!done&&Bag.Count("quest.proof")>0);
        }
        void OnDestroy(){if(Modal!=null)Modal.ContextClosed-=Closed;if(Owner!=null&&Owner.Session!=null)Owner.Session.Changed-=Changed;}
    }
}
