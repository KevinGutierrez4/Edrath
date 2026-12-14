using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Edrath.UI
{
    public sealed partial class CharacterCreatorView
    {
        RectTransform identityPanel, identityHeading, identityName, identityPageTitle, identityPageHelp;
        TextMeshProUGUI identityNameText,identityPageText,identityHelpText,identityInputGuide;
        int identityWidth,identityHeight,identityPage;Vector2 identityCanvasSize;
        bool identityBuilt;
        static readonly string[] PageTitles={"Rostro","Cabello","Conjunto","Vista","Tintes","Identidad"};
        static readonly string[] PageHelp={"Perfiles completos de piel y cabello.","Elige los rasgos y el cabello de tu perfil.",Edrath.Character.CompleteOutfitLibrary.BaseIds.Length+" atuendos y "+Edrath.Character.CompleteOutfitLibrary.Profiles.Length+" perfiles completos.","Examina tu conjunto en movimiento.","Paletas completas, sin prendas superpuestas.","Nombre, marca y timbre de voz."};
        void BuildPersonality(RectTransform panel)
        {
            identityPanel=panel;panel.gameObject.AddComponent<MenuScreenReveal>();
            EdrathAmbientStage.Create(transform);
            EdrathUiTheme.Frame(panel,EdrathUiTheme.Hex(0x101014,.80f),EdrathUiTheme.Hex(0xB69B63,.32f));
            panel.Find("Title").gameObject.SetActive(false);
            identityHeading=EdrathUiTheme.Fill(panel,"CreatorIdentityHeading");
            EdrathUiTheme.Text(identityHeading,"Title","EL ERRANTE",44,EdrathUiTheme.Ivory,true).characterSpacing=3;
            identityInputGuide=EdrathUiTheme.Text(EdrathUiTheme.Rect(identityHeading,"DeviceGuide",new Vector2(.48f,0),Vector2.one,Vector2.zero,Vector2.zero),"Hint",EdrathMenuInputHints.Current,15,EdrathUiTheme.Muted);
            identityName=EdrathUiTheme.Fill(panel,"TravelerNameplate");identityNameText=EdrathUiTheme.Text(identityName,"Name",Draft.Name,32,EdrathUiTheme.Ivory,true);identityNameText.alignment=TextAlignmentOptions.Center;identityNameText.richText=false;
            identityPageTitle=EdrathUiTheme.Fill(panel,"AppearanceSectionTitle");identityPageText=EdrathUiTheme.Text(identityPageTitle,"Title",PageTitles[0],32,EdrathUiTheme.Ivory,true);
            identityPageHelp=EdrathUiTheme.Fill(panel,"AppearanceSectionHelp");identityHelpText=EdrathUiTheme.Text(identityPageHelp,"Text",PageHelp[0],18,EdrathUiTheme.Muted);
            var engraving=EdrathUiTheme.Fill(previewHolder,"TravelersEngraving");engraving.SetAsFirstSibling();engraving.gameObject.AddComponent<CreatorEngraving>().raycastTarget=false;
            var light=EdrathUiTheme.Fill(previewHolder,"TravelerAttentionLight");light.SetAsFirstSibling();light.gameObject.AddComponent<CreatorAttentionGraphic>().raycastTarget=false;
            foreach(Transform tab in panel.Find("AppearanceCategories"))
            {
                var button=tab.GetComponentInChildren<UnityEngine.UI.Button>();var face=button.GetComponentInChildren<EdrathFrame>();face.RuleOnly=true;
                foreach(var text in button.GetComponentsInChildren<UnityEngine.UI.Text>())text.enabled=false;
                int index=tab.GetSiblingIndex();EdrathUiTheme.Text(button.transform,"CategoryTitle",(index+1).ToString("00")+"   "+AppearanceTabs[index],22,EdrathUiTheme.Ivory);
            }
            NameInput.onValueChanged.AddListener(value=>identityNameText.text=value);
            NameInput.textComponent.fontSize=24;NameInput.textComponent.supportRichText=false;
            status.fontSize=17;previewNote.fontSize=16;
            foreach(var text in panel.GetComponentsInChildren<Text>(true))if(text.enabled&&text.GetComponentInParent<InputField>()==null)EdrathPanelGlyphs.Attach(text);
            identityBuilt=true;LayoutPersonality(true);RefreshPagePersonality(2);
        }
        void RefreshPagePersonality(int page)
        {
            identityPage=page;if(!identityBuilt)return;
            identityPageText.text=PageTitles[page];identityHelpText.text=PageHelp[page];
            var tabs=identityPanel.Find("AppearanceCategories");
            for(int i=0;i<tabs.childCount;i++)
            {
                var frame=tabs.GetChild(i).GetComponentInChildren<EdrathFrame>();frame.Fill=AppearancePages[i]==page?EdrathUiTheme.Hex(0x343039,.9f):Color.clear;frame.Edge=AppearancePages[i]==page?EdrathUiTheme.Brass:EdrathUiTheme.Hex(0xB69B63,.16f);frame.SetVerticesDirty();
            }
        }
        void LayoutPersonality(bool force=false)
        {
            if(identityInputGuide!=null)identityInputGuide.text=EdrathMenuInputHints.Current;
            if(!identityBuilt)return;bool screenChanged=force||identityWidth!=Screen.width||identityHeight!=Screen.height;if(!screenChanged&&(identityCanvasSize-identityPanel.rect.size).sqrMagnitude<.01f)return;
            identityWidth=Screen.width;identityHeight=Screen.height;bool tall=identityWidth<identityHeight;
            var scaler=GetComponent<UnityEngine.UI.CanvasScaler>();if(screenChanged)scaler.referenceResolution=tall?new Vector2(1000,1740):new Vector2(1600,1000);scaler.screenMatchMode=UnityEngine.UI.CanvasScaler.ScreenMatchMode.Expand;
            identityPanel.anchorMin=Vector2.zero;identityPanel.anchorMax=Vector2.one;identityPanel.offsetMin=new Vector2(20,20);identityPanel.offsetMax=new Vector2(-20,-20);Canvas.ForceUpdateCanvases();
            identityCanvasSize=identityPanel.rect.size;float sx=identityPanel.rect.width/(tall?960:1560),sy=identityPanel.rect.height/(tall?1700:940);
            void Pin(RectTransform rect,float x,float y,float w,float h){rect.anchorMin=rect.anchorMax=new Vector2(0,1);rect.offsetMin=new Vector2(x*sx,-(y+h)*sy);rect.offsetMax=new Vector2((x+w)*sx,-y*sy);}
            RectTransform Find(string name)=>identityPanel.Find(name) as RectTransform;
            var tabs=Find("AppearanceCategories");
            if(!tall)
            {
                Pin(identityHeading,42,24,950,76);Pin(Find("Name"),42,130,265,96);
                Pin(tabs,42,255,265,400);Pin(previewHolder,330,118,680,650);Pin(identityName,330,765,680,65);
                Pin(Find("PreviewMode"),340,835,280,52);Pin(Find("Rotate"),340,835,315,52);Pin(Find("VoicePreview"),665,835,340,52);
                Pin(identityPageTitle,1050,122,465,55);Pin(identityPageHelp,1050,185,465,50);Pin((RectTransform)optionHost,1050,252,465,490);
                Pin(Find(apply==null?"StartingWeapon":"PreviewWeapon"),1050,780,465,54);Pin(Find("PreviewNote"),1050,718,465,57);
                Pin(Find("Actions"),1050,848,465,62);Pin(Find("Status"),42,905,960,28);
                NameInput.textComponent.rectTransform.offsetMin=new Vector2(12,4);
                var nameCaption=Find("Name").Find("Caption") as RectTransform;nameCaption.anchorMin=new Vector2(0,.64f);nameCaption.anchorMax=Vector2.one;nameCaption.offsetMin=nameCaption.offsetMax=Vector2.zero;
                var input=NameInput.GetComponent<RectTransform>();input.anchorMin=Vector2.zero;input.anchorMax=new Vector2(1,.62f);input.offsetMin=input.offsetMax=Vector2.zero;
            }
            else
            {
                Pin(identityHeading,30,18,900,70);Pin(Find("Name"),30,101,900,56);
                Pin(previewHolder,120,165,720,625);Pin(identityName,120,793,720,54);
                Pin(Find("PreviewMode"),30,856,350,52);Pin(Find("Rotate"),30,856,430,52);Pin(Find("VoicePreview"),475,856,455,52);
                Pin(tabs,30,935,900,55);Pin(identityPageTitle,30,1014,900,46);Pin(identityPageHelp,30,1066,900,35);
                Pin((RectTransform)optionHost,30,1110,900,400);Pin(Find(apply==null?"StartingWeapon":"PreviewWeapon"),30,1520,440,52);
                Pin(Find("PreviewNote"),490,1520,440,52);Pin(Find("Actions"),30,1592,900,65);Pin(Find("Status"),30,1668,900,28);
                var nameCaption=Find("Name").Find("Caption") as RectTransform;nameCaption.anchorMin=Vector2.zero;nameCaption.anchorMax=new Vector2(.18f,1);nameCaption.offsetMin=nameCaption.offsetMax=Vector2.zero;
                var input=NameInput.GetComponent<RectTransform>();input.anchorMin=new Vector2(.20f,0);input.anchorMax=Vector2.one;input.offsetMin=input.offsetMax=Vector2.zero;
            }
            for(int i=0;i<tabs.childCount;i++)
            {
                var rect=tabs.GetChild(i) as RectTransform;
                rect.anchorMin=tall?new Vector2(i/(float)tabs.childCount,0):new Vector2(0,1-(i+1)/(float)tabs.childCount);rect.anchorMax=tall?new Vector2((i+1)/(float)tabs.childCount,1):new Vector2(1,1-i/(float)tabs.childCount);rect.offsetMin=new Vector2(8,4);rect.offsetMax=new Vector2(-8,-4);
                var text=rect.GetComponentInChildren<TextMeshProUGUI>();text.fontSize=tall?18:22;text.alignment=tall?TextAlignmentOptions.Center:TextAlignmentOptions.Left;
            }
            var backdrop=transform.Find("IdentityBackdrop");if(backdrop!=null)backdrop.gameObject.SetActive(false);
        }
    }
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CreatorEngraving : UnityEngine.UI.MaskableGraphic
    {
        protected override void OnPopulateMesh(UnityEngine.UI.VertexHelper vh)
        {
            vh.Clear();
            var r=rectTransform.rect;
            Vector2 c=r.center+Vector2.down*r.height*.059f;
            float rx=r.width*.303f, ry=r.height*.388f;
            Vector2 Point(float a,float offset=0)=>c+new Vector2((rx+offset)*Mathf.Sin(a),(ry+offset)*Mathf.Cos(a));
            Color Tone(int hex,float alpha=1)=>EdrathUiTheme.Hex((uint)hex,alpha);
            void Line(Vector2 a,Vector2 b,float w,Color col)=>EdrathFrame.Line(vh,a,b,w,col);
            void Facet(Vector2 a,Vector2 b,Vector2 d,Color ca,Color cb,Color cd)
            {
                int k=vh.currentVertCount;
                vh.AddVert(a,ca,Vector2.zero);vh.AddVert(b,cb,Vector2.zero);vh.AddVert(d,cd,Vector2.zero);
                vh.AddTriangle(k,k+1,k+2);
            }
            const int steps=124;
            for(int i=0;i<steps;i++)
            {
                float a=i*Mathf.PI*2/steps,b=(i+1)*Mathf.PI*2/steps;
                var edge=Tone(0x081A20,.95f);
                Facet(c,Point(a),Point(b),Tone(0x78A99F,.44f),edge,edge);
                Line(Point(a,3),Point(b,3),21,Tone(0x100F10));
                Line(Point(a,3),Point(b,3),13,Tone(0x514333));
                Line(Point(a,-3),Point(b,-3),2,Tone(0xB19365));
                Line(Point(a,-10),Point(b,-10),1.5f,Tone(0x7CC9BD,.49f));
                if(i%3==0)Line(Point(a,2),Point(a,7),2,Tone(0xBDA77C));
            }
            foreach(int side in new[]{-1,1})
            {
                for(int strand=0;strand<3;strand++)
                {
                    Vector2 Tip(float t)=>Point(side*t,11+strand*5+Mathf.Sin(11*t+strand*2)*8);
                    for(int j=0;j<80;j++)
                    {
                        float a=.06f+j*.038f;
                        Vector2 p=Tip(a),q=Tip(a+.038f);
                        Line(p,q,10,Tone(0x181A16));Line(p,q,6,Tone(0x67503A));
                        Line(p+Vector2.up*2,q+Vector2.up*2,1.5f,Tone(0xBC9763));
                        if(j%6==strand*2&&strand==2)
                        {
                            Vector2 tip=p+new Vector2(side*(17+6*Mathf.Cos(9*a)),16);
                            Vector2 mid=(p+tip)*.5f;
                            Facet(p,mid+Vector2.up*8,tip,Tone(0x253E37),Tone(0xA7B781),Tone(0x849867));
                            Facet(p,mid-Vector2.up*6,tip,Tone(0x243D35),Tone(0x486451),Tone(0x849867));
                        }
                    }
                }
                for(int j=0;j<4;j++)
                {
                    float a=side*(.50f+j*.115f);
                    Line(Point(a,-26),Point(a+.14f*side,-70),j==1?6:2,Tone(0xC8FFF3,.11f));
                }
            }
            Vector2 jewel=Point(0,4);
            foreach(int side in new[]{-1,1})
            {
                var end=jewel+Vector2.right*side*14;
                Facet(jewel+Vector2.up*24,end,jewel+Vector2.down*24,Tone(0xECDEC1),Tone(0x94653E),Tone(0xEED491));
                Facet(jewel+Vector2.up*18,jewel+Vector2.right*side*9,jewel+Vector2.down*18,Tone(0xC5FFED),Tone(side>0?0x176466:0x63CBBA),Tone(0x143836));
            }
        }
    }
}

