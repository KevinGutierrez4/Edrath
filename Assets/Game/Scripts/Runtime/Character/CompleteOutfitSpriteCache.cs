using System;using System.Collections.Generic;using UnityEngine;
namespace Edrath.Character {
 // Complete OFFLINE atlas only. Runtime never reads/composes/recolours pixels.
 public sealed class CompleteOutfitSpriteCache:IDisposable {
  readonly Dictionary<string,Sprite> sprites=new Dictionary<string,Sprite>();readonly Queue<string> order=new Queue<string>();CompleteOutfitSet set;string outfit="original";
  public string Outfit=>outfit;public int CachedCount=>sprites.Count;
  public void SetIdentity(CharacterIdentity value){value.Validate();string id=CompleteOutfitLibrary.OutfitFor(value);if(id==outfit&&(id=="original"||set!=null))return;Dispose();outfit=id;set=null;if(id!="original"){var lib=CompleteOutfitLibrary.Load();if(lib==null||!lib.TrySet(id,out set))throw new InvalidOperationException("Missing complete look "+id);}}
  public Sprite Resolve(Sprite source,int direction){if(source==null)return null;var lib=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary");if(lib==null||!lib.TrySource(source,out var registration))throw new InvalidOperationException("Unregistered frame "+source.name);source=registration.Sprite;if(outfit=="original")return source;if(sprites.TryGetValue(source.name,out var cached))return cached;if(set==null||!set.TryFrame(source.name,out var frame)||frame.rect.width!=source.rect.width||frame.rect.height!=source.rect.height)throw new InvalidOperationException("Incomplete look "+outfit+" / "+source.name);var page=frame.LoadPage();if(page==null)throw new InvalidOperationException("Missing page "+frame.page);var sprite=Sprite.Create(page,new Rect(frame.rect.x,frame.rect.y,frame.rect.width,frame.rect.height),frame.pivot/source.rect.size,frame.ppu,0,SpriteMeshType.FullRect);sprite.name=source.name;if(sprites.Count>=48){string key=order.Dequeue();Release(sprites[key]);sprites.Remove(key);}sprites.Add(source.name,sprite);order.Enqueue(source.name);return sprite;}
  static void Release(UnityEngine.Object value){if(Application.isPlaying)UnityEngine.Object.Destroy(value);else UnityEngine.Object.DestroyImmediate(value);}
  public void Dispose(){foreach(var sprite in sprites.Values)Release(sprite);sprites.Clear();order.Clear();set=null;}
 }
}
