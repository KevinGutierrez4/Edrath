using UnityEngine;

using Edrath.InputSystem;
using Edrath.Weapons;
using Edrath.UI;

namespace Edrath.Enemies
{
    // Explicit opt-in. Never rotates the rig or moves a combatant.
    public sealed class EncounterFocus : MonoBehaviour
    {
        public ArenaDirector Arena;
        GameplayInputReader reader;
        EnemyActor target;
        RectTransform marker;
        bool latched;
        void Release()
        {
            if(reader!=null)reader.FocusTarget=null;
            target=null;
            if(marker!=null)marker.gameObject.SetActive(false);
        }
        void OnDisable()=>Release();
        bool Visible(EnemyActor actor,Camera eye,out Vector3 uv)
        {
            uv=default;
            if(actor==null||!actor.isActiveAndEnabled||!actor.Vitals.Alive||!actor.EncounterActive)return false;
            var player=Arena.Player;
            Vector3 from=player.transform.position+Vector3.up;
            if((actor.Muzzle-from).sqrMagnitude>18*18)return false;
            uv=eye.WorldToViewportPoint(actor.Muzzle);
            return uv.z>0&&uv.x>.01f&&uv.x<.99f&&uv.y>.01f&&uv.y<.99f
                &&WeaponCollisionQueries.ClearOfSolids(from,actor.Muzzle,player.gameObject,player.Settings.GroundLayers)
                &&WeaponCollisionQueries.ClearOfSolids(eye.transform.position,actor.Muzzle,player.gameObject,player.Settings.GroundLayers);
        }
        void Update()
        {
            if(Arena==null||Arena.Player==null||Arena.Player.InputSuspended||Time.timeScale<=0||!Arena.PlayerVitals.Alive||
                !(Arena.Player.InputSource is GameplayInputReader current)||current.GameplayBlocked){Release();return;}
            if(reader!=current){Release();reader=current;}
            
            
            bool toggle=reader.FocusPressed;
            if(!toggle&&target==null){if(marker!=null&&marker.gameObject.activeSelf)Release();return;}
            var eye=Arena.Binding.CameraRig.Output;
            if(eye==null||target!=null&&toggle){Release();return;}
            Vector3 pivot=default;
            if(target!=null&&!Visible(target,eye,out pivot)){Release();return;}
            float x=reader.FocusStick;
            if(Mathf.Abs(x)<.28f)latched=false;
            float step=reader.FocusWheel;
            if(!latched&&Mathf.Abs(x)>.72f){step=x;latched=true;}
            if(toggle||step!=0)
            {
                float best=float.MaxValue;
                EnemyActor next=null;
                foreach(var actor in Arena.Actors)
                {
                    if(actor==target||!Visible(actor,eye,out var uv))continue;
                    float dx=(uv.x-pivot.x)*Mathf.Sign(step);
                    float cost=toggle?Mathf.Abs(uv.x-.5f)+Mathf.Abs(uv.y-.5f)*.4f+uv.z*.018f:
                        (dx>0?dx:1+dx)+Mathf.Abs(uv.y-pivot.y)*.12f;
                    if(cost<best){best=cost;next=actor;}
                }
                if(next!=null)target=next;
            }
            if(target==null)return;
            reader.FocusTarget=target.transform;
            var canvas=GetComponent<ArenaHud>().Canvas;
            if(marker==null)
            {
                marker=EdrathUiTheme.Rect(canvas.transform,"Focus",Vector2.zero,Vector2.zero,-Vector2.one*13,Vector2.one*13);
                var glyph=marker.gameObject.AddComponent<UnityEngine.UI.Image>();
                glyph.raycastTarget=false;glyph.color=new Color32(255,233,173,245);
                marker.sizeDelta=Vector2.one*9;marker.localRotation=Quaternion.Euler(0,0,45);
                var shadow=marker.gameObject.AddComponent<UnityEngine.UI.Outline>();
                shadow.effectColor=Color.black;
            }
            marker.gameObject.SetActive(true);
            marker.anchorMin=marker.anchorMax=(Vector2)eye.WorldToViewportPoint(target.Muzzle);
            marker.anchoredPosition=Vector2.zero;
        }
    }
}

