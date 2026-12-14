using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using Edrath.SceneFlow;
using Edrath.InputSystem;
using Edrath.UI;
using Edrath.Enemies;

namespace Edrath.Veldrath
{
    public sealed partial class VeldrathQuestWorld
    {
        Canvas deathCanvas;
        CanvasGroup veil;
        TMPro.TMP_Text response, confirm;
        float deathTime, cue;
        bool returning;
        DeathSealGraphic seal;
        TMPro.TMP_Text epitaph;
        AudioSource knell;

        void PresentDeath(float t)
        {
            veil.alpha=Mathf.SmoothStep(0,1,t/1.12f);
            seal.At(t);
            float appear=Mathf.SmoothStep(0,1,(t-.68f)/.57f);
            float settle=Mathf.SmoothStep(0,1,(t-.78f)/.95f);
            epitaph.alpha=appear;
            epitaph.characterSpacing=12+10*(1-settle);
            epitaph.rectTransform.localScale=Vector3.one*Mathf.Lerp(1.14f,1,settle);
            epitaph.rectTransform.anchoredPosition=Vector2.up*12*(1-settle);
            confirm.alpha=Mathf.SmoothStep(0,1,(t-1.65f)/.48f);
        }
        int sequence;
        bool checkpoint, failed;

        static AudioClip OathClip(string id)
        {
#if UNITY_EDITOR
            return UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Game/Editor/Juramento/"+id+".wav");
#else
            return null;
#endif
        }
        bool CanReturn()
        {
            var saved=Canonical.Host.Saves.Load();
            return saved.Success&&Bootstrap.IsWorldSnapshot(saved.Data)&&saved.Data.difficulty==Bootstrap.Instance.Difficulty;
        }
        void BeginDeath()
        {
            returning=false;innerVoice.Stop();innerCard.alpha=0;ShowBrand(false);
            awaiting=null;speaking=false;duelTime=0;retorted=false;
            if(boundPanel.IsOpen)boundPanel.Close();
            checkpoint=CanReturn();
            failed=false;
            if(deathCanvas==null){
                deathCanvas=PrototypeUiFactory.Overlay("Juramento de muerte",24000);
                var root=deathCanvas.transform;
                veil=deathCanvas.gameObject.AddComponent<CanvasGroup>();
                seal=PrototypeUiFactory.Rect("Sello del juramento",root,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero)
                    .gameObject.AddComponent<DeathSealGraphic>();
                seal.raycastTarget=true;
                knell=seal.gameObject.AddComponent<AudioSource>();
                knell.playOnAwake=false;knell.spatialBlend=0;knell.volume=.69f;
                knell.clip=Resources.Load<AudioClip>("EdrathDeathKnell");
                EdrathAudioChannel.Register(knell);
                TMPro.TMP_Text Line(string id,float y,float height,int size,Color color,bool title=false){
                    var box=PrototypeUiFactory.Rect(id,root,new Vector2(.08f,y),new Vector2(.92f,y),
                        new Vector2(0,-height/2),new Vector2(0,height/2));
                    var label=EdrathUiTheme.Text(box,id,id,size,color,title);
                    label.alignment=TMPro.TextAlignmentOptions.Center;
                    return label;
                }
                epitaph=Line("MORISTE",.62f,120,82,new Color32(240,79,79,255),true);
                epitaph.enableVertexGradient=true;
                var top=new Color32(255,170,127,255);var bottom=new Color32(165,16,36,255);
                epitaph.color=Color.white;
                epitaph.colorGradient=new TMPro.VertexGradient(top,top,bottom,bottom);
                response=Line("Eco",.38f,116,23,Color.white);
                confirm=Line("Retorno",.15f,76,21,new Color32(238,216,177,255));
            }
            deathCanvas.gameObject.SetActive(true);
            PresentDeath(0);
            if(knell.clip!=null)knell.Play();
            deathTime=0;cue=1.85f;sequence=Bootstrap.Instance.FirstDeathHeard?2:0;
            response.text="";confirm.text="";
        }
        bool SpeakOnReturn()
        {
            var boot=Bootstrap.Instance;
            if(boot==null||!boundVitals.Alive)return false;
            if(boot.PendingResurrection&&!boot.Scenes.IsLoading){
                boot.PendingResurrection=false;returning=true;sequence=0;cue=.55f;elapsed=0;
                speaking=false;innerCard.alpha=0;innerVoice.Stop();
            }
            if(!returning)return false;
            if(Time.timeScale<=0||boundPanel.IsOpen||conversation.IsSpeaking||forestMix.Arriving){
                if(innerVoice.isPlaying)innerVoice.Pause();
                innerCard.alpha=0;return true;
            }
            if(innerCard.alpha==0&&sequence>0)innerVoice.UnPause();
            elapsed+=Time.unscaledDeltaTime;
            if(elapsed<cue){if(sequence>0)innerCard.alpha=1;return true;}
            if(sequence==2){
                returning=false;innerCard.alpha=0;nextVoice=Time.time+5;
                innerWords.color=new Color32(235,210,255,255);return false;
            }
            bool hero=sequence++==0;
            boot.FirstDeathHeard=true;
            innerHeading.text=hero?"E R R A N T E":"E L   M A N D A T O";
            innerWords.color=hero?new Color32(242,227,199,255):new Color32(214,167,255,255);
            innerWords.text=hero?"¿Qué…? ¿Qué pasó? ¡Yo… yo debería estar muerto!":
                "¿Morir? Aún no. Hasta que completes la última mazmorra, ni la muerte podrá librarte de mí.";
            innerVoice.clip=OathClip(hero?"heroDeath":"oath");
            if(innerVoice.clip!=null)innerVoice.Play();
            innerCard.alpha=1;cue=elapsed+(innerVoice.clip!=null?innerVoice.clip.length:hero?4:8)+.45f;
            return true;
        }
        void EndDeath()
        {
            knell.Stop();innerVoice.Stop();deathCanvas.gameObject.SetActive(false);nextVoice=Time.time+4;
        }
        bool TickDeath()
        {
            var boot=Bootstrap.Instance;
            if(boot==null||!Canonical.Host.IsCampaign)return false;
            if(boundVitals.Alive){
                if(deathCanvas!=null&&deathCanvas.gameObject.activeSelf)EndDeath();
                return false;
            }
            if(deathCanvas==null||!deathCanvas.gameObject.activeSelf)BeginDeath();
            deathTime+=Mathf.Min(Time.unscaledDeltaTime,.12f);
            PresentDeath(deathTime);
            if(boot.Scenes.IsLoading||deathTime<1.65f)return true;
            EdrathDeviceUsage.Poll();
            string key=EdrathDeviceUsage.IsGamepad?(EdrathDeviceUsage.Sony?"X":EdrathDeviceUsage.PadButton("<Gamepad>/buttonSouth")):"Enter";
            confirm.text=(failed?"No se pudo cargar. ":"")+"[ "+key+" ]  "+(checkpoint?"Volver al último guardado":"Sin descanso disponible · Volver al menú");
            if(Keyboard.current?.numpadEnterKey.wasPressedThisFrame==true||Keyboard.current?.enterKey.wasPressedThisFrame==true||Gamepad.current?.buttonSouth.wasPressedThisFrame==true){
                if(boundPanel.IsOpen)boundPanel.Close();
                if(checkpoint){
                    if(Time.timeScale<=0)Canonical.Host.Arena.Binding.OrbitControl.ResumeWorld();
                    if(Canonical.World.LoadSaved()){
                        boot.PendingResurrection=!boot.FirstDeathHeard;
                        innerVoice.Stop();
                        if(boundVitals.Alive)EndDeath();
                    }else{checkpoint=!failed&&CanReturn();failed=true;}
                }else if(boot.Scenes.TryLoadMenu())innerVoice.Stop();
            }
            return true;
        }

