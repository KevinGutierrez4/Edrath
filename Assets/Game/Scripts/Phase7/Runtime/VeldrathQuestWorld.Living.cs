using Edrath.Inventory;
using Edrath.UI;
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
namespace Edrath.Veldrath
{
    public sealed partial class VeldrathQuestWorld
    {
        RectTransform conversationFrame;
        EdrathEngraving chapterArt;
        Text chapterCaption,conversationHint;
        CanvasGroup revealGroup;
        EdrathPanelGlyphs ink;
        float revealStart;
        string revealedNode;
        void CreateConversation()
        {
            conversationFrame=Q(questPanel,"Testimonio",22,71,916,494);
            conversationFrame.SetAsFirstSibling();
            // Keep the illustration above the panel skin, behind the conversation itself.
            conversationFrame.SetSiblingIndex(Mathf.Max(0,portrait.transform.GetSiblingIndex()-1));
            var plate=EdrathPanelStyle.Plate(conversationFrame,"PortraitGround",0,6,289,303,EdrathUiTheme.Hex(0x142724));
            EdrathPageTexture.Attach(plate,true);
            chapterArt=EdrathEngraving.Create(plate,"Woodcut",1,12,18,265,265,false);
            var paper=EdrathPanelStyle.Plate(conversationFrame,"FieldPaper",303,5,609,394,EdrathUiTheme.Hex(0x172222));
            EdrathPageTexture.Attach(paper,true);
            chapterCaption=PrototypeUiFactory.Label(Q(conversationFrame,"Chapter",320,9,575,31),"ChapterLabel","",16);
            chapterCaption.alignment=TextAnchor.MiddleLeft;EdrathPanelStyle.Text(chapterCaption,16,EdrathUiTheme.Brass);
            conversationHint=PrototypeUiFactory.Label(Q(conversationFrame,"Decision",320,42,575,30),"DecisionLabel","",15);
            conversationHint.alignment=TextAnchor.MiddleLeft;EdrathPanelStyle.Text(conversationHint,15,EdrathUiTheme.Muted);
            foreach(var art in conversationFrame.GetComponentsInChildren<Graphic>(true))art.raycastTarget=false;
            revealGroup=conversationFrame.gameObject.AddComponent<CanvasGroup>();revealGroup.blocksRaycasts=false;
            for(int i=0;i<optionButtons.Count;i++){
                var button=optionButtons[i];
                EdrathEngraving.Create(button.transform,"ChoiceSeal",i==0?1:i==1?4:12,5,2,27,27);
                var label=button.GetComponentInChildren<Text>();label.alignment=TextAnchor.MiddleLeft;
                label.rectTransform.offsetMin=new Vector2(41,0);
            }
            conversationFrame.gameObject.SetActive(false);
        }
        void PresentLine(VeldrathQuestNode n)
        {
            conversationFrame.gameObject.SetActive(true);
            chapterArt.Kind=n.chain+1;chapterArt.color=new Color(1,1,1,n.npc>=0?.22f:.95f);chapterArt.SetVerticesDirty();
            chapterCaption.text=Edrath.Core.VeldrathRegionalLocations.DungeonName(n.chain).ToUpperInvariant();
            bool decided=Session.VeldrathFact("choice."+n.id);
            conversationHint.text=EarlierReport(n)?"Archivo recuperado":decided?"Decisión guardada en el diario":
                n.choices.Length>0?"Elegí una acción · La decisión es definitiva":WorkPending(n)?"Investigación de campo":n.npc>=0?"Testimonio":"Hallazgo";
            if(n.npc<0&&!EarlierReport(n))speakerBio.text=n.speaker+"\n\n"+(n.choices.Length>0?"Tu elección quedará en el diario.":"Podés consultar este hallazgo en el diario.");
            if(revealedNode==n.id)return;
            revealedNode=n.id;revealStart=Time.unscaledTime;
            ink=body.GetComponent<EdrathPanelGlyphs>();TickLine();
        }
        void TickLine()
        {
            if(!conversationFrame)return;
            if(!QuestContextOpen||journalMode||currentNode==null){
                if(revealedNode!=null){revealedNode=null;ink?.RevealCharacters(99999);}
                conversationFrame.gameObject.SetActive(false);return;
            }
            if(revealedNode==null)return;
            float t=EdrathUiTheme.ReducedMotion?2:Time.unscaledTime-revealStart;
            revealGroup.alpha=Mathf.Clamp01(t*6);
            ink?.RevealCharacters(t>=.94f||scroll.verticalNormalizedPosition<.99f?99999:Mathf.CeilToInt(24+Mathf.Max(160,body.text.Length)*t/.94f));
        }

