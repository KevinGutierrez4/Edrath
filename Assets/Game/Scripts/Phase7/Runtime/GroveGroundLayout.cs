using System;
using System.Collections.Generic;
using UnityEngine;
namespace Edrath.Veldrath
{
 // Authored ground data only. It does not move the actor or select a whisper route.
 public static class GroveGroundLayout
 {
  [Serializable]public struct Root{public Vector3 A,B,C;public float Radius;}
  public static readonly Vector3[] Rooms={new Vector3(0,0,27),new Vector3(24,0,62),new Vector3(0,0,94),new Vector3(16,0,129)};
  public static readonly Vector3[] Mounds={new Vector3(-8.8f,.48f,27),new Vector3(8.3f,.34f,31),new Vector3(19,.45f,57),new Vector3(30,.52f,65),new Vector3(-8.3f,.46f,87),new Vector3(8.7f,.38f,96),new Vector3(8,.46f,121),new Vector3(26,.5f,135)};
  public static readonly Vector3[] RootAnchors={new Vector3(-10,0,30),new Vector3(10.7f,0,36),new Vector3(17.5f,0,56),new Vector3(32,0,62),new Vector3(-10,0,88),new Vector3(10.7f,0,101),new Vector3(7.7f,0,121),new Vector3(27,0,129)};
  public static readonly Root[] Roots=MakeRoots();
  static Root[] MakeRoots()
  {
   var roots=new List<Root>();for(int i=0;i<RootAnchors.Length;i++)
   {
    var a=RootAnchors[i];a.y=0;var room=Rooms[i/2];var inward=(room-a).normalized;var side=Vector3.Cross(inward,Vector3.up);
    for(int n=0;n<4;n++){var start=a+side*(n-.5f)*.32f;var end=start+inward*(2.6f+(n%3)*.85f)+side*(n-1.5f)*.65f;var mid=Vector3.Lerp(start,end,.45f)+side*Mathf.Sin(i+n)*.5f;roots.Add(new Root{A=start,B=mid,C=end,Radius=.46f-(n%3)*.07f});}
   }return roots.ToArray();
  }
  static float Smooth(float a,float b,float v)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,v));
  static readonly HashSet<Vector2Int> cells=WhisperGroveLayout.Cells();
  public static bool Terrestrial(Vector2Int cell)=>cells.Contains(cell)&&WhisperGroveLayout.HiddenCrossing(cell)<0;
  public static bool Land(float x,float z)=>Terrestrial(new Vector2Int(Mathf.FloorToInt((x+2)/4),Mathf.FloorToInt((z+2)/4)));
  static float Protect(float x,float z)
  {
   float f=1;foreach(var p in WhisperGroveLayout.Hints)f*=Smooth(1.1f,3.4f,Vector2.Distance(new Vector2(x,z),new Vector2(p.x,p.z)));
   foreach(var p in new[]{new Vector3(0,0,2),WhisperGroveLayout.ThresholdRest,new Vector3(-8,0,90.7f),new Vector3(24,0,136.5f)})f*=Smooth(1.7f,4.2f,Vector2.Distance(new Vector2(x,z),new Vector2(p.x,p.z)));
   foreach(var p in Rooms)f*=Smooth(4,9,Vector2.Distance(new Vector2(x,z),new Vector2(p.x,p.z)));
   return f;
  }
  public static Vector3 Point(Root r,float t)=>Vector3.Lerp(Vector3.Lerp(r.A,r.B,t),Vector3.Lerp(r.B,r.C,t),t);
  static float Segment(Vector2 p,Vector2 a,Vector2 b){var d=b-a;return Vector2.Distance(p,a+d*Mathf.Clamp01(Vector2.Dot(p-a,d)/Mathf.Max(.0001f,d.sqrMagnitude)));}
  public static float Earth(float x,float z)=>Height(x,z,false);
  public static float Height(float x,float z,bool includeRoots=false)
  {
   if(!Land(x,z))return 0;float edge=1;var cell=new Vector2Int(Mathf.FloorToInt((x+2)/4),Mathf.FloorToInt((z+2)/4));
   foreach(var d in new[]{Vector2Int.left,Vector2Int.right,Vector2Int.up,Vector2Int.down})if(!Terrestrial(cell+d)){float distance=d.x<0?x-(cell.x*4-2):d.x>0?(cell.x*4+2)-x:d.y<0?z-(cell.y*4-2):(cell.y*4+2)-z;edge=Mathf.Min(edge,Smooth(0,4.2f,distance));}
   float h=.045f*(1+Mathf.Sin(x*.31f+z*.13f)*Mathf.Cos(z*.23f));foreach(var p in Mounds){float q=(x-p.x)*(x-p.x)/10+(z-p.z)*(z-p.z)/14;h+=p.y*Mathf.Exp(-q);}
   float root=0;var v=new Vector2(x,z);if(includeRoots)foreach(var r in Roots){float dist=Mathf.Min(Segment(v,new Vector2(r.A.x,r.A.z),new Vector2(r.B.x,r.B.z)),Segment(v,new Vector2(r.B.x,r.B.z),new Vector2(r.C.x,r.C.z)));root=Mathf.Max(root,r.Radius*.40f*Mathf.Exp(-dist*dist/.9f));}
   return Mathf.Min(.62f,h+root)*edge*Protect(x,z);
  }
 }
}
