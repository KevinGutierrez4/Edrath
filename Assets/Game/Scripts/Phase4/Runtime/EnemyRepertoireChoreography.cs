using System;
using System.Collections.Generic;
using UnityEngine;

namespace Edrath.Enemies
{
    [Serializable] public sealed class RepertoireMove
    {public string name,pattern,response,rule,trigger,debuff;public int phase;public bool autonomous;public float windup,execution,recovery;}
    [Serializable] public sealed class RepertoireSubject
    {public string id,name;public bool boss;public RepertoireMove[] actions;}
    [Serializable] public sealed class RepertoireBoard {public RepertoireSubject[] items;}

    // Pure local-space output, shared by damage, locomotion and presentation. No scene or player input.
    public sealed partial class EnemyRepertoireChoreography
    {
        public const int ShapeLimit=640,ContactLimit=160;
        public sealed class Pose
        {public Vector3 position,localScale=Vector3.one;public Quaternion rotation=Quaternion.identity,localRotation=Quaternion.identity;}
        public sealed class Body {public readonly Pose transform=new Pose();public Color color=Color.white;}
        public sealed class Piece
        {public readonly Pose transform=new Pose();public PrimitiveType kind;public Color color;public bool shard;}
        public struct Volume {public Vector3 point;public float radius;}
        readonly List<Piece> pieces=new List<Piece>();
        readonly List<Volume> volumes=new List<Volume>();
        readonly Body body=new Body();
        readonly Color warningColor=new Color(1,.68f,.15f),impactColor=new Color(1,.24f,.12f);
        readonly Vector3 start=new Vector3(-3,0,0);Vector3 aim=new Vector3(2,0,0);
        int used;
        public bool Overflowed{get;private set;}
        public int ShapeCount=>used;
        public IReadOnlyList<Volume> Contacts=>volumes;
        public Piece Shape(int index)=>pieces[index];
        public Vector3 BodyPosition=>body.transform.position;
        public Color BodyColor=>body.color;
        public void Evaluate(RepertoireSubject subject,RepertoireMove move,int stage,float progress,float distance=5)
        {
            used=0;volumes.Clear();Overflowed=false;aim=start+Vector3.right*Mathf.Clamp(distance,1,13);
            body.transform.position=start;body.transform.localScale=Vector3.one;body.transform.rotation=body.transform.localRotation=Quaternion.identity;body.color=Color.white;
            if(!DrawAutonomousAttack(subject,move,stage,Mathf.Clamp01(progress)))throw new ArgumentException("Unknown repertoire pattern: "+move.pattern);
        }
        float Step(float p,float from,float to)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(from,to,p));
        void Feature(string value){}
        void Contact(Vector3 at,float radius)
        {
            if(volumes.Count>=ContactLimit){Overflowed=true;return;}
            if(at.y>2.1f+radius)return;
            volumes.Add(new Volume{point=at,radius=Mathf.Clamp(radius,.1f,3)});
        }
        Piece Put(PrimitiveType kind,Vector3 position,Vector3 scale,Color color,string category=null)
        {
            if(used>=ShapeLimit){Overflowed=true;return pieces[ShapeLimit-1];}
            if(used==pieces.Count)pieces.Add(new Piece());var p=pieces[used++];p.kind=kind;p.color=color;p.shard=category=="TaperedShard";
            p.transform.position=position;p.transform.localScale=scale;p.transform.rotation=Quaternion.identity;return p;
        }
        void Segment(Vector3 a,Vector3 b,float radius,Color color)
        {var d=b-a;if(d.sqrMagnitude<.00001f)return;var p=Put(PrimitiveType.Cylinder,(a+b)*.5f,new Vector3(radius*2,d.magnitude*.5f,radius*2),color);p.transform.rotation=Quaternion.FromToRotation(Vector3.up,d);}
        void Spike(Vector3 at,Vector3 direction,float length,float width,Color color)
        {if(length<.015f)return;var p=Put(PrimitiveType.Cube,at,new Vector3(width,length,width),color,"TaperedShard");p.transform.rotation=Quaternion.FromToRotation(Vector3.up,direction.normalized);}
        void Ring(Vector3 at,float radius,float progress,Color color,float gap=60)
        {for(int i=0;i<24;i++){float a=gap*.5f+(360-gap)*i/24,b=gap*.5f+(360-gap)*(i+1)/24;Segment(at+Quaternion.Euler(0,a,0)*Vector3.forward*radius,at+Quaternion.Euler(0,b,0)*Vector3.forward*radius,.025f+.02f*progress,color);}}
        void Guide(Vector3 a,Vector3 b,Color color)=>Segment(a+Vector3.up*.06f,b+Vector3.up*.06f,.035f,color);
    }
}