        // Silent impressions stay distinct from performed lines and never issue an order.
        readonly Dictionary<string,string> impressions=new Dictionary<string,string>{
            {"d0.cleared2","Cuando se levante, no confundas sus raíces con las tuyas."},
            {"d1.cleared2","Si alguna de ellas usa mi voz, no le respondas."},
            {"d2.cleared2","Respira ahora. Él va a decidir cuándo vuelves a hacerlo."},
            {"d3.cleared2","Cuando baje la cabeza, no te arrodilles."},
            {"d0.secret","Eso no lo dejaron para ti. Ya es tarde para cerrarlo."},
            {"g.hideoutRemains","Contaste los cuerpos. Vuelve a contar las sombras."},
            {"d2.secret","Escucha. Hasta los muertos saben guardar un secreto."},
            {"s.alternative","¿Quién te enseñó a buscar otra salida?"}
        };
        GameObject brand;
        Material brandInk;
        void BindImpressions()
        {
            foreach(var pair in impressions){
                murmurs.Add(pair.Key,pair.Value);
                if(Session.VeldrathFact(pair.Key))heard.Add(pair.Key);
            }
            var box=innerCard.GetComponent<RectTransform>();
            for(int i=0;i<2;i++){
                var mark=EdrathEngraving.Create(box,"Seal",12,i==0?4:542,18,38,38,false);
                mark.color=new Color(.8f,.5f,1,.82f);
            }
            innerWords.rectTransform.parent.GetComponent<RectTransform>().offsetMin=new Vector2(48,3);
            innerWords.rectTransform.parent.GetComponent<RectTransform>().offsetMax=new Vector2(-48,0);
        }
        void ShowBrand(bool show)
        {
            if(!show||EdrathUiTheme.ReducedMotion){if(brand)brand.SetActive(false);return;}
            if(!brand){
                brand=new GameObject("Marca · Ecos del Mandato");
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(brand,gameObject.scene);
                brandInk=new Material(Resources.Load<Shader>("ForestGates"));ownedMaterials.Add(brandInk);
                var mesh=new Mesh{name="Anillos del Mandato"};var p=new List<Vector3>();var tris=new List<int>();
                for(int ring=0;ring<2;ring++)for(int i=0;i<84;i++){
                    if((i+ring*6)%21<4)continue;
                    int b=p.Count;
                    for(int k=0;k<4;k++){
                        float angle=(i+(k>=2?1:0))*Mathf.PI/42;
                        float r=.54f+ring*.15f+(k%2==1?(i%7==0?.091f:.024f):0);
                        p.Add(new Vector3(Mathf.Cos(angle)*r,0,Mathf.Sin(angle)*r));
                    }
                    tris.AddRange(new[]{b,b+2,b+1,b+1,b+2,b+3});
                }
                mesh.SetVertices(p);mesh.SetTriangles(tris,0);
                var colors=new Color[p.Count];for(int i=0;i<colors.Length;i++)colors[i]=new Color(.34f,.062f,.64f,1.32f);
                mesh.colors=colors;mesh.RecalculateBounds();brand.AddComponent<CanonicalGeometryLifetime>().Track(mesh);
                brand.AddComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=brand.AddComponent<MeshRenderer>();renderer.sharedMaterial=brandInk;
                renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            brand.SetActive(true);
            brand.transform.position=Canonical.Host.Actor.transform.position+Vector3.up*.12f;
            brand.transform.rotation=Quaternion.Euler(0,elapsed*18,0);
            brand.transform.localScale=Vector3.one*(.76f+.24f*innerCard.alpha);
            brandInk.SetFloat("_Clock",Time.time);
        }
    }
}
