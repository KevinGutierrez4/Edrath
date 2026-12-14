using Edrath.Character;
using Edrath.ArtTests;
using UnityEngine;
using Edrath.UI;
namespace Edrath.Inventory
{
    public sealed partial class InventoryPanel
    {
        UnityEngine.UI.ScrollRect itemScroll;UnityEngine.UI.LayoutElement itemTextLayout;
        UnityEngine.UI.Text emptyInventory,bagCapacity,bagCoins,bagArrows;UnityEngine.UI.Image capacityFill;EdrathEngraving objectMedallion,satchelImpression;
        SatchelPortrait wearer;
        RectTransform crest;
        void ArrangeGear()
        {
            crest.gameObject.SetActive(loadout);
            EdrathPanelStyle.Place((RectTransform)wearer.transform,loadout?196:894,loadout?194:147,loadout?212:122,loadout?260:132);
            EdrathPanelStyle.Place((RectTransform)itemTitle.transform.parent,737,155,loadout?255:174,66);
            EdrathPanelStyle.Place((RectTransform)itemMeta.transform.parent,737,222,loadout?255:174,51);
            for(int n=0;n<10;n++)
            {
                var row=(RectTransform)cells[n].transform.parent;
                EdrathPanelStyle.Place(row,24+n%2*(loadout?354:282),179+n/2*(loadout?62:51),loadout?202:274,loadout?58:47);
                EdrathPanelStyle.Place((RectTransform)row.Find("Socket"),4,loadout?5:0,47,47);
                EdrathPanelStyle.Place(icons[n].rectTransform,9,loadout?10:5,37,37);
            }
        }
        void BuildPresentation()
        {
            panel.gameObject.AddComponent<SatchelOpening>();
            panel.gameObject.AddComponent<EdrathReadingNavigationGate>();
            panel.Find("TopTrim").gameObject.SetActive(false);
            EdrathPanelStyle.Plate(panel,"InventoryCarvedBorder",0,0,1040,652,EdrathUiTheme.Hex(0x11171B));
            panel.GetComponent<UnityEngine.UI.Image>().color=Color.clear;
            EdrathPanelStyle.Heading(panel,"InventoryHeading","MOCHILA",80,17,235,42);EdrathEngraving.Create(panel,"SatchelHeaderSeal",0,29,23,39,39,false);
            EdrathPanelStyle.Place((RectTransform)summary.transform.parent,330,14,382,57);EdrathPanelStyle.Text(summary,15);
            EdrathPanelStyle.Place((RectTransform)buttons["CloseInventory"].transform.parent,922,20,94,38);
            buttons["CloseInventory"].GetComponentInChildren<UnityEngine.UI.Text>().text="Cerrar";
            int[] categoryEmblems={7,8,6,12,9,10};
            for(int i=0;i<6;i++){
                EdrathPanelStyle.Place((RectTransform)buttons["Category"+i].transform.parent,24+i*166,89,160,39);
                EdrathEngraving.Create(buttons["Category"+i].transform,"CategoryEmblem",categoryEmblems[i],7,5,28,28,false);
                var label=buttons["Category"+i].GetComponentInChildren<UnityEngine.UI.Text>();label.rectTransform.offsetMin=new Vector2(36,2);label.rectTransform.offsetMax=new Vector2(-3,-2);label.fontSize=13;
            }
            EdrathPanelStyle.Place((RectTransform)buttons["AllItems"].transform.parent,24,137,182,29);
            EdrathPanelStyle.Plate(panel,"ItemInspector",602,137,414,419);
            var leather=Rect(panel,"LinedPocket",602,137,414,386);
            leather.SetSiblingIndex(preview.transform.GetSiblingIndex());
            InkboundArt.Wash(leather,"Hide",new Color(.23f,.15f,.12f,.98f));
            var seam=EdrathUiTheme.Fill(leather,"Stitching");
            var stitchImage=seam.gameObject.AddComponent<UnityEngine.UI.RawImage>();
            stitchImage.raycastTarget=false;
            seam.gameObject.AddComponent<WornHide>().Paint(stitchImage);
            var seal=EdrathEngraving.Create(panel,"Oath",4,221,243,162,173,false);
            seal.color=new Color(.85f,.71f,.48f,.34f);crest=seal.rectTransform;
        var avatar=Rect(panel,"CurrentOutfit",894,147,122,132);
            var portrait=avatar.gameObject.AddComponent<UnityEngine.UI.Image>();
            portrait.preserveAspect=true;portrait.raycastTarget=false;
            wearer=avatar.gameObject.AddComponent<SatchelPortrait>();
            satchelImpression=EdrathEngraving.Create(panel,"SatchelImpression",0,167,245,265,250,false);satchelImpression.color=new Color(1,1,1,.12f);satchelImpression.transform.SetSiblingIndex(1);
            objectMedallion=EdrathEngraving.Create(panel,"SelectedObjectMedallion",9,610,150,120,120);objectMedallion.color=new Color(1,1,1,.8f);
            for(int i=0;i<cells.Count;i++)
            {
                EdrathPanelStyle.Place((RectTransform)cells[i].transform.parent,24+(i%2)*282,179+(i/2)*51,274,47);
                var socket=Rect(cells[i].transform.parent,"Socket",4,0,47,47);
                InkboundArt.Wash(socket,"Bloom",new Color(.86f,.92f,1f,.78f));
                socket.SetSiblingIndex(icons[i].transform.GetSiblingIndex());
                EdrathPanelStyle.Place(icons[i].rectTransform,9,5,37,37);int slot=i;cells[i].gameObject.AddComponent<EdrathFocusPreview>().Preview=()=>{if(loadout){if(slot<10&&slot!=loadoutIndex){loadoutIndex=slot;DrawLoadout();}return;}int n=page*12+slot;if(n<visible.Count&&selected!=visible[n].Id){selected=visible[n].Id;discardPending=null;Refresh();}};
                itemLabels[i].rectTransform.offsetMin=new Vector2(57,3);itemLabels[i].rectTransform.offsetMax=new Vector2(-9,-3);
                itemLabels[i].alignment=TextAnchor.MiddleLeft;EdrathPanelStyle.Text(itemLabels[i],14);
            }
            EdrathPanelStyle.Place(preview.rectTransform,623,158,98,98);preview.transform.SetAsLastSibling();
            EdrathPanelStyle.Place((RectTransform)itemTitle.transform.parent,737,155,174,66);EdrathPanelStyle.Text(itemTitle,20);
            EdrathPanelStyle.Place((RectTransform)itemMeta.transform.parent,737,222,174,51);EdrathPanelStyle.Text(itemMeta,13,EdrathUiTheme.Brass);
            var scrollRoot=(RectTransform)detail.transform.parent;EdrathPanelStyle.Place(scrollRoot,620,289,378,129);
            itemScroll=scrollRoot.gameObject.AddComponent<UnityEngine.UI.ScrollRect>();itemScroll.horizontal=false;itemScroll.movementType=UnityEngine.UI.ScrollRect.MovementType.Clamped;itemScroll.scrollSensitivity=25;
            var viewport=EdrathUiTheme.Fill(scrollRoot,"Viewport");viewport.gameObject.AddComponent<UnityEngine.UI.Image>().color=Color.clear;viewport.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
            var content=EdrathUiTheme.Fill(viewport,"Content");content.anchorMin=new Vector2(0,1);content.anchorMax=Vector2.one;content.pivot=new Vector2(.5f,1);
            var layout=content.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();layout.childControlWidth=true;layout.childControlHeight=true;layout.childForceExpandHeight=false;
            content.gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>().verticalFit=UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
            detail.transform.SetParent(content,false);itemTextLayout=detail.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();EdrathPanelStyle.Text(detail,15);
            itemScroll.viewport=viewport;itemScroll.content=content;
            EdrathPanelStyle.Place((RectTransform)contextLabel.transform.parent,620,526,378,38);EdrathPanelStyle.Text(contextLabel,12,EdrathUiTheme.Muted);
            emptyInventory=PrototypeUiFactory.Label(Rect(panel,"EmptyInventory",40,255,510,110),"Text","",18);emptyInventory.alignment=TextAnchor.MiddleCenter;
            message.rectTransform.offsetMax=new Vector2(-8,0);EdrathPanelStyle.Text(message,13);
            panel.Find("InventoryCarvedBorder").SetAsFirstSibling();
            foreach(var text in panel.GetComponentsInChildren<UnityEngine.UI.Text>(true))EdrathPanelGlyphs.Attach(text);
            foreach(string id in new[]{"UseSelected","CraftSelected","DiscardSelected","UpgradeArmor"}){var r=(RectTransform)buttons[id].transform.parent;EdrathPanelStyle.Place(r,620,id=="DiscardSelected"||id=="UpgradeArmor"?478:434,378,id=="DiscardSelected"||id=="UpgradeArmor"?30:36); }
            EdrathPanelStyle.Text(emptyInventory,18,EdrathUiTheme.Muted);
            bagCapacity=PrototypeUiFactory.Label(Rect(panel,"BagCapacity",26,492,350,20),"Text","",13);EdrathPanelStyle.Text(bagCapacity,13);
            bagArrows=PrototypeUiFactory.Label(Rect(panel,"QuiverCount",414,492,165,20),"Text","",13);bagArrows.alignment=TextAnchor.MiddleRight;EdrathPanelStyle.Text(bagArrows,13);
            var gauge=Rect(panel,"CapacityGauge",26,519,553,4);gauge.gameObject.AddComponent<UnityEngine.UI.Image>().color=EdrathUiTheme.Hex(0x403B2D);capacityFill=EdrathUiTheme.Fill(gauge,"Occupied").gameObject.AddComponent<UnityEngine.UI.Image>();capacityFill.color=EdrathUiTheme.Brass;capacityFill.raycastTarget=false;
            EdrathEngraving.Create(panel,"CoinEmboss",11,750,19,36,36,false);bagCoins=PrototypeUiFactory.Label(Rect(panel,"CoinCount",790,19,115,39),"Text","",19);EdrathPanelStyle.Text(bagCoins,19,EdrathUiTheme.Brass);
            var halo=Rect(panel,"RelicGlow",604,139,136,136);
            InkboundArt.Wash(halo,"Bloom",Color.white);
            halo.SetSiblingIndex(preview.transform.GetSiblingIndex());
        }
        static int CategorySeal(ItemCategory category)=>new[]{7,8,6,12,9,10}[(int)category];
        void RefreshPresentation()
        {
            ArrangeGear();
        wearer.Show(binding.GetComponent<CharacterAppearance>());
            var bag=binding.Session;summary.text="Nv. "+bag.Level+" / 40     "+combat.Definition.DisplayName+"\n"+bag.ExperienceReadout;summary.resizeTextForBestFit=true;summary.resizeTextMinSize=12;summary.resizeTextMaxSize=15;
            bagCapacity.text="ESPACIO DE LA MOCHILA  "+bag.UsedSlots+" / "+bag.Capacity;bagCoins.text=bag.Count("material.coins").ToString();bagArrows.text=combat.Ammunition.Count+" flechas";
            capacityFill.rectTransform.anchorMax=new Vector2(Mathf.Clamp01(bag.UsedSlots/(float)bag.Capacity),1);capacityFill.color=bag.UsedSlots>=bag.Capacity?EdrathUiTheme.Hex(0xC99577):EdrathUiTheme.Hex(0x76B7AB);
            satchelImpression.gameObject.SetActive(false);objectMedallion.gameObject.SetActive(true);objectMedallion.color=new Color(1,.92f,.78f,preview.enabled?.24f:.8f);objectMedallion.Kind=selected==null?0:CategorySeal(ItemCatalogue.Get(selected).Category);objectMedallion.SetVerticesDirty();
            foreach(var b in buttons.Values)EdrathPanelStyle.Button(b,false,null,b.name=="UseSelected"||b.name=="CraftSelected");
            for(int i=0;i<6;i++)EdrathPanelStyle.Button(buttons["Category"+i],!loadout&&!allCategories&&i==(int)category);
            EdrathPanelStyle.Button(buttons["AllItems"],!loadout&&allCategories);
            EdrathPanelStyle.Button(buttons["Loadout"],loadout);
            if(loadout){RefreshExperience();DrawLoadout();return;}
            for(int i=0;i<cells.Count;i++)
            {int n=page*12+i;if(n>=visible.Count)continue;var d=visible[n];Color accent=d.Rarity==ItemRarity.Common?EdrathUiTheme.Hex(0x696C65):Color.Lerp(RarityColor(d.Rarity),EdrathUiTheme.Ivory,.5f);EdrathPanelStyle.Button(cells[i],d.Id==selected,accent);}
            emptyInventory.text=visible.Count==0?"Todavía no hay objetos en esta categoría.\nExplora, recoge recursos o visita a un comerciante.":"";
            if(selected!=null&&ItemCatalogue.Get(selected).Category==ItemCategory.Weapon&&mode=="Inventario")detail.text="Equipa el arma para utilizar sus ataques y técnicas.\n\nVisita la herrería para mejorarla.";
            if(InventoryVisible&&selected!=null)detail.text+="\n\n"+(Fav(selected)?"F / R3 · Quitar de favoritos":"F / R3 · Marcar favorito");
            RefreshExperience();
            itemTextLayout.preferredHeight=Mathf.Max(140,EdrathPanelGlyphs.PreferredHeight(detail,itemScroll.viewport.rect.width)+8);UnityEngine.Canvas.ForceUpdateCanvases();
        }
    }
    public sealed class SatchelOpening:MonoBehaviour
    {
        CanvasGroup fade;float elapsed;
        void OnEnable()
        {
            if(!TryGetComponent(out fade))fade=gameObject.AddComponent<CanvasGroup>();
            elapsed=0;fade.alpha=EdrathUiTheme.ReducedMotion?1:.48f;
        }
        void Update()
        {
            if(fade.alpha>=1)return;
            elapsed+=Time.unscaledDeltaTime;fade.alpha=Mathf.SmoothStep(.48f,1,elapsed/.18f);
        }
    }
    public sealed class WornHide : MonoBehaviour
    {
        Texture2D stitching;
        public void Paint(UnityEngine.UI.RawImage target)
        {
            const int w=414,h=386;
            stitching=new Texture2D(w,h,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color32[w*h];
            for(int y=0;y<h;y++)for(int x=0;x<w;x++)
            {
                int u=Mathf.Min(x,w-1-x),v=Mathf.Min(y,h-1-y);
                int edge=Mathf.Min(u,v);
                int along=u<v?y:x;
                var color=new Color32(13,9,8,(byte)Mathf.Max(0,112-edge*5));
                if(edge>12){
                    int grain=((x*73+y*83+x*y*11)^(x>>2))&31;
                    int fold=(int)(5*Mathf.Sin(x*.086f+Mathf.Sin(y*.08f)));
                    color=(grain+fold>23)?new Color32(194,139,88,17):new Color32(19,10,8,(byte)(grain/2+7));
                    if(edge<17&&along%14<7)color=new Color32(104,54,32,93);
                }
                if(edge>=6&&edge<=9)color=new Color32(14,10,9,135);
                if((edge==7||edge==8)&&along%10<6)color=new Color32(197,150,103,181);
                int r=(u-14)*(u-14)+(v-14)*(v-14);
                if(r<=27)color=r>16?new Color32(21,14,11,255):v>14?new Color32(186,148,89,255):new Color32(104,73,49,255);
                // Embossed frond cut into the four corners of the hide.
                if(u>16&&v>16&&u<82&&v<65)
                {
                    float spine=17+30*Mathf.Exp(-(u-17)*.061f),delta=v-spine;
                    float blade=(u-16)%12;
                    if(Mathf.Abs(delta)<1.15f||delta>1&&delta<12&&Mathf.Abs(blade-10+delta*.65f)<Mathf.Sin(delta*.26f)*2.6f)
                        color=new Color32(164,124,88,(byte)(150-u));
                }
                pixels[y*w+x]=color;
            }
            stitching.SetPixels32(pixels);stitching.Apply(false,true);target.texture=stitching;
        }
        void OnDestroy(){if(stitching!=null)Destroy(stitching);}
    }

    public sealed class SatchelPortrait : MonoBehaviour
    {
        readonly CompleteOutfitSpriteCache cache=new CompleteOutfitSpriteCache();
        CharacterVisualLibrary library;
        UnityEngine.UI.Image image;
        CharacterIdentity shown;
        int last=-1;
        public void Show(CharacterAppearance appearance)
        {
            if(image==null)image=GetComponent<UnityEngine.UI.Image>();
            if(library==null)library=Resources.Load<CharacterVisualLibrary>("CharacterVisualLibrary");
            var current=appearance!=null?appearance.VisibleIdentity:null;
            image.enabled=current!=null&&library!=null&&library.Motion!=null;
            if(!image.enabled){shown=null;return;}
            shown=current;cache.SetIdentity(shown.Copy());last=-1;LateUpdate();
        }
        void LateUpdate()
        {
            if(shown==null||image==null||!image.enabled)return;
            int frame=EdrathUiTheme.ReducedMotion?0:Mathf.FloorToInt(Time.unscaledTime*5)%8;
            if(frame==last)return;
            image.sprite=cache.Resolve(library.Motion.Frame(PixelGait.Idle,0,frame),0);
            last=frame;
        }
        void OnDestroy()=>cache.Dispose();
    }
}

