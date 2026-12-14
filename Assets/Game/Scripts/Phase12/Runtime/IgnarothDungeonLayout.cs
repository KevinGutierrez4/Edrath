using System;
using UnityEngine;

namespace Edrath.Ignaroth
{
    public static class IgnarothDungeonLayout
    {
        public const float Cell = 4;
        public readonly struct Room
        {
            public readonly string Name;
            public readonly Rect Bounds;
            public Vector3 Centre => new Vector3(Bounds.center.x, 0, Bounds.center.y);
            public Room(string name, float x, float z, float width, float depth)
            { Name = name; Bounds = new Rect(x-width/2, z-depth/2, width, depth); }
        }

        public static readonly Room[][] Rooms =
        {
            new[] {
                new Room("Descenso de los mineros",0,0,16,16),
                new Room("Distribuidor de vagonetas",0,24,24,20),
                new Room("Bolsa de gas occidental",-24,44,24,24),
                new Room("Camara de ventilacion",24,48,24,24),
                new Room("Frente de carbon vivo",-24,80,24,20),
                new Room("Galeria del compresor",12,92,24,20),
                new Room("Camara del Capataz",0,124,36,28) },
            new[] {
                new Room("Barbacana",0,0,20,16),new Room("Paso fortificado",0,24,16,24),
                new Room("Patio de soldados petrificados",0,52,40,32),
                new Room("Baluarte occidental",-36,52,20,24),new Room("Baluarte oriental",36,52,20,24),
                new Room("Ronda alta occidental",-24,88,20,20),new Room("Ronda alta oriental",24,88,20,20),
                new Room("Patio del Centinela",0,120,36,28) },
            new[] {
                new Room("Recepcion de mineral",0,0,20,16),new Room("Clasificacion",0,24,36,20),
                new Room("Nave de hornos",-32,44,24,24),new Room("Nave de colada",32,44,24,24),
                new Room("Cruce de energia",0,72,40,24),new Room("Yunque occidental",-32,92,24,24),
                new Room("Yunque oriental",32,92,24,24),new Room("Nave de la Dama de la Brasa",0,124,44,28) },
            new[] {
                new Room("Umbral del sello",0,0,20,16),new Room("Puente sobre el nucleo",0,24,12,24),
                new Room("Distribuidor central",0,60,24,24),new Room("Conducto occidental",-40,64,24,24),
                new Room("Conducto oriental",40,64,24,24),new Room("Conducto superior",0,104,24,20),
                new Room("Arco occidental",-36,100,20,20),new Room("Arco oriental",36,100,20,20),
                new Room("Camara de Azhakar",0,140,44,32) }
        };
        public static readonly Vector2Int[][] Links =
        {
            new[]{new Vector2Int(0,1),new Vector2Int(1,2),new Vector2Int(1,3),new Vector2Int(2,4),new Vector2Int(4,5),new Vector2Int(3,5),new Vector2Int(5,6)},
            new[]{new Vector2Int(0,1),new Vector2Int(1,2),new Vector2Int(2,3),new Vector2Int(2,4),new Vector2Int(3,5),new Vector2Int(4,6),new Vector2Int(5,7),new Vector2Int(6,7)},
            new[]{new Vector2Int(0,1),new Vector2Int(1,2),new Vector2Int(1,3),new Vector2Int(2,4),new Vector2Int(3,4),new Vector2Int(4,5),new Vector2Int(4,6),new Vector2Int(5,7),new Vector2Int(6,7)},
            new[]{new Vector2Int(0,1),new Vector2Int(1,2),new Vector2Int(2,3),new Vector2Int(2,4),new Vector2Int(3,6),new Vector2Int(4,7),new Vector2Int(6,5),new Vector2Int(7,5),new Vector2Int(5,8)}
        };
        static readonly int[,] Stations = {{2,3,5},{3,4,6},{2,6,4},{3,4,5}};
        public static Vector3 Origin(int id) => new Vector3(14000+id*600,0,0);
        public static Vector3 Entry(int id) => Origin(id)+Ground(id,Vector3.zero)+Vector3.up*.06f;
        public static Vector3 Station(int id,int station) => Ground(id,Rooms[id][Stations[id,station]].Centre);
        public static Vector3 Source(int id) => Ground(id,Rooms[id][1].Centre+Vector3.left*6);
        public static Vector3 Ground(int id,Vector3 p) { p.y=Height(id,p.x,p.z);return p; }
        public static float Height(int id,float x,float z)
        {
            switch(id)
            {
                case 0:return 2*Mathf.SmoothStep(0,1,Mathf.InverseLerp(36,64,z));
                case 1:return 4*Mathf.SmoothStep(0,1,Mathf.InverseLerp(30,62,z));
                case 2:return 1.6f*Mathf.Sin(x*.025f);
                case 3:return 3*Mathf.SmoothStep(0,1,Mathf.InverseLerp(28,60,z));
                default:throw new ArgumentOutOfRangeException(nameof(id));
            }
        }
        public static bool Contains(int id,Vector2 p)
        {
            foreach(var room in Rooms[id]) if(room.Bounds.Contains(p)) return true;
            foreach(var link in Links[id])
            {
                var a=Rooms[id][link.x].Bounds.center;
                var d=Rooms[id][link.y].Bounds.center-a;
                var nearest=a+d*Mathf.Clamp01(Vector2.Dot(p-a,d)/d.sqrMagnitude);
                if(Vector2.Distance(p,nearest)<=5.7f) return true;
            }
            return false;
        }
        public static int StationRoom(int id,int station) => Stations[id,station];
    }
}
