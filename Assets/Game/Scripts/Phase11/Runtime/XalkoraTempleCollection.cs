using System;
using UnityEngine;
namespace Edrath.Xalkora
{
    public sealed partial class XalkoraMapArt
    {
        public int TempleCollectionPieces{get;private set;}
        GameObject TemplePiece(XalkoraVisualLibrary kit,string id,Vector3 at,float height,float yaw=0,bool frontAligned=false)
        {
            var go=Instantiate(kit.Find(id),transform);go.name="TripoTemple_"+id;go.transform.localRotation=Quaternion.Euler(0,yaw,0);go.transform.localPosition=Vector3.zero;
            var renderers=go.GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);go.transform.localScale*=height/Mathf.Max(.01f,bounds.size.y);bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
            var target=transform.TransformPoint(at);go.transform.position+=target-new Vector3(bounds.center.x,bounds.min.y,frontAligned?bounds.min.z:bounds.center.z);foreach(var c in go.GetComponentsInChildren<Collider>())c.enabled=false;Models++;TempleCollectionPieces++;return go;
        }
        void BuildTripoTemple(Vector3 p)
        {
            var kit=Resources.Load<XalkoraVisualLibrary>("Phase11/TempleCollection/Library");if(kit==null)throw new InvalidOperationException("Imported six-piece temple collection required");
            var main=TemplePiece(kit,"Temple",p+new Vector3(0,-2f,10),80,-22,true);main.name="XalkoraMonumentalTemple";
            var renderers=main.GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);GrandTempleHeight=bounds.size.y;
            // Deep solid plinth reaches the seabed underneath the full monumental footprint.
            var low=transform.InverseTransformPoint(bounds.min);var high=transform.InverseTransformPoint(bounds.max);float bottom=-5,top=low.y+.15f;
            Block("TempleGroundedFoundation",new Vector3((low.x+high.x)*.5f,(top+bottom)*.5f,(low.z+high.z)*.5f),new Vector3(high.x-low.x+.7f,top-bottom,high.z-low.z+.7f),MatchedTempleStone());
            for(int side=-1;side<=1;side+=2){
                var foot=Ground(4,p+new Vector3(side*57,0,39));float platform=foot.y+4;
                var gallery=TemplePiece(kit,"Gallery",new Vector3(foot.x,platform,foot.z),15,side*5);
                var rs=gallery.GetComponentsInChildren<Renderer>();var gb=rs[0].bounds;foreach(var r in rs)gb.Encapsulate(r.bounds);var gl=transform.InverseTransformPoint(gb.min);var gh=transform.InverseTransformPoint(gb.max);
                Block("GroundedGalleryPlinth",new Vector3(foot.x,(platform-5)*.5f,foot.z),new Vector3(gh.x-gl.x+.5f,platform+5,gh.z-gl.z+.5f),MatchedTempleStone());
                TemplePiece(kit,"Stair",new Vector3(foot.x,platform-4,gl.z-3),4);
                TemplePiece(kit,"Buttress",Ground(4,p+new Vector3(side*42,0,27))-Vector3.up*.45f,24,side*9);
                for(int bay=0;bay<3;bay++)TemplePiece(kit,"Column",Ground(4,p+new Vector3(side*(25+bay%2*3),0,-30+bay*11))-Vector3.up*.12f,9+bay);
                TemplePiece(kit,"Wall",Ground(4,p+new Vector3(side*35,0,5))-Vector3.up*.25f,9,side*12);
                for(int n=0;n<6;n++){
                    var q=Ground(4,p+new Vector3(side*(43+n*5),0,21+n*3));Fit("MossRock",q-Vector3.up*.6f,2.4f+n%2,n*43);
                    Canopy(q+Vector3.up*.05f,32,1.4f,.5f,leaf);
                }
                LightAt(p+new Vector3(side*17,13,12),new Color(.9f,.69f,.39f),2.5f,24);
            }
        }
    }
}
