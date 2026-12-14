using UnityEngine;

namespace Edrath.Enemies
{
    // Folded strips use a real ridge and a darker return face, visible from either flank.
    public static class CombatRelief
    {
        public static void Ribbon(EnemyAbilityGeometry3D mesh, Vector3 start, Vector3 bend,
            Vector3 end, Vector3 breadth, float width, Color ink, Color edge)
        {
            const int sections = 8;
            var across = breadth.normalized;
            var normal = Vector3.Cross(end-start, across).normalized;
            Vector3 left = start, ridge = start, right = start;
            for (int i=1; i<=sections; i++)
            {
                float u=i/(float)sections, v=1-u;
                var center=v*v*start+2*v*u*bend+u*u*end;
                float w=width*Mathf.Sin(u*Mathf.PI);
                Vector3 l=center-across*w, r=center+across*w*.62f;
                var crest=center+normal*w*.52f;
                mesh.Quad(left,l,crest,ridge,ink,1);
                mesh.Quad(ridge,crest,r,right,edge,1);
                left=l; right=r; ridge=crest;
            }
        }

        public static void Jaw(EnemyAbilityGeometry3D mesh, Vector3 at, Vector3 heading,
            float size, float aperture, Color ink, Color glint)
        {
            var side=Vector3.Cross(Mathf.Abs(heading.y)>.88f?Vector3.forward:Vector3.up,heading).normalized;
            for (int i=-1;i<=1;i+=2)
            {
                var hinge=at+side*i*size*.32f;
                var front=hinge+heading*size*.76f-side*i*size*.16f;
                for(int jaw=-1;jaw<=1;jaw+=2)
                {
                    var lip=front+Vector3.up*jaw*aperture*size;
                    Ribbon(mesh,hinge,hinge+heading*.35f*size+Vector3.up*jaw*size*.4f,lip,Vector3.up,.075f*size,ink,glint);
                    var tip=lip+heading*.06f*size-Vector3.up*jaw*.24f*size;
                    Ribbon(mesh,lip,lip+heading*.1f*size-Vector3.up*jaw*.09f*size,tip,heading,.076f*size,glint,ink);
                }
            }
        }

        public static void Thrust(EnemyAbilityGeometry3D mesh, Vector3 hand, Vector3 tip,
            Vector3 heading, float breadth, Color metal)
        {
            var side=Vector3.Cross(Mathf.Abs(heading.y)>.88f?Vector3.forward:Vector3.up,heading).normalized;
            var shadow=new Color(.12f,.32f,.43f,metal.a*.85f);
            var waist=Vector3.Lerp(hand,tip,.58f);
            Ribbon(mesh,hand,waist+side*breadth*.28f,tip,side,breadth,shadow,metal);
            Ribbon(mesh,hand,waist,tip,Vector3.Cross(heading,side),breadth*.65f,metal,shadow);
        }
    }
}