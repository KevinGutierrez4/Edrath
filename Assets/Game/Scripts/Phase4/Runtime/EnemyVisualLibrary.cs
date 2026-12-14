using System;
using UnityEngine;

namespace Edrath.Enemies
{
    [Serializable] public sealed class EnemyVisualStyle
    {
        public EnemyRole Role;
        public Color Tint=Color.white, Accent=new Color(.6f,.45f,.28f);
        public float Scale=1, Stride=.72f, StepHeight=.09f, Breath=.008f, AttackAngle=65, HurtAngle=9;
        public void Validate()
        {
            foreach(float value in new[]{Scale,Stride,StepHeight,Breath,AttackAngle,HurtAngle})
                Edrath.Character.ResourcePool.RequireNonNegative(value,nameof(EnemyVisualStyle));
            if(Scale<.5f||Scale>1.8f||Stride<.3f||Stride>1.3f||StepHeight>.25f||Breath>.03f||AttackAngle>100||HurtAngle>25)
                throw new ArgumentException("Unsafe enemy presentation proportions or motion settings.");
        }
    }

    // Presentation data only. No combat, navigation or protagonist values live here.
    public sealed class EnemyVisualLibrary:ScriptableObject
    {
        public EnemyVisualStyle[] Styles=Array.Empty<EnemyVisualStyle>();
        public int ParticleLimit=96, BurstLimit=16;
        public EnemyVisualStyle For(EnemyRole role)
        {
            foreach(var style in Styles)if(style!=null&&style.Role==role)return style;
            return Default(role);
        }
        public void Validate()
        {
            if(Styles==null||Styles.Length!=8||ParticleLimit<16||ParticleLimit>192||BurstLimit<1||BurstLimit>24)
                throw new ArgumentException("Eight bounded enemy visual styles required.");
            var roles=new System.Collections.Generic.HashSet<EnemyRole>();
            foreach(var style in Styles){if(style==null||!roles.Add(style.Role))throw new ArgumentException("Duplicate/null visual role.");style.Validate();}
        }
        public static EnemyVisualStyle Default(EnemyRole role)
        {
            var s=new EnemyVisualStyle{Role=role};
            switch(role)
            {
                case EnemyRole.Normal:s.Tint=new Color(.9f,.87f,.8f);s.Accent=new Color(.55f,.36f,.22f);break;
                case EnemyRole.Armored:s.Scale=1.1f;s.Stride=.64f;s.StepHeight=.055f;s.AttackAngle=80;s.HurtAngle=5;s.Tint=new Color(.85f,.88f,.92f);s.Accent=new Color(.48f,.4f,.3f);break;
                case EnemyRole.Ranged:s.Stride=.78f;s.Tint=new Color(.8f,.87f,.95f);s.Accent=new Color(.46f,.55f,.7f);break;
                case EnemyRole.Afflicter:s.Stride=.62f;s.Breath=.012f;s.Tint=new Color(.82f,.88f,.65f);s.Accent=new Color(.49f,.67f,.18f);break;
                case EnemyRole.Support:s.Stride=.68f;s.Breath=.01f;s.Tint=new Color(.75f,.9f,.85f);s.Accent=new Color(.27f,.64f,.52f);break;
                case EnemyRole.Flying:s.Stride=.85f;s.Breath=.015f;s.AttackAngle=75;s.Tint=new Color(.83f,.78f,.93f);s.Accent=new Color(.52f,.42f,.64f);break;
                case EnemyRole.Elite:s.Scale=1.08f;s.Stride=.88f;s.StepHeight=.1f;s.AttackAngle=85;s.Tint=new Color(1,.87f,.72f);s.Accent=new Color(.72f,.34f,.18f);break;
                case EnemyRole.Boss:s.Scale=1.32f;s.Stride=.9f;s.StepHeight=.065f;s.AttackAngle=85;s.HurtAngle=4;s.Tint=new Color(.9f,.84f,.74f);s.Accent=new Color(.74f,.46f,.21f);break;
            }
            return s;
        }
    }
}
