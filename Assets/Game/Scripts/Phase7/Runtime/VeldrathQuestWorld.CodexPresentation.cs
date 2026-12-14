using Edrath.Inventory;
using Edrath.UI;
using UnityEngine;
namespace Edrath.Veldrath
{
    public sealed partial class VeldrathQuestWorld
    {
        static Font codexTitleFont;RectTransform journalPage;EdrathEngraving chapterSeal,chapterImpression;
        UnityEngine.UI.Text entryTitle,entryStatus,entryProgress,readingHint,chapterSummary;UnityEngine.UI.Scrollbar pageScrollbar;
        public string InspectedQuestId=>selectedQuest;
        void BuildCodexPresentation()
        {
            questPanel.gameObject.AddComponent<EdrathReadingNavigationGate>();
            journalPage=EdrathPanelStyle.Plate(questPanel,"BoundJournalPage",324,148,614,418,EdrathUiTheme.Hex(0x192021));
            TravelCanvas.Mount(questCanvas.transform,"Dungeons/Sanctuary",journalPage);
            EdrathPageTexture.Attach(journalPage,true);
            var horizon=Q(journalPage,"ForestHorizon",0,0,614,418).gameObject.AddComponent<UnityEngine.UI.RawImage>();
            horizon.texture=Resources.Load<Texture2D>("UICinematic/VeldrathRuin_v001");
            horizon.color=new Color(1,1,1,.18f);horizon.raycastTarget=false;
            EdrathEngraving.Create(journalPage,"Leaf",2,486,296,112,112,false).color=new Color(1,1,1,.13f);
            chapterImpression=EdrathEngraving.Create(journalPage,"ChapterImpression",1,295,154,290,260,false);chapterImpression.color=new Color(1,1,1,.038f);
            chapterSeal=EdrathEngraving.Create(questPanel,"ChapterSeal",1,341,157,88,88);
            entryTitle=PrototypeUiFactory.Label(Q(questPanel,"EntryTitle",442,154,474,53),"Text","",24);entryTitle.alignment=TextAnchor.MiddleLeft;
            entryStatus=PrototypeUiFactory.Label(Q(questPanel,"EntryStatus",442,207,474,29),"Text","",14);
            entryProgress=PrototypeUiFactory.Label(Q(questPanel,"EntryProgress",442,238,474,24),"Text","",13);
            EdrathPanelStyle.Text(entryTitle,24);if(codexTitleFont==null)codexTitleFont=Font.CreateDynamicFontFromOSFont("Georgia",24);entryTitle.font=codexTitleFont;EdrathPanelGlyphs.Attach(entryTitle);
            EdrathPanelStyle.Text(entryStatus,14,EdrathUiTheme.Brass);EdrathPanelStyle.Text(entryProgress,13,EdrathUiTheme.Muted);
            chapterSummary=PrototypeUiFactory.Label(Q(questPanel,"ChapterProgress",24,548,290,34),"Text","",12);EdrathPanelStyle.Text(chapterSummary,12,EdrathUiTheme.Muted);
            readingHint=PrototypeUiFactory.Label(Q(questPanel,"ReadingHint",350,550,565,16),"Text","Rueda · stick derecho · Re Pág / Av Pág",11);EdrathPanelStyle.Text(readingHint,11,EdrathUiTheme.Muted);
            var rail=Q(questPanel,"PageScrollRail",922,280,7,269);rail.gameObject.AddComponent<UnityEngine.UI.Image>().color=EdrathUiTheme.Hex(0x514732,.45f);
            pageScrollbar=rail.gameObject.AddComponent<UnityEngine.UI.Scrollbar>();var slide=EdrathUiTheme.Fill(rail,"Slide");slide.offsetMin=Vector2.one;slide.offsetMax=-Vector2.one;
            var handle=EdrathUiTheme.Fill(slide,"BrassThumb");var ink=handle.gameObject.AddComponent<UnityEngine.UI.Image>();ink.color=EdrathUiTheme.Brass;pageScrollbar.targetGraphic=ink;pageScrollbar.handleRect=handle;pageScrollbar.direction=UnityEngine.UI.Scrollbar.Direction.BottomToTop;
            pageScrollbar.navigation=new UnityEngine.UI.Navigation{mode=UnityEngine.UI.Navigation.Mode.None};scroll.verticalScrollbar=pageScrollbar;
            for(int i=0;i<questRows.Count;i++)
            {
                int slot=i;var button=questRows[i];var label=button.GetComponentInChildren<UnityEngine.UI.Text>();label.rectTransform.offsetMin=new Vector2(34,2);label.rectTransform.offsetMax=new Vector2(-5,-2);label.fontSize=14;
                EdrathEngraving.Create(button.transform,"QuestTypeSeal",10,5,6,23,23,false);
                button.gameObject.AddComponent<EdrathFocusPreview>().Preview=()=>{if(journalMode&&questFilter==3){if(slot<5&&questPage*5+slot!=tradeIndex)ShowTrade(questPage*5+slot);return;}int n=questPage*9+slot;if(journalMode&&n<visibleQuests.Count&&selectedQuest!=visibleQuests[n].id){selectedQuest=visibleQuests[n].id;ShowQuest(visibleQuests[n]);}};
            }
        }
        void SetCodexMode(bool journal)
        {
            if(journal)TickLine();
            chapterSummary.gameObject.SetActive(journal);journalPage.gameObject.SetActive(journal);chapterSeal.gameObject.SetActive(journal);entryTitle.gameObject.SetActive(journal);entryStatus.gameObject.SetActive(journal);entryProgress.gameObject.SetActive(journal);
            EdrathPanelStyle.Place((RectTransform)scroll.transform,journal?350:335,journal?280:155,journal?565:595,journal?264:317);
            EdrathPanelStyle.Place(pageScrollbar.GetComponent<RectTransform>(),journal?922:936,journal?280:155,7,journal?264:317);
            EdrathPanelStyle.Place((RectTransform)readingHint.transform.parent,journal?350:335,journal?550:472,565,16);
        }
        void UpdateCodexScroll()
        {
            if(!QuestContextOpen||scroll==null||pageScrollbar==null)return;
            float overflow=scroll.content.rect.height-scroll.viewport.rect.height;bool longPage=overflow>2;
            readingHint.gameObject.SetActive(longPage);pageScrollbar.gameObject.SetActive(longPage);if(!longPage)return;
            float axis=EdrathReadingInput.Axis();
            if(axis!=0)scroll.verticalNormalizedPosition=Mathf.Clamp01(scroll.verticalNormalizedPosition+axis*Time.unscaledDeltaTime*440/overflow);
        }
        void DressQuestEntry(VeldrathQuestDefinition q)
        {
            bool known=JournalNarrativeKnown(q);bool secret=q.type=="Secreto"&&!known;
            entryTitle.text=secret?"Secreto por descubrir":q.name;
            int stages=0;foreach(var item in Catalogue.quests)if(item.chain==q.chain&&item.type=="Principal"&&Session.QuestComplete(item.id))stages++;
            chapterSummary.text="ARCO PRINCIPAL  "+stages+" / 8 etapas\nPreparación: "+(Session.QuestComplete("veldrath:q:"+(q.chain+1)+":preparation")?"completada":"pendiente");
            string step=q.type=="Principal"?"Etapa "+q.id.Substring(q.id.LastIndexOf(':')+1)+" / 8":q.type;entryStatus.text=step+" · "+Status(Session.VeldrathQuestStatus(q));
            int complete=0;foreach(var o in q.objectives)if(Session.VeldrathObjectiveComplete(o))complete++;
            entryProgress.text=known?complete+" / "+q.objectives.Length+" objetivos  ·  "+q.giver:"Las pistas se incorporan al descubrirlas.";
            chapterSeal.Kind=chapterImpression.Kind=q.chain+1;chapterSeal.SetVerticesDirty();chapterImpression.SetVerticesDirty();
            for(int i=0;i<questRows.Count;i++){int n=questPage*9+i;if(n>=visibleQuests.Count)continue;var item=visibleQuests[n];var seal=questRows[i].GetComponentInChildren<EdrathEngraving>();seal.Kind=Session.QuestComplete(item.id)?11:item.type=="Principal"?1:item.type=="Secreto"?9:10;seal.SetVerticesDirty();}
        }
    }
}
