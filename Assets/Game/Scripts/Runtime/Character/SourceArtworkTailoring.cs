using System;using System.Collections.Generic;using UnityEngine;
namespace Edrath.Character {
public sealed partial class CosmeticSpriteCache {
 static readonly Color32[][] SourceMaterials={Ramp("273743","3C5362","607A85","93AAAC"),Ramp("172A25","284235","3F5B42","64805A"),Ramp("2A2324","45352D","674B38","916C49")};
 static int OriginalTone(Color32 color){uint key=Hex(color);for(int n=0;n<4;n++)if(key==Hex(SourceMaterials[0][n])||key==Hex(SourceMaterials[1][n])||key==Hex(SourceMaterials[2][n]))return n;return key==0x11151D?0:key==0x1E242B?0:key==0x303940?1:key==0x4B555B?2:key==0x704B43?0:key==0xA8755F?1:key==0xCEA184?2:key==0xEDC8A0?3:1;}
 static Color32 SourceMaterial(Color32 color,int variant){int material=variant==3?2:variant==2||variant==4?1:0;return SourceMaterials[material][OriginalTone(color)];}
 void TailorSourceArtwork(Color32[] output,AppearancePiece piece,BodyFit fit,Color32[] original,Color32[] legs,AppearanceSource source,bool[] head,bool[] palms,int w,int h){
  // Each resulting frame is authored on its original pixel silhouette. Donor
  // details retain a one-to-one texel scale: never squeeze two sleeve drawings
  // into a torso, and never draw a straight sticker over a bent arm.
  var donor=TemplatePixels(piece.Sprite);int dw=piece.Sprite.texture.width,dh=piece.Sprite.texture.height;
  int variant=identity.Upper,hem=variant==4?24:variant==2||variant==5?12:0;float half=Mathf.Max(9,source.Torso.width*.5f);bool longSleeves=variant==4||variant==5;
  for(int y=0;y<h;y++)for(int x=0;x<w;x++){
   int i=y*w+x;var pixel=original[i];if(pixel.a==0||head[i]||palms[i])continue;var point=new Vector2(x+.5f,y+.5f)-fit.Waist;float along=Vector2.Dot(point,fit.Up),side=Vector2.Dot(point,fit.Across);
   bool neckSkin=SkinColors.Contains(Hex(pixel))&&along>fit.Length*.55f&&Mathf.Abs(side)<6;
   bool rolledSleeve=(variant==1||variant==2)&&Vector2.Distance(new Vector2(x+.5f,y+.5f),source.LeftHand)>14&&Vector2.Distance(new Vector2(x+.5f,y+.5f),source.RightHand)>14;
   bool sleeve=(longSleeves||rolledSleeve)&&SkinColors.Contains(Hex(pixel))&&!neckSkin;
   bool lowerPanel=hem>0&&legs[i].a!=0&&point.magnitude<=hem;
   if(output[i].a==0&&!sleeve&&!lowerPanel)continue;
   if(sleeve){output[i]=SourceMaterial(pixel,variant);continue;}
   // The existing rolled linen sleeves retain their original drawing and
   // shading. The torso and its tails are owned by the selected garment.
   bool torso=(Mathf.Abs(side)<=half||along<0)&&along<=fit.Length;
   if(!torso){output[i]=variant==3?pixel:SourceMaterial(pixel,variant);continue;}
   var replacement=SourceMaterial(pixel,variant);
   int tx=Mathf.FloorToInt(piece.Bounds.center.x+side),ty=Mathf.FloorToInt(piece.Bounds.yMax-1-(fit.Length-along));
   if(Mathf.Abs(side)<=piece.Bounds.width*.28f&&tx>=0&&tx<dw&&ty>=piece.Bounds.y&&ty<dh){
    var sample=donor[ty*dw+tx];uint key=Hex(sample);bool allowed=sample.a!=0&&!SkinColors.Contains(key);
    if(variant==3)allowed&=HairColors.Contains(key)||Inks.Contains(key)||Mathf.Abs(side)<6&&(key==0x66716F||key==0x8A958A||key==0xB1BBA4||key==0xD9DFC4);
    if(allowed)replacement=sample;
   }
   output[i]=PreserveOuterContour(original,w,h,x,y,replacement);
  }
 }
 static AppearanceSource ClothingAnatomy(AppearanceSource s,Color32[] original,int w,int h){
  if(!s.Sprite.name.StartsWith("Walk_")&&!s.Sprite.name.StartsWith("Run_"))return s;
  Vector2 Refine(Vector2 hand){var seen=new HashSet<int>();Vector2 chosen=hand;float best=float.MaxValue;int minX=Mathf.Max(0,(int)hand.x-14),maxX=Mathf.Min(w-1,(int)hand.x+14),minY=Mathf.Max(0,(int)hand.y-14),maxY=Mathf.Min(h-1,(int)hand.y+14);
   for(int y=minY;y<=maxY;y++)for(int x=minX;x<=maxX;x++){int first=y*w+x;if(seen.Contains(first)||original[first].a==0||Hex(original[first])!=0xEDC8A0||y>=s.Cut)continue;var component=new List<int>{first};seen.Add(first);
    for(int n=0;n<component.Count;n++){int px=component[n]%w,py=component[n]/w;foreach(var d in new[]{new Vector2Int(-1,0),new Vector2Int(1,0),new Vector2Int(0,-1),new Vector2Int(0,1)}){int xx=px+d.x,yy=py+d.y;if(xx<minX||xx>maxX||yy<minY||yy>maxY||yy>=s.Cut)continue;int next=yy*w+xx;if(seen.Contains(next)||original[next].a==0||Hex(original[next])!=0xEDC8A0)continue;seen.Add(next);component.Add(next);}}
    if(component.Count<2)continue;var center=Vector2.zero;foreach(int index in component)center+=new Vector2(index%w+.5f,index/w+.5f);center/=component.Count;float score=(center-hand).sqrMagnitude;if(score<best){best=score;chosen=center;}
   }return chosen;
  }
  return new AppearanceSource{Sprite=s.Sprite,Direction=s.Direction,Cut=s.Cut,Head=s.Head,LeftHand=Refine(s.LeftHand),RightHand=Refine(s.RightHand),Neck=s.Neck,Waist=s.Waist,ShoulderLeft=s.ShoulderLeft,ShoulderRight=s.ShoulderRight,Torso=s.Torso,EmbeddedWeapon=s.EmbeddedWeapon,HeadPose=s.HeadPose};
 }
}}
