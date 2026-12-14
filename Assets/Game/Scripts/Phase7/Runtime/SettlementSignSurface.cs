using UnityEngine;
namespace Edrath.Veldrath {
 // One depth-tested atlas per sign. Both inscriptions remain on their own face of the board.
 public sealed class SettlementSignSurface:MonoBehaviour {
  public TextMesh[] Faces;
  Material surface;
  void OnEnable(){Font.textureRebuilt+=Refresh;Refresh(null);}
  void Refresh(Font rebuilt){
   if(Faces==null||Faces.Length==0||Faces[0]==null||Faces[0].font==null)return;
   var font=Faces[0].font;if(rebuilt!=null&&rebuilt!=font)return;
   if(surface==null){surface=new Material(Shader.Find("Edrath/Veldrath/InscribedWorldText")){name="Depth-tested settlement sign"};}
   surface.mainTexture=font.material.mainTexture;
   foreach(var face in Faces)if(face!=null)face.GetComponent<MeshRenderer>().sharedMaterial=surface;
  }
  void OnDisable(){Font.textureRebuilt-=Refresh;}
  void OnDestroy(){if(surface!=null)Destroy(surface);}
 }
}
