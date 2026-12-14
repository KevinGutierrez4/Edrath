using Edrath.UI;
using TMPro;
using UnityEngine;

namespace Edrath.Prologue
{
    public sealed class PrologueDialogueView:MonoBehaviour
    {
        Canvas canvas;CanvasGroup subtitle,mandate,black;TextMeshProUGUI subSpeaker,subText,mandateText;
        PrologueLine line;float elapsed,duration;bool isMandate;
        public bool SubtitlesAtTop;
        RectTransform subtitleRect;
        public Canvas Canvas=>canvas;
        public TextMeshProUGUI MandateText=>mandateText;
        public Color MandateColor=>mandateText!=null?mandateText.color:Color.clear;
        public int MandateVisibleCharacters=>mandateText!=null?mandateText.maxVisibleCharacters:0;
        public RectTransform MandatePanel {get;private set;}
        public bool HasLine=>line!=null;
        public float BlackOpacity {get=>black!=null?black.alpha:0;set{Ensure();black.alpha=Mathf.Clamp01(value);}}
        public string CurrentLine=>line?.id;
        public int CurrentLineLength=>line?.text.Length??0;
        void Ensure()
        {
            if(canvas!=null)return;
            canvas=PrototypeUiFactory.Overlay("Prólogo · Narración y Mandato",17000);
            var scaler=canvas.GetComponent<UnityEngine.UI.CanvasScaler>();scaler.referenceResolution=new Vector2(1920,1080);scaler.screenMatchMode=UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;scaler.matchWidthOrHeight=.5f;
            var full=EdrathUiTheme.Fill(canvas.transform,"Silencio del Mandato");full.gameObject.AddComponent<UnityEngine.UI.Image>().color=Color.black;black=full.gameObject.AddComponent<CanvasGroup>();black.alpha=0;black.blocksRaycasts=false;
            var lower=EdrathUiTheme.Rect(canvas.transform,"Narración",new Vector2(.12f,.045f),new Vector2(.88f,.205f),Vector2.zero,Vector2.zero);
            subtitleRect=lower;
            EdrathUiTheme.Frame(lower,EdrathUiTheme.Hex(0x080B10,.9f),EdrathUiTheme.Hex(0x998367,.5f));subtitle=lower.gameObject.AddComponent<CanvasGroup>();subtitle.alpha=0;subtitle.blocksRaycasts=false;
            subSpeaker=EdrathUiTheme.Text(EdrathUiTheme.Rect(lower,"Voz",new Vector2(.04f,.65f),new Vector2(.96f,.94f),Vector2.zero,Vector2.zero),"Nombre","",23,EdrathUiTheme.Brass);subSpeaker.characterSpacing=5;
            subText=EdrathUiTheme.Text(EdrathUiTheme.Rect(lower,"Texto",new Vector2(.04f,.08f),new Vector2(.96f,.66f),Vector2.zero,Vector2.zero),"Frase","",31,EdrathUiTheme.Ivory);subText.alignment=TextAlignmentOptions.Center;
            MandatePanel=EdrathUiTheme.Rect(canvas.transform,"Recuadro del Mandato",new Vector2(.16f,.33f),new Vector2(.84f,.67f),Vector2.zero,Vector2.zero);
            EdrathUiTheme.Frame(MandatePanel,EdrathUiTheme.Hex(0x100918,.94f),EdrathUiTheme.Hex(0x9362CE,.8f));mandate=MandatePanel.gameObject.AddComponent<CanvasGroup>();mandate.alpha=0;mandate.blocksRaycasts=false;
            var heading=EdrathUiTheme.Text(EdrathUiTheme.Rect(MandatePanel,"Título",new Vector2(.07f,.73f),new Vector2(.93f,.9f),Vector2.zero,Vector2.zero),"Voz","EL MANDATO",25,EdrathUiTheme.Hex(0xB789E8),true);heading.alignment=TextAlignmentOptions.Center;heading.characterSpacing=13;
            mandateText=EdrathUiTheme.Text(EdrathUiTheme.Rect(MandatePanel,"Palabras",new Vector2(.07f,.18f),new Vector2(.93f,.71f),Vector2.zero,Vector2.zero),"Orden","",44,EdrathUiTheme.Hex(0xD3ABFF),true);mandateText.alignment=TextAlignmentOptions.Center;mandateText.overflowMode=TextOverflowModes.Ellipsis;
            for(int i=0;i<4;i++)
            {
                var r=EdrathUiTheme.Rect(MandatePanel,"Sello "+i,new Vector2(i%2, i/2),new Vector2(i%2,i/2),new Vector2(-8,-8),new Vector2(8,8));r.localRotation=Quaternion.Euler(0,0,45);r.gameObject.AddComponent<UnityEngine.UI.Image>().color=EdrathUiTheme.Hex(0x9E73D0,.8f);
            }
        }
        public void Show(PrologueLine value,bool supernatural=false)
        {
            Ensure();line=value;isMandate=supernatural;elapsed=0;duration=Duration(value);
            subSpeaker.text=value?.speaker??"";subText.text=value?.text??"";mandateText.text=supernatural?value?.text??"":"";
            subText.maxVisibleCharacters=0;mandateText.maxVisibleCharacters=0;
        }
        public static float Duration(PrologueLine value)=>value==null?0:Mathf.Max(value.clip!=null?value.clip.length+.8f:0,1.4f+value.text.Length*.055f);
        void Update()
        {
            Ensure();if(SubtitlesAtTop&&subtitleRect!=null){subtitleRect.anchorMin=new Vector2(.12f,.80f);subtitleRect.anchorMax=new Vector2(.88f,.96f);}
            if(Time.deltaTime<=0)return;elapsed+=Time.deltaTime;
            float alpha=line!=null?Mathf.Min(Mathf.Clamp01(elapsed/.35f),Mathf.Clamp01((duration-elapsed)/.5f)):0;
            subtitle.alpha=isMandate?0:alpha;mandate.alpha=isMandate?alpha:0;
            var text=isMandate?mandateText:subText;text.maxVisibleCharacters=Mathf.FloorToInt(elapsed*(isMandate?26:45));
            if(line!=null&&elapsed>=duration){line=null;subtitle.alpha=mandate.alpha=0;}
        }
        public void Clear(){line=null;if(subtitle!=null)subtitle.alpha=mandate.alpha=0;}
        void OnDestroy(){if(canvas!=null)Destroy(canvas.gameObject);}
    }
}
