using UnityEngine;

namespace Edrath.Enemies
{
    public enum CombatMotif { Fang, Hook, Rake, Gill, Veil, Crown, Blade, Splinter,
        Root, Crack, Anvil, Quill, Heel, Grille, Pod, Coil, Petal, Leaf, Lash, Barb, Drop, Silk, Prism }

    // These small reliefs sit on the existing silhouette or contact. They never draw danger zones.
    internal static class CombatMotifArt
    {
        public static void Draw(EnemyAbilityGeometry3D mesh, CombatMotif motif, Vector3 at,
            Vector3 axis, float size, float progress, Color body, Color edge)
        {
            if (size<.015f || body.a<.015f || mesh.VertexCount>EnemyAbilityGeometry3D.VertexLimit-900) return;
            axis=axis.sqrMagnitude>.001f?axis.normalized:Vector3.forward;
            Vector3 side=Vector3.Cross(Mathf.Abs(axis.y)>.88f?Vector3.forward:Vector3.up,axis).normalized;
            Vector3 up=Vector3.Cross(axis,side);
            var forward=axis*size;
            side*=size;up*=size;
            float t=Mathf.Clamp01(progress);
            void Fold(Vector3 a,Vector3 b,Vector3 c,Vector3 broad,float width)
                =>CombatRelief.Ribbon(mesh,at+a,at+b,at+c,broad.normalized,size*width,body,edge);
            switch(motif)
            {
                case CombatMotif.Fang:
                    CombatRelief.Jaw(mesh,at,axis,size,.11f+.22f*(1-t),body,edge);
                    break;
                case CombatMotif.Hook:
                case CombatMotif.Barb:
                    Fold(-side*.3f,forward*.9f-side*.4f,forward*.55f+side*.22f,up,.11f);
                    if(motif==CombatMotif.Barb)
                        Fold(forward*.45f,forward*.62f+side*.35f,forward*.18f+side*.32f,up,.08f);
                    break;
                case CombatMotif.Rake:
                case CombatMotif.Blade:
                case CombatMotif.Lash:
                    int blades=motif==CombatMotif.Rake?3:1;
                    for(int i=0;i<blades;i++){
                        var offset=up*(i-(blades-1)*.5f)*.22f;
                        Fold(offset-side*.52f,offset+forward*(motif==CombatMotif.Lash?1.18f:.66f),
                            offset+side*.65f,up,motif==CombatMotif.Blade?.14f:.065f);
                        if(motif==CombatMotif.Lash)Fold(offset+side*.65f,side*.87f-forward*.21f,side*.97f+forward*.18f,up,.043f);
                    }
                    break;
                case CombatMotif.Root:
                case CombatMotif.Crack:
                case CombatMotif.Splinter:
                    for(int i=-1;i<=1;i++){
                        var knee=forward*(.21f+.08f*(i+1))+side*i*.23f;
                        var end=forward*(.64f+.12f*Mathf.Cos(i*2))+side*i*.48f;
                        if(motif==CombatMotif.Splinter){mesh.Crystal(at+knee,(end-knee).normalized,size*.46f,size*.09f,i,edge);continue;}
                        Fold(Vector3.zero,knee+up*.08f,end,side,.075f);
                        Fold(knee,knee+up*.15f,knee+side*(.24f+i*.12f)+forward*.23f,up,.049f);
                        if(motif==CombatMotif.Crack) Fold(end,end+side*.13f,end+forward*.19f,up,.037f);
                    }
                    break;
                case CombatMotif.Anvil:
                case CombatMotif.Heel:
                case CombatMotif.Grille:
                    int ribs=motif==CombatMotif.Grille?4:3;
                    for(int i=0;i<ribs;i++){
                        float u=i/(float)(ribs-1);
                        var root=motif==CombatMotif.Grille?side*(u-.5f)*1.1f:forward*(u-.35f)*.76f;
                        if(motif==CombatMotif.Grille)Fold(root,root+up*.5f-forward*.12f,root+up*.54f+forward*.27f,side,.067f);
                        else Fold(root-side*.45f,root+up*(motif==CombatMotif.Heel?.14f:.42f),root+side*.45f,axis,motif==CombatMotif.Heel?.09f:.145f);
                    }
                    break;
                case CombatMotif.Quill:
                case CombatMotif.Prism:
                    CombatRelief.Thrust(mesh,at-forward*.25f,at+forward*.78f,axis,size*.13f,edge);
                    for(int i=-1;i<=1;i+=2){
                        var fin=side*i*(motif==CombatMotif.Prism?.34f:.18f);
                        Fold(-forward*.3f+fin,fin+up*.1f,forward*(motif==CombatMotif.Prism?.33f:.65f),up,.075f);
                    }
                    break;
                case CombatMotif.Veil:
                case CombatMotif.Silk:
                case CombatMotif.Gill:
                    for(int i=-2;i<=2;i++){
                        var root=side*i*.16f;
                        var middle=root+up*(.25f+(.12f*i*i))+forward*.25f;
                        var end=root+side*i*.09f+forward*.63f;
                        if(motif==CombatMotif.Gill)end-=up*.19f;
                        if(motif==CombatMotif.Silk)middle-=up*.42f;
                        Fold(root,middle,end,side,motif==CombatMotif.Silk?.022f:motif==CombatMotif.Veil?.092f:.053f);
                    }
                    break;
                case CombatMotif.Coil:
                case CombatMotif.Crown:
                    for(int i=0;i<6;i++){
                        float a=(i/6f+t*.13f)*Mathf.PI*2;
                        Vector3 Rim(float v)=>side*Mathf.Cos(v)+up*Mathf.Sin(v);
                        if(motif==CombatMotif.Crown)
                            Fold(Rim(a)*.34f,Rim(a+.24f)*.61f+forward*.48f,Rim(a+.55f)*.35f,axis,.085f);
                        else
                            Fold(Rim(a)*.32f+forward*(i*.1f-.25f),Rim(a+.52f)*.39f+forward*i*.1f,
                                Rim(a+1.0472f)*.32f+forward*((i+1)*.1f-.25f),axis,.059f);
                    }
                    break;
                case CombatMotif.Pod:
                case CombatMotif.Petal:
                case CombatMotif.Leaf:
                case CombatMotif.Drop:
                    int lobes=motif==CombatMotif.Leaf?2:motif==CombatMotif.Drop?3:5;
                    for(int i=0;i<lobes;i++){
                        float a=2*Mathf.PI*i/lobes;
                        var radial=side*Mathf.Cos(a)+up*Mathf.Sin(a);
                        var tangent=up*Mathf.Cos(a)-side*Mathf.Sin(a);
                        if(motif==CombatMotif.Drop){
                            var origin=at+radial*.22f;
                            mesh.Dome(origin,size*.125f,size*.15f,body,1,7,3);
                            Fold(radial*.22f,radial*.26f-forward*.26f,radial*.17f-forward*.53f,tangent,.095f);
                        } else {
                            var tip=motif==CombatMotif.Pod?forward*.62f+radial*.12f:radial*(motif==CombatMotif.Leaf?.73f:.6f)+forward*.32f;
                            Fold(Vector3.zero,radial*.59f+forward*.18f,tip,tangent,motif==CombatMotif.Leaf?.145f:.1f);
                        }
                    }
                    break;
            }
        }
    }
}