using System;using System.Collections.Generic;using UnityEngine;
namespace Edrath.Character {
 [Serializable]public sealed class CompleteOutfitFrame {public string key;public Texture2D atlas;
  // New pages are loaded only when the selected look needs that animation.
  public string page;
  public Texture2D LoadPage()=>atlas!=null?atlas:string.IsNullOrEmpty(page)?null:Resources.Load<Texture2D>(page);
  public RectInt rect;public Vector2 pivot;public float ppu;public string headMask,skinMask,materials;}
 [Serializable]public sealed class CompleteOutfitSet {public string id,label;public CompleteOutfitFrame[] frames;[NonSerialized]Dictionary<string,CompleteOutfitFrame> lookup;public bool TryFrame(string key,out CompleteOutfitFrame f){if(lookup==null){lookup=new Dictionary<string,CompleteOutfitFrame>();foreach(var row in frames)lookup.Add(row.key,row);}return lookup.TryGetValue(key,out f);}}
 public sealed class CompleteOutfitLibrary:ScriptableObject {
  public CompleteOutfitSet[] sets=Array.Empty<CompleteOutfitSet>();public static readonly string[] BaseIds={"original","slate","forest","ember","tide","iris","briar","rook","frost","saffron"},BaseNames={"Original","Jubón de viaje","Explorador del bosque","Abrigo de brasas","Manto del estuario","Túnica de iris","Zarza · lateral","Cuervo · raya central","Escarcha · cinta","Ocre · ondas"};
  public static readonly string[] Profiles={"Original","Cobre y tierra","Ceniza y piedra","Nudo de plata"};
  public static readonly string[] Ids={"original","slate","forest","original-copper","slate-copper","forest-copper","original-ash","slate-ash","forest-ash","ember","tide","iris","ember-copper","tide-copper","iris-copper","ember-ash","tide-ash","iris-ash","original-silver","slate-silver","forest-silver","ember-silver","tide-silver","iris-silver","forest-h0","forest-h1","slate-h0","slate-h1","briar","rook","frost","saffron","briar-copper","rook-copper","frost-copper","saffron-copper","briar-ash","rook-ash","frost-ash","saffron-ash","briar-silver","rook-silver","frost-silver","saffron-silver"},Names={"Original","Jubón pizarra","Explorador del bosque","Original · cobre","Jubón · cobre y tierra","Explorador · cobre y tierra","Original · ceniza","Jubón · ceniza y piedra","Explorador · ceniza y piedra","Abrigo de brasas","Manto del estuario","Túnica de iris","Abrigo de brasas · cobre","Manto del estuario · cobre","Túnica de iris · cobre","Abrigo de brasas · ceniza","Manto del estuario · ceniza","Túnica de iris · ceniza","Original · plata","Jubón · plata","Explorador · plata","Abrigo · plata","Manto · plata","Túnica · plata","Bosque H0","Bosque H1","Viaje H0","Viaje H1","Zarza · lateral","Cuervo · raya central","Escarcha · cinta","Ocre · ondas","Zarza · lateral · cobre","Cuervo · raya central · cobre","Escarcha · cinta · cobre","Ocre · ondas · cobre","Zarza · lateral · ceniza","Cuervo · raya central · ceniza","Escarcha · cinta · ceniza","Ocre · ondas · ceniza","Zarza · lateral · plata","Cuervo · raya central · plata","Escarcha · cinta · plata","Ocre · ondas · plata"};
  public static string BaseFor(string id)=>id.EndsWith("-h0")||id.EndsWith("-h1")?id.Substring(0,id.Length-3):id.EndsWith("-silver")?id.Substring(0,id.Length-7):id.EndsWith("-copper")?id.Substring(0,id.Length-7):id.EndsWith("-ash")?id.Substring(0,id.Length-4):id;
  public static int ProfileFor(CharacterIdentity identity){string id=identity.CompleteOutfit??"";return id.EndsWith("-silver")?3:id.EndsWith("-copper")?1:id.EndsWith("-ash")?2:identity.FullLookVersion==1&&!string.IsNullOrEmpty(id)?0:identity.HairColor==2||identity.Skin==2?2:identity.HairColor>0||identity.Skin>0?1:0;}
  public static string LookId(string basis,int profile)=>BaseFor(basis)+(profile==1?"-copper":profile==2?"-ash":profile==3?"-silver":"");
  public static CompleteOutfitLibrary Load()=>Resources.Load<CompleteOutfitLibrary>("CompleteOutfitLibrary");
  public bool TrySet(string id,out CompleteOutfitSet set){foreach(var entry in sets)if(entry.id==id){set=entry;return true;}set=null;
   int index=Array.IndexOf(Ids,id);
   if(index<Array.IndexOf(Ids,"briar"))return false;
   var source=Array.Find(sets,s=>s.id=="ember");
   if(source==null)return false;
   var rows=Array.ConvertAll(source.frames,f=>new CompleteOutfitFrame{
    key=f.key,rect=f.rect,pivot=f.pivot,ppu=f.ppu,page=f.page.Replace("ThornWeave/ember-","PilgrimWeave/"+id+"-")
   });
   set=new CompleteOutfitSet{id=id,label=Names[index],frames=rows};
   return true;}
  public static string OutfitFor(CharacterIdentity identity){if(AppearanceCompatibility.TryHistorical(identity,out var restored))return restored;if(!string.IsNullOrEmpty(identity.CompleteOutfit))return identity.FullLookVersion==1||identity.CompleteOutfit.EndsWith("-h0")||identity.CompleteOutfit.EndsWith("-h1")||identity.CompleteOutfit.EndsWith("-copper")||identity.CompleteOutfit.EndsWith("-ash")||identity.CompleteOutfit.EndsWith("-silver")?identity.CompleteOutfit:LookId(identity.CompleteOutfit,ProfileFor(identity));if(identity.HasWardrobe){var s=identity.Wardrobe[0];string upper=s.Selection(GarmentSlot.Upper).id,outer=s.Selection(GarmentSlot.Outerwear).id;if(outer=="outerwear.2"||upper=="upper.2"||upper=="upper.4")return "forest";if(!string.IsNullOrEmpty(outer)||upper!=""&&upper!="upper.0")return "slate";}return identity.Upper==2||identity.Upper==4?"forest":identity.Upper>0||identity.Outfit>0?"slate":"original";}
 }
}
