using UnityEngine;
using UnityEngine.UI;

namespace Edrath.UI
{
    // Shared resources. Keep original catalogue IDs and fall back for untouched items.
    public static class InkboundArt
    {
        static readonly System.Collections.Generic.Dictionary<string,Sprite> badges=new();
        static readonly string[] designs={
            ".##....##./#**#..#**#/##+*##*+##/.#*++++*#./.#++**++#./.#*+@@+*#./.#++**++#./.#*++++*#./..#****#../...####...",
            "....##..../..##**##../.#**++**#./#*++@@+++#/#+**++**+#/#++####++#/#*#....#*#/#*#.##.#*#/.##.##.##./....##....",
            "..##.#.#../.#**#*#*#./.#*+*+*+#./.#*+++++#./#*++@@++#./#*++++++#./.#*+++##../..#**+#.../..#@@@#.../..#####...",
            ".########./.#**@@++#./.#+++*++#./.#*+##++#./#*++##*++#/#@@+#.*@@#/#*++#.#++#/#*+#..#++#/.##....##.",
            "..####..../..#*+#.##./..#@@#.*#./..#++#.@#./..#*++##*#/.#*+++##+#/#*+++#####/#####..#.#",
            "...####.../..#*@@+#../.#**@@++#./#*+#**#++#/#*#....#+#/#*#....#+#/#*#....#+#/.#*#..#+#./..#****#../...####...",
            ".#......#./..#....#../...#..#.../....##..../..##**##../.#*+@@++#./.#*@@@@+#./..#+@@+#../...#**#.../....##....",
            ".....#..../...##*#.../..#**@+#../.#*@@@+#../.#*@@+++#./#*@@+++++#/#*++++++#./.#*+++##../..####...."
        };
        static Sprite Badge(string id)
        {
            int slot=Inventory.ForestSmith.Slot(id);
            int tier=(int)Inventory.ItemCatalogue.Get(id).Rarity;
            string key=slot<0||id=="forge.oath"?id:slot+"."+tier;
            if(badges.TryGetValue(key,out var old)&&old!=null)return old;
            var tex=new Texture2D(12,12,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            tex.SetPixels(new Color[144]);
            Color gem=slot<0?Color.HSVToRGB((System.Array.IndexOf(Inventory.ForestSmith.Parts,id.Substring(7))*.18f+.06f)%1,.61f,1):new Color[]{Color.gray,Color.green,Color.cyan,new Color(.85f,.39f,1f),new Color(1,.68f,.21f),new Color(1,.23f,.63f)}[tier];
            var rows=(id switch {
                "trophy.fang"=>"..####..../.#***@#.../.#**@@#.../..#*@#..../..#*@#..../..#@#...../.#@#....../.# #....../.#......../..........",
                "trophy.thorn"=>".......##./.....##@#./..#.##@#../..##*@#.../...#@###../..#*@#..../.##@###.../.#@#....../.#......../..........",
                "trophy.shield"=>"...####.../.##***@##./#**@@@  @#/#*@@  @@@#/#*@ @@ @ #/.#@@@ @ #./..#@@  #../...#  #.../....##..../..........",
                "trophy.ash"=>"....##..../..##@@##../.#**@@@ #./..#### #../...#@@#.../..#**@@#../.#@@**@ #./..##@@##../....##..../..........",
                "trophy.husk"=>"...###..../..#*@ #.../.#**@@ #../.#*@@  #../.#@  ###../#* ##@@ #./#@@@  @@@#/..###@##../....##..../..........",
                "forge.oath"=>"..#..#..#./..#@@@##../..#*@*#.../.###@###../.#*....@#./#*......@#/#@...... #/.#@.... #./..######../..........",
                _=>designs[slot<0?7:slot]
            }).Split('/');
            for(int y=0;y<rows.Length;y++)for(int x=0;x<rows[y].Length;x++){
                char c=rows[y][x];if(c=='.')continue;
                Color pigment=c=='#'?new Color(.075f,.06f,.1f):c=='@'?gem:c=='*'?Color.Lerp(Color.white,gem,.32f):Color.Lerp(new Color(.33f,.29f,.27f),gem,.27f);
                tex.SetPixel(x+1,10-y,pigment);
            }
            if(slot>=0&&tier>0)for(int n=0;n<tier;n++)tex.SetPixel(6-tier+2*n,0,gem);
            tex.Apply(false,true);
            return badges[key]=Sprite.Create(tex,new Rect(0,0,12,12),new Vector2(.5f,.5f),12,0,SpriteMeshType.FullRect);
        }
        public static Sprite Item(string id)
        {
            if(Inventory.ForestSmith.Special(id)||Inventory.ForestSmith.Supply(id))return Badge(id);
            if(id.StartsWith("weapon.")||id.StartsWith("potion.")){
                var art=Resources.Load<Sprite>("Inkbound/"+id);
                if(art!=null)return art;
            }
            return Resources.Load<Sprite>("InventoryIconsR2/"+id)??Resources.Load<Sprite>("InventoryIcons/"+id);
        }

        public static void Paint(Image image,string key,Color tint)
        {
            image.sprite=Resources.Load<Sprite>("Inkbound/"+key);
            image.color=tint;
            image.raycastTarget=false;
        }

        public static Image Wash(RectTransform r,string key,Color tint)
        {
            var image=r.gameObject.AddComponent<Image>();
            Paint(image,key,tint);return image;
        }

        public static void ReadingSurface(RectTransform panel)
        {
            var face=panel.gameObject.AddComponent<Image>();
            Paint(face,"Vesper",Color.white);
            face.raycastTarget=true;
        }

        public static void Style(Canvas canvas)
        {
            foreach(var frame in canvas.GetComponentsInChildren<EdrathFrame>(true))
            {
                if(frame.name=="PausePanel"){
                    frame.Paper("Folio");frame.Fill=new Color(1,1,1,.87f);continue;
                }
                if(frame.name=="InventoryCarvedBorder"){
                    frame.Paper("Nocturne");frame.Fill=Color.white;continue;
                }
                if(frame.name=="ItemInspector"){frame.enabled=false;continue;}
                if(frame.name=="OptionsReadingField"||frame.name=="ConfirmExit"||frame.name=="ConfirmationBorder"){
                    frame.Paper("Vesper");frame.Fill=Color.white;continue;
                }
                bool button=frame.GetComponentInParent<Button>(true)!=null;
                frame.Paper(button?"Wash":"Hide");
                if(!button&&frame.Fill.a>0)frame.Fill=EdrathUiTheme.Hex(0x19242B,.99f);
            }
        }
    }
}
