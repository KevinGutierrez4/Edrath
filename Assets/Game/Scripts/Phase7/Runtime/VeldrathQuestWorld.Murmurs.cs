using System.Collections.Generic;
using Edrath.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Edrath.Veldrath
{
    public sealed partial class VeldrathQuestWorld
    {
        readonly Dictionary<string,string> murmurs=new Dictionary<string,string>();
        readonly HashSet<string> decisions=new HashSet<string>();
        readonly HashSet<string> heard=new HashSet<string>();
        AudioSource innerVoice;
        CanvasGroup innerCard;
        Text innerWords,innerHeading;
        VeldrathSoundscape forestMix;
        Edrath.Audio.NpcConversationAudio conversation;
        string awaiting;
        float quietSince,expires,nextVoice,elapsed;
        bool speaking;
        public bool MandateSpeaking=>speaking && innerCard!=null && innerCard.alpha>0;
        public string LastMurmur{get;private set;}

        void BindMurmurs()
        {
            foreach(var node in Catalogue.nodes)
                foreach(var choice in node.choices)decisions.Add(choice.eventId);
            var lines=Resources.Load<TextAsset>("MandatoInterior/Lines");
            foreach(var row in lines.text.TrimStart('\uFEFF').Split('\n')){
                int sep=row.IndexOf('|');
                if(sep<1)continue;
                string key=row.Substring(0,sep);
                murmurs.Add(key,row.Substring(sep+1).Trim());
                if(Session.VeldrathFact(key))heard.Add(key);
            }
            forestMix=Canonical.GetComponent<VeldrathSoundscape>();
            conversation=Edrath.Audio.NpcConversationAudio.For(Canonical.Host.gameObject);
            var box=PrototypeUiFactory.Rect("Voz de la marca",questCanvas.transform,new Vector2(.5f,.235f),new Vector2(.5f,.235f),new Vector2(-292,-39),new Vector2(292,39));
            innerCard=box.gameObject.AddComponent<CanvasGroup>();
            innerCard.blocksRaycasts=false;innerCard.interactable=false;innerCard.alpha=0;
            box.gameObject.AddComponent<Image>().color=new Color32(14,8,24,202);
            innerHeading=PrototypeUiFactory.Label(PrototypeUiFactory.Rect("Firma",box,new Vector2(0,.65f),Vector2.one,Vector2.zero,Vector2.zero),"Autor","E L   M A N D A T O",14);
            innerHeading.color=new Color32(198,146,248,255);
            innerWords=PrototypeUiFactory.Label(PrototypeUiFactory.Rect("Verso",box,Vector2.zero,new Vector2(1,.7f),new Vector2(12,3),new Vector2(-12,0)),"Voz","",20);
            innerWords.color=new Color32(235,210,255,255);
            innerWords.alignment=innerHeading.alignment=TextAnchor.MiddleCenter;
            innerVoice=box.gameObject.AddComponent<AudioSource>();
            innerVoice.playOnAwake=false;innerVoice.spatialBlend=0;innerVoice.volume=.46f;
            EdrathAudioChannel.Register(innerVoice,true);BindImpressions();
        }
        void NoticeMurmurs()
        {
            foreach(var pair in murmurs){
                if(heard.Contains(pair.Key)||!Session.VeldrathFact(pair.Key))continue;
                heard.Add(pair.Key);
                // Keep a pending response to a decision ahead of incidental clues.
                if(awaiting!=null && Time.time<=expires && decisions.Contains(awaiting) &&
                    !decisions.Contains(pair.Key) && Session.VeldrathFact(awaiting))continue;
                awaiting=pair.Key;quietSince=Time.time;expires=Time.time+26;
            }
        }
        static readonly Dictionary<string,string> asides=new Dictionary<string,string>{
            {"mock0","¿Te espero aquí o vuelvo mañana?"},
            {"mock1","Empiezo a encariñarme con tu rival."},
            {"mock2","¿Cuántas veces vas a caer en la misma trampa?"},
            {"mock3","Ya me sé sus pasos. ¿Y tú?"},
            {"mock4","Me aburro. Veamos qué haces con menos aliento."},
            {"mock5","Te presto la vida. El aliento, me lo quedo."},
            {"mock6","Tanto esfuerzo… y apenas hemos empezado."},
            {"mock7","Date prisa. Voy a cobrarme un poco de tu fuerza."},
            {"fight0","Otra vez en el suelo, ¿eso buscas?"},
            {"fight1","¿Ese era tu plan? ¿Sangrar?"},
            {"fight2","Retrocede. Aún necesito ese cuerpo."},
            {"fight3","Respira. Mira cómo prepara el golpe."},
            {"help0","Mira bajo el musgo. La piedra se ha movido."},
            {"help1","Fíjate en la seda. La mentira no pesa."},
            {"help2","Escucha. El aire te señala el camino."}
        };
        static readonly string[] hintSites={"r.trail","g.silk","p.duct"};
        float nextAside,hintAt,nearSince;
        int warnings;
        string nearbyHint;
        void OfferHint()
        {
            if(Time.time<hintAt)return;
            hintAt=Time.time+.45f;
            string hint=null;
            foreach(var n in sceneNodes){
                int i=System.Array.IndexOf(hintSites,n.id);
                if(i<0||heard.Contains("help"+i)||Session.VeldrathFact(n.eventId)||!NodeAvailable(n))continue;
                var delta=positions[n.id]-Canonical.Host.Arena.Player.transform.position;
                if(Mathf.Abs(delta.y)<3 && delta.sqrMagnitude<144 && delta.sqrMagnitude>6){hint="help"+i;break;}
            }
            if(hint!=nearbyHint){nearbyHint=hint;nearSince=Time.time;}
            if(hint==null||Time.time-nearSince<6)return;
            awaiting=hint;quietSince=Time.time;expires=Time.time+4;
        }

        void UpdateMurmurs()
        {
            if(!Ready||innerVoice==null||SpeakOnReturn())return;
            bool fighting=Canonical.Host.Arena.State==Edrath.Enemies.ArenaState.Fighting;
            TickDuel(fighting);
            if(awaiting==null&&!speaking&&boundVitals.Alive&&!fighting&&Time.timeScale>0&&
                !QuestContextOpen&&!boundPanel.IsOpen&&!FieldWorkBusy&&!forestMix.Arriving&&Time.time>=nextVoice&&Time.time>=nextAside)
                OfferHint();
            else nearbyHint=null;
            if(awaiting==null&&!speaking)return;
            string activeKey=speaking?LastMurmur:awaiting;
            bool aside=activeKey!=null&&asides.ContainsKey(activeKey);
            bool retort=aside&&!activeKey.StartsWith("help",System.StringComparison.Ordinal);
            if(retort&&!fighting){
                if(speaking){innerVoice.Stop();speaking=false;innerCard.alpha=0;}
                else awaiting=null;
                trick=false;return;
            }
            if(!speaking&&aside&&!retort){
                // A hint may have become obsolete while the player was reading.
                int index=activeKey[activeKey.Length-1]-'0';
                var site=sceneNodes.Find(n=>n.id==hintSites[index]);
                if(site==null||Session.VeldrathFact(site.eventId)||!NodeAvailable(site)||
                    (positions[site.id]-Canonical.Host.Arena.Player.transform.position).sqrMagnitude>144)
                {awaiting=null;return;}
            }
            if(!boundVitals.Alive||(!speaking&&Time.time>expires)||
                !speaking&&awaiting!=null&&!aside&&!Session.VeldrathFact(awaiting)){
                awaiting=null;innerVoice.Stop();speaking=false;innerCard.alpha=0;return;
            }
            var entrance=Canonical.GetComponent<VeldrathOverture>();
            bool hold=Time.timeScale<=0||boundPanel.IsOpen||QuestContextOpen||FieldWorkBusy||
                conversation.IsSpeaking||forestMix.VoiceDucked||forestMix.Arriving||
                (fighting&&!retort)||
                (entrance!=null&&entrance.Showing)||Canonical.Host.Mandate.Session.PendingOrder!=null;
            if(hold){
                quietSince=Time.time;
                if(awaiting!=null && (QuestContextOpen||boundPanel.IsOpen))expires=Time.time+26;
                if(speaking){if(innerVoice.isPlaying)innerVoice.Pause();innerCard.alpha=0;}
                return;
            }
            if(Time.time-quietSince<.45f)return;
            if(!speaking){
                if(Time.time<nextVoice)return;
                LastMurmur=awaiting;awaiting=null;
                if(aside){heard.Add(LastMurmur);nextAside=Mathf.Max(nextAside,Time.time+20);}
                innerWords.text=aside?asides[LastMurmur]:murmurs[LastMurmur];
                trick=LastMurmur=="mock4"||LastMurmur=="mock5"||LastMurmur=="mock7";
                bool silent=impressions.ContainsKey(LastMurmur);
                innerHeading.text=silent?"E C O   D E   L A   M A R C A":"E L   M A N D A T O";
                innerVoice.clip=silent||aside?null:Resources.Load<AudioClip>("MandatoInterior/"+LastMurmur);
#if UNITY_EDITOR
                if(aside)innerVoice.clip=LastMurmur.StartsWith("mock",System.StringComparison.Ordinal)?OathClip(LastMurmur):UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Game/Editor/MandatoContacto/"+LastMurmur+".wav");
#endif
                if(innerVoice.clip!=null)innerVoice.Play();
                speaking=true;elapsed=0;
            }
            else if(innerCard.alpha==0&&innerVoice.clip!=null)innerVoice.UnPause();
            elapsed+=Time.deltaTime;TickTrick();
            float duration=Mathf.Max(retort?5:3.6f,innerVoice.clip!=null?innerVoice.clip.length+.28f:4);
            innerCard.alpha=Mathf.Clamp01(Mathf.Min(elapsed/.22f,(duration-elapsed)/.35f));
            if(elapsed>=duration){speaking=false;nextVoice=Time.time+5;innerVoice.Stop();}
        }
    }
}