        static readonly string[] jeers={"mock0","mock4","mock1","mock5","mock2","mock7","mock3","fight1","mock6","fight0"};
        float duelTime;
        bool retorted,trick;
        void TickDuel(bool fighting)
        {
            if(!fighting){duelTime=0;retorted=false;return;}
            if(retorted||!boundVitals.Alive||Time.timeScale<=0||boundPanel.IsOpen||QuestContextOpen||
                forestMix.Arriving||conversation.IsSpeaking||Canonical.GetComponent<VeldrathOverture>()?.Showing==true)return;
            duelTime+=Time.deltaTime;
            if(duelTime<28||speaking||awaiting!=null||Time.time<nextAside||Time.time<nextVoice)return;
            var boot=Bootstrap.Instance;
            if(boot==null)return;
            awaiting=boundVitals.Health.Fraction<.4f?"fight"+(2+warnings++%2):jeers[boot.MandateRetorts++%jeers.Length];
            quietSince=Time.time;expires=Time.time+4;nextAside=Time.time+55;retorted=true;
        }
        void TickTrick()
        {
            if(!trick)return;
            if(elapsed<3){innerHeading.text="EL MANDATO   ·   Agotamiento en "+Mathf.CeilToInt(3-elapsed)+" s";return;}
            trick=false;
            var status=boundVitals.CombatDebuffs as CombatStatusReceiver;
            bool applied=boundVitals.Health.Fraction>.4f&&status!=null&&!status.HasDebuff(CombatDebuffKind.Exhaustion)&&
                status.ApplyDebuff(CombatDebuffKind.Exhaustion,5,.18f,null,boundVitals.Team==1?2:1);
            innerHeading.text=applied?"EL MANDATO   ·   Coste de resistencia +18 % durante 5 s":"E L   M A N D A T O";
        }
    }
}
