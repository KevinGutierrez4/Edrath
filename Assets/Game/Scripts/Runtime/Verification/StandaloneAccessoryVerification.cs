using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.Character;
using Edrath.UI;
using UnityEngine;

namespace Edrath.Verification
{
    public sealed partial class StandaloneVerificationRunner
    {
        [Serializable]private sealed class AccessoryShot{public string file,option,source;public int value,direction,mode;}
        [Serializable]private sealed class AccessoryGallery{public string utc;public List<AccessoryShot> entries=new List<AccessoryShot>();}
        private IEnumerator AccessoryCreatorInspection(CharacterCreatorView creator)
        {
            var saved=creator.Draft.Copy();bool enabled=creator.enabled;int oldMode=creator.PreviewMode,oldDirection=creator.PreviewDirection;creator.enabled=false;
            var gallery=new AccessoryGallery{utc=DateTime.UtcNow.ToString("O")};string folder=Path.Combine(directory,"accessories");Directory.CreateDirectory(folder);
            var labels=new[]{"Bufanda","Cinturón","Guantes","Hombreras","Detalle clásico"};
            Func<int>[] getters={()=>creator.Draft.Scarf,()=>creator.Draft.Belt,()=>creator.Draft.Gloves,()=>creator.Draft.Shoulders,()=>creator.Draft.Accessory};
            try{
                yield return AppearanceTab(creator,"Accesorios");
                for(int field=0;field<5;field++)yield return AppearanceChoice(creator,labels[field],getters[field],0,field==4?3:4);
                for(int field=0;field<5;field++)for(int value=1;value<=(field==4?2:3);value++){
                    yield return AppearanceChoice(creator,labels[field],getters[field],value,field==4?3:4);bool valid=true;
                    for(int direction=0;direction<8;direction++)foreach(int mode in new[]{0,2,5}){
                        creator.SetPreviewDirection(direction);creator.SetPreviewMode(mode);Canvas.ForceUpdateCanvases();creator.SendMessage("LateUpdate");yield return new WaitForEndOfFrame();
                        var sprite=creator.PreviewSprite;var pixels=sprite.texture.GetPixels32();valid&=pixels.All(p=>p.a==0||p.a==255)&&sprite.texture.filterMode==FilterMode.Point&&creator.GetComponentsInChildren<UnityEngine.UI.Image>().Count(i=>i.name=="HeldWeaponPreview")==1;
                        string file="native-"+field+"-v"+value+"-d"+direction+"-m"+mode+".png";File.WriteAllBytes(Path.Combine(folder,file),sprite.texture.EncodeToPNG());gallery.entries.Add(new AccessoryShot{file=file,option=labels[field],value=value,direction=direction,mode=mode,source=sprite.name});
                        if(field==4){
                            var neutral=creator.Draft.Copy();neutral.Accessory=0;using(var cache=new CosmeticSpriteCache()){
                                cache.SetIdentity(neutral);var baseline=cache.Resolve(sprite,direction).texture.GetPixels32();var changed=Enumerable.Range(0,pixels.Length).Where(i=>pixels[i].a!=baseline[i].a||pixels[i].a!=0&&!pixels[i].Equals(baseline[i])).ToArray();
                                if(direction>=3&&direction<=5)valid&=changed.Length==0;
                                if(direction==0&&mode==0){int width=changed.Max(i=>i%160)-changed.Min(i=>i%160)+1,height=changed.Max(i=>i/160)-changed.Min(i=>i/160)+1;Add("Native classic detail "+value+" has real visible artwork",changed.Length>=24&&changed.Length<180&&width>=5&&height>=6,"Actual creator pixels: changed="+changed.Length+" bounds="+width+"x"+height+"; alpha0 RGB excluded.");}
                            }
                        }
                        if(direction==0&&mode==0)CaptureScreen("accessory-UI-"+field+"-v"+value);
                    }
                    Add("Native accessory "+labels[field]+" "+value+" in eight views",valid,"Real mouse selection; idle, run and fixed charged inspection pose. One weapon, binary alpha, rear detail occlusion.");
                    yield return AppearanceChoice(creator,labels[field],getters[field],0,field==4?3:4);
                }
                Add("Native accessory inspection captured336 states",gallery.entries.Count==336,"14 choices x8views x3poses. These are inspection states, not336 combat activations.");
            }finally{
                File.WriteAllText(Path.Combine(folder,"index.json"),JsonUtility.ToJson(gallery,true));creator.enabled=enabled;
            }
            for(int field=0;field<5;field++){int value=field==0?saved.Scarf:field==1?saved.Belt:field==2?saved.Gloves:field==3?saved.Shoulders:saved.Accessory;yield return AppearanceChoice(creator,labels[field],getters[field],value,field==4?3:4);}
            creator.SetPreviewMode(oldMode);creator.SetPreviewDirection(oldDirection);
        }
    }
}
