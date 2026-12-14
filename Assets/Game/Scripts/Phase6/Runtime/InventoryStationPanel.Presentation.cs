using System;
using System.Linq;
using Edrath.UI;
using Edrath.Inventory;
using UnityEngine;
namespace Edrath.Phase6
{
    public sealed partial class InventoryStationPanel
    {
        int requestedQuantity=1,pageCount=1;
        UnityEngine.UI.Text tradeTotal;
        UnityEngine.UI.Button buyAction,sellAction;
        void DressStation()
        {
            page=Mathf.Clamp(page,0,pageCount-1);
            var backing=EdrathPanelStyle.Plate(content,"ServiceCarvedBorder",0,0,1040,652,Color.white);
            backing.GetComponent<EdrathFrame>().Paper("Vesper");
            if(Source.Kind!=ResourceSourceKind.Quest)
            {
                float split=Source.Kind==ResourceSourceKind.Chest?512:600;
                EdrathPanelStyle.Plate(content,"LeftServiceColumn",14,89,split-20,424);
                EdrathPanelStyle.Plate(content,"RightServiceColumn",split+8,89,1018-split,424);
            }
            foreach(var t in content.GetComponentsInChildren<UnityEngine.UI.Text>(true))EdrathPanelStyle.Text(t);
            foreach(var b in content.GetComponentsInChildren<UnityEngine.UI.Button>(true))
            {
                bool chosen=selected!=null&&b.name.EndsWith("_"+selected,StringComparison.Ordinal);
                EdrathPanelStyle.Button(b,chosen,null,b.name=="BuyProduct"||b.name=="CraftRecipe"||b.name.StartsWith("UpgradeBranch",StringComparison.Ordinal));
                var t=b.GetComponentInChildren<UnityEngine.UI.Text>();if(t!=null)t.alignment=b.name.Contains("_")?TextAnchor.MiddleLeft:TextAnchor.MiddleCenter;
            }
            var title=content.Find("Title/Text").GetComponent<UnityEngine.UI.Text>();EdrathPanelStyle.Text(title,22,EdrathUiTheme.Ivory);
            EdrathPanelStyle.Text(content.Find("Wallet/Text").GetComponent<UnityEngine.UI.Text>(),16,EdrathUiTheme.Brass);
            if(feedback!=null)EdrathPanelStyle.Text(feedback,14,string.IsNullOrEmpty(LastResult)?EdrathUiTheme.Muted:LastResult.StartsWith("✓",StringComparison.Ordinal)?EdrathUiTheme.Hex(0xB5CDA9):EdrathUiTheme.Hex(0xE1A68E));
            var next=content.Find("Next/Next")?.GetComponent<UnityEngine.UI.Button>();if(next!=null)next.interactable=page+1<pageCount;
            var previous=content.Find("Previous/Previous")?.GetComponent<UnityEngine.UI.Button>();if(previous!=null)previous.interactable=page>0;
            var pageText=content.Find("Page/Text")?.GetComponent<UnityEngine.UI.Text>();if(pageText!=null)pageText.text="Página "+(page+1)+" / "+pageCount;
            if(Source.Kind==ResourceSourceKind.Merchant)
            {
                tradeTotal=Label("TradeTotal","",620,358,396,42,14);
                EdrathPanelStyle.Text(tradeTotal,14);
                buyAction=content.Find("BuyProduct/BuyProduct").GetComponent<UnityEngine.UI.Button>();sellAction=content.Find("SellProduct/SellProduct").GetComponent<UnityEngine.UI.Button>();
                EdrathPanelStyle.Place((RectTransform)content.Find("ProductDetails"),620,112,382,240);
                Button("QuantityLess","−",754,485,42,35,()=>ChangeQuantity(-1));
                EdrathPanelStyle.Place((RectTransform)quantity.transform,804,485,94,35);
                EdrathPanelStyle.Place((RectTransform)quantity.textComponent.transform,8,0,78,35);
                Button("QuantityMore","+",906,485,42,35,()=>ChangeQuantity(1));
                EdrathPanelStyle.Button(content.Find("QuantityLess/QuantityLess").GetComponent<UnityEngine.UI.Button>());
                EdrathPanelStyle.Button(content.Find("QuantityMore/QuantityMore").GetComponent<UnityEngine.UI.Button>());
                if(Gear.Wearable(selected)){
                    requestedQuantity=1;quantity.text="1";quantity.interactable=false;
                    foreach(var key in new[]{"QuantityLess","QuantityMore","QuantityLabel","Quantity"}){
                        var child=content.Find(key);if(child!=null)child.gameObject.SetActive(false);
                    }
                }
                UpdateTradeTotal();
            }
            foreach(var text in content.GetComponentsInChildren<UnityEngine.UI.Text>())if(text.transform.parent.name=="ProductDetails"||text.transform.parent.name=="RecipeRequirements"||text.transform.parent.name=="ArmorRequirements")text.alignment=TextAnchor.UpperLeft;
            content.Find("ServiceCarvedBorder").SetAsFirstSibling();
        }
        void ChangeQuantity(int delta){if(quantity==null)return;quantity.text=Mathf.Clamp(Quantity+delta,1,100).ToString();}
        void QuantityChanged(string text)
        {if(int.TryParse(text,out int n)&&n>=1&&n<=100)requestedQuantity=n;UpdateTradeTotal();}
        void UpdateTradeTotal()
        {
            if(Source==null||Source.Kind!=ResourceSourceKind.Merchant||tradeTotal==null||selected==null)return;
            var item=ItemCatalogue.Get(selected);int n=Quantity;long total=(long)item.Price*n;bool valid=n>0;
            tradeTotal.text=valid?"TOTAL COMPRA  "+total+" monedas\nVenta de "+n+": "+((long)Math.Max(1,item.Price/3)*n)+" monedas":"Introduce una cantidad entre 1 y 100.";
            tradeTotal.color=valid&&Bag.Count("material.coins")>=total?EdrathUiTheme.Brass:EdrathUiTheme.Hex(0xE1A68E);
            if(item.Protected)tradeTotal.text="TOTAL COMPRA  "+total+" monedas · Reliquia protegida";
            if(Gear.Wearable(selected)&&Bag.Count(selected)>0)tradeTotal.text=item.Protected?"Reliquia adquirida · Protegida":Bag.IsWorn(selected)?"Equipada · Quitala antes de venderla.":"Pieza adquirida";
            if(buyAction!=null)buyAction.interactable=Allowed&&valid&&(!Gear.Wearable(selected)||Bag.Count(selected)==0)&&Bag.Count("material.coins")>=total&&(item.Continent==0||item.Continent==Bag.Continent);
            if(sellAction!=null)sellAction.interactable=Allowed&&valid&&Bag.Count(selected)>=n&&!item.Protected&&!item.Wallet.HasValue&&item.Category!=ItemCategory.Weapon&&!Bag.IsWorn(selected);
        }
        UnityEngine.GameObject PreferredFocus(string previous)
        {
            var choices=content.GetComponentsInChildren<UnityEngine.UI.Selectable>();
            var found=choices.FirstOrDefault(b=>b.name==previous&&b.IsInteractable());
            if(found==null&&selected!=null)found=choices.FirstOrDefault(b=>b.name.EndsWith("_"+selected,StringComparison.Ordinal)&&b.IsInteractable());
            return (found??choices.FirstOrDefault(b=>b.IsInteractable()))?.gameObject;
        }
    }
}
