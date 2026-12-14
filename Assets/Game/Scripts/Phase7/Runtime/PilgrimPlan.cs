using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Edrath.Exploration;

namespace Edrath.Veldrath
{
    // Coordinates in four-metre bays. Only touching bays share a doorway.
    public sealed class PilgrimPlan
    {
        public readonly int dungeon;
        public readonly HashSet<Vector2Int> tiles=new();
        public readonly List<Vector2Int> rooms=new();
        public readonly List<string> titles=new();
        public readonly List<Vector2Int> trail=new();
        public int[] stations;
        public const float Offset=320;
        public float Height(float z){
            if(dungeon!=3)return 0;
            float y=0;
            foreach(float start in drops)y-=Mathf.Clamp01((z-start)/16f)*4;
            return y;
        }
        static readonly float[] drops={24,80,144};
        public Vector3 At(Vector2Int p)=>new Vector3(Offset+p.x*4,Height(p.y*4),p.y*4);
        public Vector3 Room(int id)=>At(rooms[id]);
        public Vector3 Goal(int i)=>Room(stations[i]);
        public PilgrimPlan(int d){
            dungeon=d;
            switch(d){
                case 1:
                    // Two cloisters joined by a single high causeway, with a spur to the archive.
                    Hall(0,0,2,"Patio de la hiedra");Hall(0,7,2,"Atrio partido");
                    Hall(-8,7,2,"Scriptorium");Hall(-8,15,2,"Biblioteca de raíces");
                    Hall(0,15,2,"Claustro de savia");Hall(8,15,2,"Pilas de resina");Hall(8,7,2,"Patio del reloj");
                    Hall(0,25,2,"Puente del lamento");Hall(-7,25,2,"Aljibe");Hall(-7,32,2,"Oratorio");
                    Hall(0,32,2,"Muro del eco");Hall(7,32,2,"Archivo caído");
                    Link(0,1,2,3,4,5,6,1);Link(4,7,8,9,10,11);Link(7,10);
                    stations=new[]{3,6,9,10};break;
                case 2:
                    // Wandering trails cross between two uneven loops.
                    Hall(0,0,2,"Lindero");Hall(3,7,3,"Claro de la muda");Hall(-5,11,2,"Nido vacío");
                    Hall(-12,18,3,"Roble ahuecado");Hall(-6,26,2,"Poza del eco");Hall(3,21,3,"Encrucijada de seda");
                    Hall(12,16,3,"Raíces altas");Hall(12,7,2,"Campamento silente");Hall(17,25,2,"Nido de la lluvia");
                    Hall(11,32,3,"Jardín de las voces");Hall(0,32,2,"Remanso");Hall(-8,36,3,"Árbol de los ausentes");
                    Hall(-3,44,2,"Velo del bosque");Hall(6,41,2,"Salida del dosel");
                    Link(0,1,2,3,4,5,6,7,1);Link(6,8,9,10,4);Link(10,11,12,13,9);Link(5,10);
                    stations=new[]{3,7,11,13};break;
                case 3:
                    // Descending switchbacks. Each landing crosses the previous axis at a lower elevation.
                    Hall(0,0,2,"Boca del vivero");Hall(-8,0,1,"Celdas");Hall(-8,13,2,"Primer osario");
                    Hall(0,13,2,"Pozo de aire");Hall(9,13,2,"Capilla del polvo");Hall(9,18,1,"Desagüe");
                    Hall(9,26,2,"Fosa del coro");Hall(2,26,1,"Galería de urnas");Hall(-6,26,2,"Cripta del micelio");
                    Hall(-13,26,2,"Archivo funerario");Hall(-6,33,1,"Sumidero");Hall(-6,43,2,"Vivero sepultado");
                    Hall(2,43,2,"Cripta de las esporas");Hall(11,43,2,"Cisterna negra");Hall(11,51,2,"Umbral inferior");
                    Hall(2,51,1,"Ventiladero");
                    Link(0,1,2,3,4,5,6,7,8,9);Link(8,10,11,12,13,14,15,12);
                    stations=new[]{4,9,13,14};break;
                default:
                    // Processional nave, western cloister, eastern chapel and northern apse.
                    Hall(0,0,3,"Escalinata del juramento");Hall(0,9,2,"Nártex");Hall(0,19,4,"Crucero");
                    Hall(-9,19,2,"Galería del olvido");Hall(-17,19,3,"Jardín votivo");Hall(-17,28,2,"Relicario");
                    Hall(-9,28,2,"Coro de piedra");Hall(9,19,2,"Galería del recuerdo");Hall(18,19,3,"Altar de ceniza");
                    Hall(18,10,2,"Capilla de los nombres");Hall(9,10,2,"Pórtico oriental");
                    Hall(0,31,3,"Nave de los ecos");Hall(0,42,3,"Ábside");Hall(-9,42,2,"Sala de los testigos");
                    Hall(9,42,2,"Sacristía");Hall(0,53,4,"Corona del Santuario");
                    Link(0,1,2,3,4,5,6,3);Link(2,7,8,9,10,7);Link(2,11,12,13);Link(12,14);Link(12,15);
                    stations=new[]{5,9,12,15};break;
            }
        }
        void Hall(int x,int z,int r,string name){
            rooms.Add(new Vector2Int(x,z));titles.Add(name);
            for(int a=-r;a<=r;a++)for(int b=-r;b<=r;b++){
                if((dungeon==2||dungeon==4)&&a*a+b*b>r*r+1)continue;
                if(dungeon==3&&r==2&&Mathf.Abs(a)+Mathf.Abs(b)>3)continue;
                tiles.Add(new Vector2Int(x+a,z+b));
            }
        }
        void Link(params int[] ids){
            for(int j=1;j<ids.Length;j++){
                var a=rooms[ids[j-1]];var b=rooms[ids[j]];
                int steps=2*(Mathf.Abs(b.x-a.x)+Mathf.Abs(b.y-a.y));
                for(int i=0;i<=steps;i++){
                    float t=(float)i/steps;
                    Vector2 p=Vector2.Lerp(a,b,t);
                    if(dungeon==2)p+=Vector2.Perpendicular((Vector2)(b-a)).normalized*(Mathf.Sin(t*Mathf.PI)*1.65f);
                    var cell=Vector2Int.RoundToInt(p);
                    tiles.Add(cell);
                    if(dungeon==2||dungeon==4){
                        tiles.Add(cell+Vector2Int.right);tiles.Add(cell+Vector2Int.up);
                        if(dungeon==4)tiles.Add(cell+Vector2Int.left);
                    }
                    if(i%2==0)trail.Add(cell);
                }
            }
        }
    }
}
