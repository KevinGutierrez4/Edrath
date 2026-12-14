using System;
using System.Collections.Generic;
using System.Text;
using Edrath.Inventory;
using Edrath.UI;
using UnityEngine;

namespace Edrath.Veldrath
{
    public sealed partial class VeldrathQuestWorld
    {
        Canvas questCanvas;RectTransform questPanel;UnityEngine.UI.Text title,body,tracker,pageText,journalLaunch;string lastJournalHint;float nextHintCheck;
        readonly List<UnityEngine.UI.Button> questRows=new List<UnityEngine.UI.Button>();
        readonly List<UnityEngine.UI.Button> optionButtons=new List<UnityEngine.UI.Button>();
        readonly List<UnityEngine.UI.Button> filterButtons=new List<UnityEngine.UI.Button>();
        readonly List<VeldrathQuestDefinition> visibleQuests=new List<VeldrathQuestDefinition>();
        UnityEngine.UI.Button previous,next,track;UnityEngine.UI.ScrollRect scroll;
        UnityEngine.UI.LayoutElement bodyLayout;UnityEngine.UI.Image portrait;UnityEngine.UI.Text speakerBio;
        bool journalMode;int questPage,questFilter=-1,chapterFilter=0; readonly List<UnityEngine.UI.Button> chapters=new List<UnityEngine.UI.Button>();string selectedQuest;
        public string TrackedQuestId=>Session.TrackedVeldrathQuest;
        Edrath.InputSystem.GameplayInputReader JournalReader=>Canonical.Host.Arena.Player.InputSource as Edrath.InputSystem.GameplayInputReader??Edrath.Learning.PlayerLearningDirector.Current?.Binding?.Reader;
        string JournalHint=>Edrath.Learning.GuideControls.Display(JournalReader,"QuestJournal",Edrath.Learning.GuideControls.GamepadActive(JournalReader));
        void RefreshJournalBinding()
        {UpdateCodexScroll();if(Time.unscaledTime<nextHintCheck)return;nextHintCheck=Time.unscaledTime+.5f;string hint=JournalHint;if(hint==lastJournalHint)return;lastJournalHint=hint;if(journalLaunch!=null)journalLaunch.text=hint+" · Diario";UpdateQuestTracker();}
        public bool QuestContextOpen=>questPanel!=null&&questPanel.gameObject.activeSelf;
        public bool JournalOpen=>QuestContextOpen&&journalMode;
        public string DisplayedText=>body!=null?body.text:"";
        static RectTransform Q(Transform parent,string id,float x,float y,float w,float h)=>PrototypeUiFactory.Rect(id,parent,new Vector2(0,1),new Vector2(0,1),new Vector2(x,-y-h),new Vector2(x+w,-y));
        UnityEngine.UI.Button QButton(Transform parent,string id,string text,float x,float y,float w,float h,UnityEngine.Events.UnityAction action)
        {var b=PrototypeUiFactory.Button(Q(parent,id,x,y,w,h),id,text,action);b.GetComponentInChildren<UnityEngine.UI.Text>().fontSize=16;return b;}
        void CreateQuestInterface()
        {
            questCanvas=PrototypeUiFactory.Overlay("VeldrathCampaignQuests",155);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(questCanvas.gameObject,gameObject.scene);
            var launch=PrototypeUiFactory.Rect("JournalEntry",questCanvas.transform,Vector2.one,Vector2.one,new Vector2(-185,-371),new Vector2(-15,-343));
            journalLaunch=PrototypeUiFactory.Button(launch,"OpenVeldrathJournal","Diario",()=>OpenJournal()).GetComponentInChildren<UnityEngine.UI.Text>();
            Edrath.UI.PadPrompt.Attach(journalLaunch.transform,"QuestJournal","Misiones");
            journalLaunch.fontSize=14;
            tracker=Canonical.QuestJournalView;if(tracker==null)throw new InvalidOperationException("Existing campaign objective label required.");tracker.fontSize=14;tracker.alignment=TextAnchor.UpperLeft;tracker.raycastTarget=false;((RectTransform)tracker.transform.parent).offsetMin=new Vector2(18,-256);
            questPanel=PrototypeUiFactory.Rect("QuestContext",questCanvas.transform,Vector2.one*.5f,Vector2.one*.5f,new Vector2(-480,-315),new Vector2(480,315));
            Edrath.UI.InkboundArt.ReadingSurface(questPanel);
            var trim=Q(questPanel,"SageTrim",0,0,960,3).gameObject.AddComponent<UnityEngine.UI.Image>();trim.color=Color.clear;trim.raycastTarget=false;
            title=PrototypeUiFactory.Label(Q(questPanel,"Title",24,14,910,45),"Text","",23);title.alignment=TextAnchor.MiddleLeft;
            for(int i=0;i<5;i++){int filter=i-1;filterButtons.Add(QButton(questPanel,"Filter"+i,new[]{"Todas","Principal","Secundaria","Secretos","Oficios"}[i],24+i*180,66,171,34,()=>{questFilter=filter;questPage=0;RefreshJournal();}));}
            for(int i=0;i<9;i++){int index=i;var b=QButton(questPanel,"QuestRow"+i,"",24,155+i*38,290,34,()=>{if(questFilter==3){ShowTrade(questPage*5+index);return;}int row=questPage*9+index;if(row<visibleQuests.Count){selectedQuest=visibleQuests[row].id;ShowQuest(Catalogue.Find(selectedQuest));}});b.GetComponentInChildren<UnityEngine.UI.Text>().alignment=TextAnchor.MiddleLeft;questRows.Add(b);}
            portrait=Q(questPanel,"SpeakerPortrait",40,130,250,260).gameObject.AddComponent<UnityEngine.UI.Image>();portrait.preserveAspect=true;portrait.raycastTarget=false;
            speakerBio=PrototypeUiFactory.Label(Q(questPanel,"SpeakerBiography",30,400,280,155),"Text","",16);speakerBio.alignment=TextAnchor.UpperLeft;
            var root=Q(questPanel,"ScrollText",335,155,595,317);scroll=root.gameObject.AddComponent<UnityEngine.UI.ScrollRect>();scroll.horizontal=false;scroll.movementType=UnityEngine.UI.ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=35;
            var viewport=PrototypeUiFactory.Rect("Viewport",root,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);var background=viewport.gameObject.AddComponent<UnityEngine.UI.Image>();background.color=new Color(0,0,0,.06f);viewport.gameObject.AddComponent<UnityEngine.UI.Mask>().showMaskGraphic=false;
            var content=PrototypeUiFactory.Rect("Content",viewport,new Vector2(0,1),Vector2.one,Vector2.zero,Vector2.zero);content.pivot=new Vector2(.5f,1);
            var layout=content.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();layout.childControlHeight=true;layout.childForceExpandHeight=false;layout.childControlWidth=true;layout.childForceExpandWidth=true;
            var fitter=content.gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>();fitter.verticalFit=UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
            var bodyRect=Q(content,"NarrativeText",0,0,580,350);bodyLayout=bodyRect.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();bodyLayout.minHeight=100;body=PrototypeUiFactory.Label(bodyRect,"Text","",18);body.alignment=TextAnchor.UpperLeft;body.horizontalOverflow=HorizontalWrapMode.Wrap;body.verticalOverflow=VerticalWrapMode.Overflow;
            scroll.viewport=viewport;scroll.content=content;
            for(int i=0;i<3;i++){int index=i;optionButtons.Add(QButton(questPanel,"NarrativeChoice"+i,"",335,485+i*35,595,31,()=>Choose(index)));}
            previous=QButton(questPanel,"PreviousQuests","←",24,511,65,34,()=>{questPage=Mathf.Max(0,questPage-1);RefreshJournal();});
            next=QButton(questPanel,"NextQuests","→",249,511,65,34,()=>{questPage++;RefreshJournal();});
            pageText=PrototypeUiFactory.Label(Q(questPanel,"QuestPage",94,511,150,34),"Text","",16);
            track=QButton(questPanel,"TrackQuest","Seguir misión",335,585,210,30,()=>{if(Session.TrackVeldrathQuest(Session.PendingVeldrathRequirement(Catalogue.Find(selectedQuest),Catalogue))){UpdateQuestTracker();Canonical.Host.Panel.Close();}});
            QButton(questPanel,"CloseQuestContext","Cerrar",730,585,200,30,()=>Canonical.Host.Panel.Close());
            for(int i=0;i<4;i++){int chapter=i;chapters.Add(QButton(questPanel,"Chapter"+i,new[]{"I · Lamento","II · Susurros","III · Polen","IV · Santuario"}[i],24+i*230,107,220,32,()=>{if(questFilter==3)questFilter=-1;chapterFilter=chapter;questPage=0;selectedQuest=null;RefreshJournal();}));}
            questPanel.GetComponent<UnityEngine.UI.Image>().raycastTarget=false;
            questPanel.Find("SageTrim").gameObject.SetActive(false);
            foreach(var t in questPanel.GetComponentsInChildren<UnityEngine.UI.Text>(true))EdrathPanelStyle.Text(t);
            foreach(var b in questPanel.GetComponentsInChildren<UnityEngine.UI.Button>(true))EdrathPanelStyle.Button(b);
            BuildCodexPresentation();CreateConversation();questPanel.gameObject.SetActive(false);
        }
        public bool OpenJournal()
        {
            if(!Usable||!Canonical.Host.Panel.BeginContext("Diario de Veldrath"))return false;
            currentNode=null;journalMode=true;var focus=EffectiveTrackedQuest();if(focus!=null){chapterFilter=focus.chain;selectedQuest=focus.id;}questPanel.gameObject.SetActive(true);RefreshJournal();
            if(UnityEngine.EventSystems.EventSystem.current!=null)UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(questRows[Mathf.Clamp(visibleQuests.FindIndex(q=>q.id==selectedQuest)-questPage*9,0,questRows.Count-1)].gameObject);return true;
        }
        string Status(CampaignQuestStatus s)=>new[]{"Requisitos pendientes","Disponible · habla con su responsable","En curso","Recompensa pendiente · libera espacio","Completada","Resolución perdida"}[(int)s];
        int tradeIndex;
        void ShowTrade(int index)
        {
            tradeIndex=index;
            int done=0;
            foreach(var location in sites)if(Session.HasClaimed(location.Reward))done++;
            for(int rowIndex=0;rowIndex<questRows.Count;rowIndex++){
                int n=questPage*5+rowIndex;
                var row=questRows[rowIndex];row.gameObject.SetActive(rowIndex<5);
                if(rowIndex>=5)continue;
                bool paid=Session.HasClaimed(sites[n].Reward);
                bool hidden=n>=10&&!Session.HasClaimed(sites[n-5].Key);
                row.GetComponentInChildren<UnityEngine.UI.Text>().text=hidden?"¿? · "+sites[n-5].Name:(paid?"✓ ":"· ")+sites[n].Name;
                EdrathPanelStyle.Button(row,n==index);
            }
            chapterSummary.text="OFICIOS   "+done+" / "+sites.Length+" encargos";
            var site=sites[index];bool complete=Session.HasClaimed(site.Reward),taken=Session.HasClaimed(site.Key);
            bool hunt=site.Boss!=null;
            bool hiddenHunt=hunt&&!Session.HasClaimed(sites[index-5].Key);
            bool victory=hunt&&Session.HasClaimed(site.Victory);
            bool equipped=hunt?victory:complete||Session.HasCrafted(site.Product)||Session.Count(site.Product)>0;
            chapterSeal.Kind=chapterImpression.Kind=hunt?4:site.Material=="material.ore"?12:2;
            chapterSeal.SetVerticesDirty();chapterImpression.SetVerticesDirty();
            entryTitle.text=hiddenHunt?"Rastro desconocido":site.Name;
            entryStatus.text=complete?"Completado":hiddenHunt?"Falta una pista":hunt?(victory?"Recogé el botín":"Minijefe · Nv. "+site.Level):taken?"Volvé a la mesa de trabajo":"Recolección";
            entryProgress.text=(hunt?"Cacería":"Oficio")+" · "+((taken?1:0)+(equipped?1:0))+" / 2   ·   "+(hiddenHunt?"Sin identificar":hunt?site.Boss:ItemCatalogue.Get(site.Product).Name);
            if(hiddenHunt){SetBodyText("Recogé los recursos de "+sites[index-5].Name+" para identificar la guarida en el mapa local.");return;}
            var text=new StringBuilder(site.Story).AppendLine().AppendLine();
            if(hunt)text.AppendLine((victory?"✓ ":"· ")+"Derrotá a "+site.Boss);
            text.Append(taken?"✓ ":"· ").Append("Recolectá en ").Append(site.Name).Append("   +").Append(site.Amount).Append(" ").AppendLine(ItemCatalogue.Get(site.Material).Name);
            if(!taken&&site.Root!=null){
                var delta=site.Root.position-Canonical.Host.Actor.transform.position;
                var bearing=Mathf.RoundToInt(Mathf.Atan2(delta.x,delta.z)/45f*Mathf.Rad2Deg);
                string direction=new[]{"N","NE","E","SE","S","SO","O","NO"}[(bearing+8)%8];
                text.AppendLine("Desde aquí   "+direction+"   ·   "+Mathf.RoundToInt(new Vector2(delta.x,delta.z).magnitude)+" m en línea recta");
            }else if(!taken)text.AppendLine("Buscá el paraje en el exterior de Veldrath.");
            if(!hunt){
                text.Append(equipped?"✓ ":"· ").Append("Fabricá o conseguí ").AppendLine(ItemCatalogue.Get(site.Product).Name);
                foreach(var cost in CraftingCatalogue.Get(site.Product).Cost)
                    text.Append("    ").Append(ItemCatalogue.Get(cost.id).Name).Append("   ").Append(Session.Count(cost.id)).Append(" / ").AppendLine(cost.count.ToString());
                if(index>=5)text.AppendLine(taken?"Rastro · "+sites[index+5].Name:"Hay un rastro junto a los recursos.");
            }
            text.AppendLine().Append(complete?"Recibiste 12 monedas.":"Recompensa en el exterior de Veldrath · 12 monedas");
            SetBodyText(text.ToString());
        }
        void RefreshJournal()
        {
            if(!journalMode)return;SetCodexMode(true);title.text="VELDRATH · DIARIO Y TESTIMONIOS";visibleQuests.Clear();
            portrait.gameObject.SetActive(false);speakerBio.gameObject.SetActive(false);foreach(var button in filterButtons)button.gameObject.SetActive(true);
            foreach(var q in Catalogue.quests)if(q.chain==chapterFilter&&(questFilter<0||(questFilter==0&&q.type=="Principal")||(questFilter==1&&q.type=="Secundaria")||(questFilter==2&&q.type=="Secreto"))&&(q.type!="Secreto"||JournalNarrativeKnown(q)))visibleQuests.Add(q);
            for(int i=0;i<chapters.Count;i++){chapters[i].gameObject.SetActive(true);EdrathPanelStyle.Button(chapters[i],chapterFilter==i);}
            for(int i=0;i<filterButtons.Count;i++)EdrathPanelStyle.Button(filterButtons[i],questFilter==i-1);
            if(questFilter==3){
                foreach(var chapter in chapters)chapter.gameObject.SetActive(false);
                foreach(var option in optionButtons)option.gameObject.SetActive(false);
                questPage=Mathf.Clamp(questPage,0,2);
                previous.gameObject.SetActive(true);next.gameObject.SetActive(true);
                previous.interactable=questPage>0;next.interactable=questPage<2;
                pageText.gameObject.SetActive(true);pageText.text=new[]{"Oficios","Pistas","Cacerías"}[questPage]+" · "+(questPage+1)+"/3";
                track.gameObject.SetActive(false);
                ShowTrade(tradeIndex/5==questPage?tradeIndex:questPage*5);return;
            }
        visibleQuests.Sort((a,b)=>{int ActiveRank(VeldrathQuestDefinition q){var s=Session.VeldrathQuestStatus(q);return s==CampaignQuestStatus.Active||s==CampaignQuestStatus.Ready?0:s==CampaignQuestStatus.Available?1:s==CampaignQuestStatus.Completed?3:2;}int rank=ActiveRank(a).CompareTo(ActiveRank(b));return rank!=0?rank:string.CompareOrdinal(a.id,b.id);});
            questPage=Mathf.Clamp(questPage,0,Mathf.Max(0,(visibleQuests.Count-1)/9));
            for(int i=0;i<questRows.Count;i++)
            {
                int index=questPage*9+i;bool has=index<visibleQuests.Count;questRows[i].gameObject.SetActive(has);
                if(has){var q=visibleQuests[index];questRows[i].GetComponentInChildren<UnityEngine.UI.Text>().text=(Session.QuestComplete(q.id)?"✓ ":"· ")+(q.type=="Secreto"&&!JournalNarrativeKnown(q)?"Secreto por descubrir":q.name);}
            }
            previous.gameObject.SetActive(true);next.gameObject.SetActive(true);pageText.gameObject.SetActive(true);track.gameObject.SetActive(true);
            previous.interactable=questPage>0;next.interactable=(questPage+1)*9<visibleQuests.Count;pageText.text=(questPage+1)+" / "+Mathf.Max(1,(visibleQuests.Count+8)/9);
            bool onPage=false;for(int i=questPage*9;i<Mathf.Min(visibleQuests.Count,(questPage+1)*9);i++)if(visibleQuests[i].id==selectedQuest)onPage=true;
            if(!onPage)selectedQuest=visibleQuests.Count>0?visibleQuests[questPage*9].id:null;
            if(selectedQuest!=null)ShowQuest(Catalogue.Find(selectedQuest));
            else if(questFilter==2){
                entryTitle.text="Secretos";entryStatus.text="";entryProgress.text="Sin indicios registrados en este capítulo.";
                SetBodyText("SECRETO POR DESCUBRIR\n\nExamina las inscripciones y los objetos fuera del sendero. Cuando encuentres un indicio, podrás consultarlo aquí.");
                track.interactable=false;
            }
            else{entryTitle.text="Sin entradas";entryStatus.text="";entryProgress.text="Prueba otra categoría o continúa explorando.";SetBodyText("");track.interactable=false;}
            foreach(var option in optionButtons)option.gameObject.SetActive(false);
        }
        bool JournalNarrativeKnown(VeldrathQuestDefinition q)
        {
            if(Session.VeldrathQuestStatus(q)==CampaignQuestStatus.Locked)return false;
            if(q.type=="Principal"||Session.QuestComplete(q.id))return true;
            if(q.type!="Secreto"&&Session.QuestAccepted(q.id))return true;
            foreach(var o in q.objectives)foreach(string id in o.events)if(Session.VeldrathFact(id))return true;
            return false;
        }
        void ShowQuest(VeldrathQuestDefinition q)
        {
            DressQuestEntry(q);
            for(int row=0;row<questRows.Count;row++){int index=questPage*9+row;if(index<visibleQuests.Count)EdrathPanelStyle.Button(questRows[row],visibleQuests[index].id==q.id);}
            if(!JournalNarrativeKnown(q))
            {
                var pending=new StringBuilder(q.type=="Secreto"?"SECRETO POR DESCUBRIR":"HISTORIA POR COMENZAR");
                if(q.type=="Secreto")pending.AppendLine("\nExplora las rutas y examina sus indicios. El diario conservará las pistas cuando las encuentres.");
                else if(Session.VeldrathQuestStatus(q)==CampaignQuestStatus.Available)pending.AppendLine("\nHabla con "+q.giver+" para conocer esta historia.");
                else pending.AppendLine("\nRequisitos pendientes. Las revelaciones se registrarán cuando esta historia comience.");
                if(q.requires.Length>0){pending.AppendLine("\nRequisitos:");foreach(string id in q.requires)pending.AppendLine((Session.QuestComplete(id)?"✓ ":"□ ")+Catalogue.Find(id).name);}
                var prerequisite=Session.PendingVeldrathRequirement(q,Catalogue);
                track.GetComponentInChildren<UnityEngine.UI.Text>().text=prerequisite!=q?"Seguir requisito":"Seguir misión";
                track.interactable=q.type!="Secreto"&&prerequisite!=null&&Session.VeldrathQuestStatus(prerequisite)!=CampaignQuestStatus.Completed;
                SetBodyText(pending.ToString());return;
            }
            track.GetComponentInChildren<UnityEngine.UI.Text>().text="Seguir misión";
            var b=new StringBuilder("ESTADO · "+Status(Session.VeldrathQuestStatus(q))+"\n\n");
            VeldrathQuestObjective current=null;int done=0,total=0;foreach(var objective in q.objectives)if(!objective.optional){total++;if(Session.VeldrathObjectiveComplete(objective))done++;else if(current==null)current=objective;}
            b.AppendLine("PROGRESO · "+done+" / "+total);
            if(Session.VeldrathQuestStatus(q)==CampaignQuestStatus.Available)b.AppendLine("QUÉ DEBES HACER\nHabla con "+q.giver+" para comenzar.");
            else if(current!=null)b.AppendLine("OBJETIVO ACTUAL\n"+current.text+"\n\nDÓNDE CONTINUAR\n"+current.location);
            else b.AppendLine(Session.QuestComplete(q.id)?"Todos los objetivos obligatorios están completados.":"Objetivos cumplidos. Comprueba el espacio de la mochila para recibir la recompensa.");
            b.AppendLine("\nPASOS DE LA MISIÓN");
            foreach(var o in q.objectives)b.AppendLine((Session.VeldrathObjectiveComplete(o)?"✓ ":"□ ")+o.text+(o.optional?" (opcional)":"")+"\n   "+o.location);
            b.AppendLine().AppendLine("HISTORIA").AppendLine(q.description).AppendLine().AppendLine(q.story);
            if(q.requires.Length>0){b.AppendLine("\nRequisitos:");foreach(string id in q.requires){var pre=Catalogue.Find(id);b.AppendLine((Session.QuestComplete(id)?"✓ ":"□ ")+pre.name);}}
            b.AppendLine("\nRecompensa: "+q.experience+" EXP");foreach(var item in q.rewards)b.AppendLine(item.count+" × "+ItemCatalogue.Get(item.id).Name);
            foreach(string id in q.linkedNodes)
            {
                var node=Array.Find(Catalogue.nodes,n=>n.id==id);if(node==null||!Session.VeldrathFact(node.eventId))continue;
                b.AppendLine("\nTESTIMONIO · "+node.label).AppendLine(node.text);
                for(int i=0;i<node.choices.Length;i++)if(Session.VeldrathFact("choice."+node.id+"."+i)){
                    var decision=node.choices[i];
                    b.AppendLine("\nDecisión · "+decision.label).AppendLine(decision.reply).AppendLine("Consecuencia · "+decision.consequence);
                    AppendWitness(b,decision);
                }
            }
            if(Session.VeldrathQuestStatus(q)==CampaignQuestStatus.Ready)b.AppendLine("La mochila no admite aún la recompensa. Libera espacio: se entregará una sola vez.");
            track.interactable=Session.VeldrathQuestStatus(q)!=CampaignQuestStatus.Locked&&Session.VeldrathQuestStatus(q)!=CampaignQuestStatus.Failed&&Session.VeldrathQuestStatus(q)!=CampaignQuestStatus.Completed;
            if(q.type=="Principal"&&q.chain>=0&&q.chain<TraceStart.Length){
                int traces=(Session.VeldrathFact(TraceStart[q.chain])?1:0)+(Session.VeldrathFact(TraceEnd[q.chain])?1:0);
                if(traces>0)b.AppendLine(Session.HasClaimed("veldrath:echo-pair:"+q.chain)
                    ?"\nDos huellas, una historia · 2/2 · Investigación completada"
                    :"\nInvestigación opcional · "+traces+"/2 huellas en "+Edrath.Core.VeldrathRegionalLocations.DungeonName(q.chain));
            }
            b.AppendLine("\n"+q.failure);SetBodyText(b.ToString());
        }
        bool EarlierReport(VeldrathQuestNode n)=>n.choices.Length>0 &&
            !string.IsNullOrEmpty(n.choices[0].witness)&&Session.VeldrathFact(n.eventId)&&!Session.VeldrathFact("choice."+n.id);
        void AppendWitness(StringBuilder b,VeldrathQuestChoice c)
        {
            if(string.IsNullOrEmpty(c.witness)||!Session.VeldrathFact(c.at))return;
            var person=Array.Find(Catalogue.npcs,x=>x.id==c.witness);
            if(person!=null)b.AppendLine("\n"+person.name+" · «"+c.followUp+"»");
        }
        void ShowNode(VeldrathQuestNode n)
        {
            SetCodexMode(false);
            foreach(var chapter in chapters)chapter.gameObject.SetActive(false);
            title.text=n.speaker.ToUpperInvariant()+" · "+n.label;var b=new StringBuilder(n.text);
            if(n.choices.Length>0&&Session.VeldrathFact("choice."+n.id))for(int i=0;i<n.choices.Length;i++)if(Session.VeldrathFact("choice."+n.id+"."+i))b.AppendLine("\n\n"+n.choices[i].reply).AppendLine("\nConsecuencia: "+n.choices[i].consequence);
            if(EarlierReport(n)){b.Clear();b.Append("Este informe ya se entregó en tu partida anterior. El archivo conserva el resultado sin atribuirte una decisión.");}
            if(n.npc>=0){
                string memory=NpcReaction(n.npc).Trim();
                if(memory.Length>0)b.AppendLine("\n\n"+memory);
            }
            if((n.id=="g.sisterA"||n.id=="g.sisterB")&&Session.VeldrathFact("lia.released"))b.AppendLine("\nEl eco quedó en silencio. Lo que lees es la copia conservada en tu diario.");
            if(n.id=="r.tree"&&Session.VeldrathFact("r.treeLost"))b.AppendLine("\nLa corteza ya no responde; conservas la transcripción anterior al corte.");
            foreach(string id in n.accepts){var q=Catalogue.Find(id);b.AppendLine("\n"+q.name+" · "+Status(Session.VeldrathQuestStatus(q)));}
            SetBodyText(b.ToString());PresentLine(n);foreach(var button in filterButtons)button.gameObject.SetActive(false);
            portrait.gameObject.SetActive(n.npc>=0);speakerBio.gameObject.SetActive(true);
            if(n.npc>=0){var npc=Catalogue.npcs[n.npc];portrait.sprite=Resources.Load<RegionalUrbanNpcCatalogue>("VeldrathQuests/Npcs").Entries[n.npc].Art.Frame(0,0);speakerBio.text=npc.personality+"\n\n"+npc.relationship;}
            else speakerBio.text=Edrath.Core.VeldrathRegionalLocations.DungeonName(n.chain)+"\n\nLas pistas descubiertas y sus consecuencias quedan registradas en el diario.";
            foreach(var row in questRows)row.gameObject.SetActive(false);
            previous.gameObject.SetActive(false);next.gameObject.SetActive(false);pageText.gameObject.SetActive(false);track.gameObject.SetActive(false);
            for(int i=0;i<optionButtons.Count;i++)
            {
                bool show=i<n.choices.Length&&!EarlierReport(n)&&!Session.VeldrathFact("choice."+n.id);optionButtons[i].gameObject.SetActive(show);
                if(show){var c=n.choices[i];string costs="";foreach(var cost in c.costs)costs+=" · "+cost.count+" "+ItemCatalogue.Get(cost.id).Name;optionButtons[i].GetComponentInChildren<UnityEngine.UI.Text>().text=c.label+costs+(c.resistMandate?" · castigo del Mandato":"");optionButtons[i].interactable=CanChoose(i);}
            }
            if(UnreadTrace(n))ShowTrace();else ShowFieldWork(n);
        }
        void SetBodyText(string text)
        {
            body.text=text;Canvas.ForceUpdateCanvases();bodyLayout.preferredHeight=EdrathPanelGlyphs.PreferredHeight(body,scroll.viewport.rect.width)+20;
            UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);scroll.verticalNormalizedPosition=1;
        }
        public string NpcReaction(int id)
        {
            var n=Catalogue.npcs[id];
            var b=new StringBuilder();
            foreach(var node in Catalogue.nodes)
                foreach(var choice in node.choices)
                    if(choice.witness==n.id && Session.VeldrathFact(choice.eventId) && Session.VeldrathFact(choice.at))
                        b.AppendLine("\n"+choice.followUp);
            void React(string npc,string fact,string text){if(n.id==npc&&Session.VeldrathFact(fact))b.AppendLine("\n"+text);}
            React("alda","teren.gone","Su nombre queda en el registro. Su regreso ya no puede quedar pendiente.");
            React("alda","teren.alive","Teren ha vuelto. Esta vez el mapa conserva el nombre de quien lo sacó.");
            React("alda","archive.open","Las familias podrán consultar el testimonio; he marcado lo que aún ignoramos.");
            React("alda","r.private","La copia reservada está con Iria. Las familias siguen esperando una explicación pública.");
            React("iria","r.logPartial","Falta el reverso del parte. No llamaré completa a una historia que decide olvidar a alguien.");
            React("iria","r.logFull","Conservaste las dos versiones. El regreso de Teren no borra la responsabilidad de la expedición.");
            React("iria","archive.private","Dejé una lectura reservada en el Santuario, lejos del circuito de savia.");
            React("iria","archive.voice","La comparación del eco conservado está junto a la primera cámara del Santuario.");
            React("teren","r.logFull","Dejaste las dos versiones. Cuando Alda me pregunte por el regreso, responderé por lo que hice y por lo que no hice.");
            React("teren","r.logPartial","El parte no cuenta todo. Que falte una página no me devuelve la tranquilidad.");
            React("elian","elian.alive","Mara me oyó llegar sin seguir una voz prestada. Si vuelvo al bosque, miraré las marcas, no las apariciones.");
            React("selan","patient.saved","Ya puedo terminar una frase sin perder el aire. Maela dice que siga descansando; por primera vez no temo cerrar los ojos.");
            React("mara","elian.lost","Elian siguió la voz. Marcaré el sitio para que nadie vuelva a confundirla con un regreso.");
            React("mara","elian.alive","Elian se queda conmigo. Si vuelve a oír una llamada, podrá contestarle alguien real.");
            React("mara","lia.released","Por primera vez escuché el silencio después de su canción. Ya no me pide volver.");
            React("mara","archive.voice","Conservo la canción sabiendo que es un fragmento, no una promesa de regreso.");
            React("mara","mara.guide","Puedo señalarte la roca hendida y el cauce seco; esas referencias no cambian con las voces.");
            React("maela","patients.alive","Los evacuados respiran aquí. El polen ya no elige su siguiente paso.");
            React("maela","patients.isolated","Los demás siguen aislados con la medicina que entregaste; volveré a revisar su lámpara.");
            React("maela","patient.saved","Selan pudo recibir la dosis a tiempo. Su testimonio ya no depende de una cápsula sellada.");
            React("maela","patient.gone","La muestra sigue íntegra. Selan, para quien podíamos usarla, no sobrevivió al cierre del depósito.");
            React("sira","sira.peace","La cinta está conmigo. Su recuerdo ya no espera al otro lado del sello.");
            React("sira","sira.memory","Puedo escuchar el recuerdo fuera del sello. La cinta no volverá a alimentar las raíces.");
            React("oren","families.informed","Las familias conocen la verdad del vivero. Ahora los nombres tienen a quién volver.");
            React("oren","names.witness","Reconozco la sílaba que copiaste del árbol. Su nombre también figura en mi lista de cortejos.");
            React("oren","graves.restored","Anel y Doria vuelven a tener nombre sobre su tumba.");
            React("oren","families.names","Llevaré los nombres a quienes todavía puedan pronunciarlos en casa.");
            return b.ToString();
        }
        VeldrathQuestDefinition EffectiveTrackedQuest()
        {
            VeldrathQuestDefinition q=Catalogue.Find(Session.TrackedVeldrathQuest);
            if(q==null||q.type=="Secreto"&&!JournalNarrativeKnown(q)||Session.VeldrathQuestStatus(q)==CampaignQuestStatus.Completed||Session.VeldrathQuestStatus(q)==CampaignQuestStatus.Failed||Session.VeldrathQuestStatus(q)==CampaignQuestStatus.Locked)
            {
                q=null;int local=Canonical.LocalDungeonIndex>=0?Canonical.LocalDungeonIndex:Canonical.InSanctuary?3:0;
                foreach(var candidate in Catalogue.quests)if(candidate.chain==local&&candidate.type=="Principal"&&Session.VeldrathQuestStatus(candidate)==CampaignQuestStatus.Active){q=candidate;break;}
                if(q==null&&SceneCode=="outside")foreach(var candidate in Catalogue.quests)if(candidate.type=="Principal"&&Session.VeldrathQuestStatus(candidate)==CampaignQuestStatus.Active){q=candidate;break;}
            }
            if(q==null&&SceneCode=="outside")foreach(var candidate in Catalogue.quests)if(candidate.id.EndsWith(":preparation")&&Session.VeldrathQuestStatus(candidate)==CampaignQuestStatus.Active){q=candidate;break;}
            return q;
        }
        void UpdateQuestTracker()
        {
            var q=EffectiveTrackedQuest();
            if(q==null){tracker.text="";return;}
            var b=new StringBuilder(q.name);VeldrathQuestObjective pending=null;int completed=0;foreach(var o in q.objectives){if(Session.VeldrathObjectiveComplete(o))completed++;else if(pending==null)pending=o;}
            if(Session.VeldrathQuestStatus(q)==CampaignQuestStatus.Available)b.Append("\nHabla con "+q.giver);
            else if(pending!=null)b.Append("\n"+pending.text);
            else b.Append("\nRecompensa pendiente · libera espacio");
            tracker.text=b.ToString();
        }
        void CloseQuestContext(){if(questPanel!=null)questPanel.gameObject.SetActive(false);currentNode=null;journalMode=false;TickLine();}
        void ScaleQuestPanel(){var size=((RectTransform)questCanvas.transform).rect.size;questPanel.localScale=Vector3.one*Mathf.Clamp(Mathf.Min((size.x-24)/960,(size.y-24)/630),.1f,1);}
    }
}
