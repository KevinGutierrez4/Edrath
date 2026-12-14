using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Edrath.Exploration;
using Edrath.Phase6;
using Edrath.Veldrath;

namespace Edrath.Atlas
{
    public sealed partial class AtlasPanel
    {
        bool fieldOpen;
        int filter,pinMode;
        static readonly string[] filters={"Todo","Oficios","Recolección","Cacerías","Descansos","Mis marcas"};
        static readonly string[] inks={"Destino","Peligro","Material","Secreto"};
        void MapKeys(){
            int places=Mathf.Clamp(Binding.Host.Actor.Session.ExploredTrades,0,15);
            status.text="F / "+Edrath.InputSystem.EdrathDeviceUsage.PadButton("leftShoulder")+" · Filtro: "+filters[filter]+"     G / "+Edrath.InputSystem.EdrathDeviceUsage.PadButton("rightShoulder")+" · Marca: "+inks[pinMode]+"     P / "+Edrath.InputSystem.EdrathDeviceUsage.PadButton("buttonWest")+" · Poner o quitar"+
                "\nMover: flechas / stick derecho    Zoom: rueda / gatillos    C: centrar"+(Binding.FieldZone==0?"    Parajes investigados: "+places+"/15 · "+Mathf.RoundToInt(places*100f/15)+"%":"");
        }
        readonly System.Collections.Generic.Dictionary<Vector2,int> stopsByPosition=new();
        readonly System.Collections.Generic.Dictionary<int,Vector2Int> stopIcons=new();
        int aimedStop=-1;
        public int AimedStop=>fieldOpen?aimedStop:-1;
        public bool ChooseMapStop()
        {
            return fieldOpen&&aimedStop>=0&&Binding.OpenWaypoints(aimedStop);
        }
        // Use the rendered icon, including its offset from the player, for both mouse and stick.
        public bool AimLocalMap(Vector2 screen)
        {
            if(!fieldOpen||!RectTransformUtility.RectangleContainsScreenPoint(pageRect,screen,Canvas.worldCamera)||
               !RectTransformUtility.ScreenPointToLocalPointInRectangle(pageRect,screen,Canvas.worldCamera,out var point))return false;
            cursor=centreXZ+(point-pageRect.rect.center)*Side/(pageRect.rect.height*scale);
            DrawField();return true;
        }
        public bool MapStopScreen(int slot,out Vector2 screen)
        {
            screen=default;
            if(!fieldOpen||!stopIcons.TryGetValue(slot,out var icon))return false;
            var pos=pageRect.rect.center+((Vector2)icon-new Vector2(384,192))*(pageRect.rect.height/Side);
            screen=RectTransformUtility.WorldToScreenPoint(Canvas.worldCamera,pageRect.TransformPoint(pos));return true;
        }
        RectTransform field;
        Texture2D fieldTexture;
        Text notes;
        Vector2 cursor;
        Color32[] ink;
        const int Side=384;
        float scale,fitScale;
        readonly System.Collections.Generic.Dictionary<string,string> tradeInfo=new();
        string legend,inspected;
        Vector2 startCentre;
        Vector2 centreXZ;
        int nearestCode;
        bool near;
        public void ShowField(bool value)
        {
            aimedStop=-1;fieldOpen=value&&Binding.FieldZone>=0;
            mapArea.Find("LegendEntry").gameObject.SetActive(!fieldOpen);
            for(int i=0;i<4;i++)Detail.Find("DungeonLink"+i).gameObject.SetActive(!fieldOpen);
            if(fieldOpen)descriptionViewport.offsetMin=new Vector2(18,18);
            if(!fieldOpen){chart=null;if(field!=null){Map.gameObject.SetActive(true);field.gameObject.SetActive(false);if(Opened)RefreshDetails();}return;}
            if(field==null)
            {
                field=Rect("Cuaderno de campo",Map.transform.parent,Map.rectTransform.anchorMin,Map.rectTransform.anchorMax,Map.rectTransform.offsetMin,Map.rectTransform.offsetMax);
                field.gameObject.AddComponent<Image>().color=new Color32(16,26,29,255);
                var clouds=Resources.Load<Texture2D>("UICinematic/Travel/Uncharted");
                if(clouds){
                    var veil=Rect("Bruma grabada",field,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
                    var crop=veil.gameObject.AddComponent<AspectRatioFitter>();
                    crop.aspectMode=AspectRatioFitter.AspectMode.FitInParent;crop.aspectRatio=2;
                    var print=veil.gameObject.AddComponent<RawImage>();print.texture=clouds;print.raycastTarget=false;
                }
                var page=Rect("Relieve",field,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
                var fit=page.gameObject.AddComponent<AspectRatioFitter>();fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;fit.aspectRatio=2;pageRect=page;
                fieldTexture=new Texture2D(Width,Side,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
                page.gameObject.AddComponent<RawImage>().texture=fieldTexture;
                ink=new Color32[Width*Side];
                notes=Label(Rect("Leyenda",field,Vector2.zero,Vector2.one,new Vector2(6,5),new Vector2(-6,-5)),"Rumbo","",15,Paper,TextAnchor.LowerCenter);
                notes.gameObject.AddComponent<Outline>();
            }
            Map.gameObject.SetActive(false);field.gameObject.SetActive(true);field.SetAsLastSibling();

            var pos=Binding.Host.Actor.transform.position;cursor=new Vector2(pos.x,pos.z);
            var bounds=new Bounds(pos,Vector3.zero);
            foreach(int code in session.Trail)if(ExplorationSession.Zone(code)==Binding.FieldZone)bounds.Encapsulate(ExplorationSession.CellPoint(code));
                tradeInfo.Clear();inspected=null;
            if(Binding.FieldZone==0){
                var survey=Binding.Host.Actor.GetComponent<VeldrathQuestWorld>();
                if(survey!=null&&survey.Ready)foreach(var site in survey.TradeMap()){
                    tradeInfo[site.name]=site.info;bounds.Encapsulate(new Vector3(site.point.x,pos.y,site.point.y));
                }
            }
            stopsByPosition.Clear();
            var network=Binding.Waypoints;
            if(network!=null)for(int i=0;i<5;i++){
                if(!network.MapStop(i,out var rest,out _))continue;
                stopsByPosition[new Vector2(rest.x,rest.z)]=i;bounds.Encapsulate(rest);
            }
            centreXZ=new Vector2(bounds.center.x,bounds.center.z);
            
            startCentre=centreXZ;
            scale=fitScale=288/Mathf.Max(Binding.FieldZone==0?52:21,bounds.size.x*.5f,bounds.size.z);
            heading.text="VELDRATH · MAPA LOCAL";
            subheading.text=Binding.FieldZone==0?"Bosque Marchito":Binding.PlayerLocationLabel;
            atlasSection.text="ORIENTACIÓN";atlasState.text="Norte arriba";
            SurveyMap(pos);
            Description.text="<b>REFERENCIAS</b>\n\n<color=#60EBFF>●</color>  Tu posición\n<color=#FFC35A>◆</color>  Bandera personal\n<color=#FF965B>▲</color>  Descanso\n\n" + (Binding.FieldZone==0?"Elegí un descanso con clic o apuntá y pulsá T / R3 para viajar. Los otros iconos muestran encargos.":"El suelo claro muestra los pasillos explorados.") + "\n\n" + (shops.Count==0?"Solo podés marcar suelo explorado.":string.Join("\n",System.Linq.Enumerable.Distinct(System.Linq.Enumerable.Select(shops,p=>p.name+" · "+(p.symbol=='H'?"yunque":p.symbol=='C'?"bolsa":p.symbol=='T'?"banco":p.symbol=='B'?"minijefe":p.symbol=='P'?"planta":p.symbol=='O'?"mineral":p.symbol=='R'?"savia":p.symbol=='F'?"recogido":p.symbol=='G'?"refugio":"portal"))))) + "\n\nP / "+Edrath.InputSystem.EdrathDeviceUsage.PadButton("buttonWest")+" · Marcar o quitar\nL / "+Edrath.InputSystem.EdrathDeviceUsage.PadButton("buttonNorth")+" · Volver al atlas";legend=Description.text;ReflowDescription();
            status.text="Mover: flechas o stick derecho    ·    Zoom: rueda, +/− o gatillos    ·    C: volver al personaje\nP / "+Edrath.InputSystem.EdrathDeviceUsage.PadButton("buttonWest")+" o clic: poner o retirar marca";

            DrawField();
        }
        void FieldAction(int n)
        {
            if(n<2)ZoomField(n==0?1.25f:.8f);
            else if(n==2){scale=fitScale;centreXZ=startCentre;cursor=centreXZ;}
            else {var p=Binding.Host.Actor.transform.position;cursor=centreXZ=new Vector2(p.x,p.z);}
            DrawField();
        }
        void ZoomField(float factor)
        {
            float nextScale=Mathf.Clamp(scale*factor,fitScale,Mathf.Max(24,fitScale));
            centreXZ=cursor-(cursor-centreXZ)*(scale/nextScale);
            scale=nextScale;
        }
        bool FieldInput()
        {
            var pad=Gamepad.current;var kb=Keyboard.current;
            if(Binding.FieldZone<0)return false;
            if(Binding.CanUseWaypoints&&(kb?.tKey.wasPressedThisFrame==true||pad?.rightStickButton.wasPressedThisFrame==true)){if(AimedStop<0||!ChooseMapStop())Binding.OpenWaypoints();return true;}

            if(!fieldOpen)return false;
            if(kb?.fKey.wasPressedThisFrame==true||pad?.leftShoulder.wasPressedThisFrame==true){
                filter=(filter+1)%filters.Length;DrawField();return true;
            }
            if(kb?.gKey.wasPressedThisFrame==true||pad?.rightShoulder.wasPressedThisFrame==true){
                pinMode=(pinMode+1)%inks.Length;DrawField();return true;
            }
            var move=pan.ReadValue<Vector2>();
            var mouse=Mouse.current;
            if(centre.WasPressedThisFrame()){FieldAction(3);return true;}
            float wheel=mouse!=null&&RectTransformUtility.RectangleContainsScreenPoint(pageRect,mouse.position.ReadValue(),Canvas.worldCamera)?Mathf.Sign(mouse.scroll.y.ReadValue())*Mathf.Min(1,Mathf.Abs(mouse.scroll.y.ReadValue())):0;
            float delta=zoom.ReadValue<float>()*Time.unscaledDeltaTime*1.8f+wheel*.22f;
            if(Mathf.Abs(delta)>.001f)ZoomField(Mathf.Exp(delta));
            bool click=mouse?.leftButton.wasPressedThisFrame==true&&AimLocalMap(mouse.position.ReadValue());
            if(click&&aimedStop>=0){ChooseMapStop();return true;}
            if(move.sqrMagnitude>.01f)cursor+=move*(135*Time.unscaledDeltaTime/scale);
            cursor=startCentre+Vector2.Max(-new Vector2(340,166)/fitScale,Vector2.Min(new Vector2(340,166)/fitScale,cursor-startCentre));
            centreXZ=cursor-Vector2.Max(-new Vector2(325,151)/scale,Vector2.Min(new Vector2(325,151)/scale,cursor-centreXZ));
            if(move.sqrMagnitude>.01f||click||Mathf.Abs(delta)>.001f)DrawField();
            if(inspected!=null&&click)return true;
            if(aimedStop<0&&near&&(click||kb?.pKey.wasPressedThisFrame==true||pad?.buttonWest.wasPressedThisFrame==true))
            {
                if(session.TogglePin(nearestCode,pinMode))DrawField();else notes.text="Máximo de 64 marcas. Retirá una para añadir otra.";
            }
            return true;
        }
        const int Width=Side*2;
        Color32[] chart;
        readonly System.Collections.Generic.List<Vector2> knownFires=new System.Collections.Generic.List<Vector2>();
        RectTransform pageRect;
        // Sample world geometry once on opening. No extra camera is kept active.
        readonly System.Collections.Generic.List<(Vector2 point,string name,char symbol)> shops=new();
        void SurveyMap(Vector3 origin)
        {
            int zone=Binding.FieldZone;
            var seen=new bool[Width*Side];
            var floor=new bool[seen.Length];
            chart=new Color32[seen.Length];
            Vector2 ToMap(float x,float z)=>(new Vector2(x,z)-startCentre)*fitScale+new Vector2(384,192);
            foreach(int code in session.Trail)
            {
                if(ExplorationSession.Zone(code)!=zone)continue;
                var p=ExplorationSession.CellPoint(code);
                var q=Vector2Int.RoundToInt(ToMap(p.x,p.z));
                int r=Mathf.CeilToInt(fitScale*1.45f);
                for(int y=-r;y<=r;y++)for(int x=-r;x<=r;x++)
                    if((uint)(q.x+x)<Width&&(uint)(q.y+y)<Side)seen[(q.y+y)*Width+q.x+x]=true;
            }
            shops.Clear();
            foreach(var service in Object.FindObjectsByType<InventoryWorldSource>())
            {
                if(!service.isActiveAndEnabled||service.gameObject.scene!=Binding.Host.gameObject.scene)continue;
                var kind=service.Kind;
                if(kind!=ResourceSourceKind.Merchant&&kind!=ResourceSourceKind.Blacksmith&&kind!=ResourceSourceKind.Workbench)continue;
                var pos=service.transform.position;
                foreach(int key in session.Trail)
                {
                    if(ExplorationSession.Zone(key)!=zone||(ExplorationSession.CellPoint(key)-pos).sqrMagnitude>9)continue;
                    bool smith=kind==ResourceSourceKind.Blacksmith,shop=kind==ResourceSourceKind.Merchant;
                    shops.Add((new Vector2(pos.x,pos.z),smith?"Herrería":shop?"Comercio":"Taller",smith?'H':shop?'C':'T'));
                    break;
                }
            }
            if(zone==0)for(int k=0;k<4;k++){
                var entry=Edrath.Core.VeldrathRegionalLocations.ExteriorXZ(k);
                foreach(int code in session.Trail){if(ExplorationSession.Zone(code)!=zone)continue;var foot=ExplorationSession.CellPoint(code);
                    if((new Vector2(foot.x,foot.z)-entry).sqrMagnitude<=36){shops.Add((entry,Edrath.Core.VeldrathRegionalLocations.DungeonName(k),'D'));break;}}}
            if(zone==0){
                var survey=UnityEngine.Object.FindAnyObjectByType<VeldrathQuestWorld>();
                if(survey!=null&&survey.Ready&&survey.gameObject.scene==Binding.Host.gameObject.scene){
                    foreach(var site in survey.TradeMap())shops.Add((site.point,site.name,site.symbol));
                    foreach(var hollow in survey.HollowWays){
                        if(hollow==null||!survey.Session.HasClaimed(VeldrathQuestWorld.HollowClaim(hollow)))continue;
                        shops.Add((new Vector2(hollow.position.x,hollow.position.z),hollow.name,'G'));
                    }
                }
            }
            shops.Sort((a,b)=>a.point.x!=b.point.x?a.point.x.CompareTo(b.point.x):a.point.y.CompareTo(b.point.y));
            knownFires.Clear();
            if(Binding.CanUseWaypoints)knownFires.AddRange(stopsByPosition.Keys);
            else foreach(var rest in Object.FindObjectsByType<Edrath.Persistence.RestPoint>())
            {
                if(rest.gameObject.scene!=Binding.Host.gameObject.scene)continue;
                var pos=rest.transform.position;
                foreach(int key in session.Trail)
                {
                    if(ExplorationSession.Zone(key)!=zone)continue;
                    if((ExplorationSession.CellPoint(key)-pos).sqrMagnitude>9)continue;
                    knownFires.Add(new Vector2(pos.x,pos.z));
                    break;
                }
            }
            var mesh=UnityEngine.AI.NavMesh.CalculateTriangulation();
            var v=new Vector2[mesh.vertices.Length];
            for(int i=0;i<v.Length;i++)v[i]=ToMap(mesh.vertices[i].x,mesh.vertices[i].z);
            for(int i=0;i<mesh.indices.Length;i+=3)
            {
                Vector2 a=v[mesh.indices[i]],b=v[mesh.indices[i+1]],c=v[mesh.indices[i+2]];
                var lo=Vector2.Max(Vector2.zero,Vector2.Min(a,Vector2.Min(b,c)));
                var hi=Vector2.Min(new Vector2(Width-1,Side-1),Vector2.Max(a,Vector2.Max(b,c)));
                if(lo.x>hi.x||lo.y>hi.y)continue;
                float Cross(Vector2 u,Vector2 w)=>u.x*w.y-u.y*w.x;
                float det=Cross(b-a,c-a);
                if(Mathf.Abs(det)<.00001f)continue;
                for(int y=(int)lo.y;y<=hi.y;y++)for(int x=(int)lo.x;x<=hi.x;x++)
                {
                    var p=new Vector2(x,y)-a;
                    float s=Cross(p,c-a)/det,t=Cross(b-a,p)/det;
                    if(s>=0&&t>=0&&s+t<=1)floor[y*Width+x]=true;
                }
            }
            // Close subpixel seams between triangles, preserving obstacle silhouettes.
            for(int i=Width+1;i<floor.Length-Width-1;i++)
                if(!floor[i]&&((floor[i-1]&&floor[i+1])||(floor[i-Width]&&floor[i+Width])))floor[i]=true;
            var view=zone==0?Landscape(origin):null;
            // Distance transform gives a continuous edge to the explored area.
            var distance=new int[seen.Length];
            for(int i=0;i<seen.Length;i++)distance[i]=seen[i]?0:4096;
            for(int sign=1;sign>=-1;sign-=2)
            for(int i=sign==1?0:seen.Length-1;(uint)i<seen.Length;i+=sign)
            {
                int row=i-sign*Width;
                if((uint)row<seen.Length)distance[i]=Mathf.Min(distance[i],distance[row]+10);
                if(i%Width!=(sign==1?0:Width-1))
                {
                    distance[i]=Mathf.Min(distance[i],distance[i-sign]+10);
                    if((uint)row<seen.Length)distance[i]=Mathf.Min(distance[i],distance[row-sign]+14);
                }
            }
            for(int i=0;i<chart.Length;i++)
            {
                int x=i%Width,y=i/Width;
                float grain=(((i*7919)^(i*37571>>9))&15)-7;
                float mist=Mathf.PerlinNoise(x*.023f,y*.023f);
                float dist=distance[i]/(10*fitScale);
                bool edge=x>0&&x<Width-1&&y>0&&y<Side-1&&
                    (floor[i-1]!=floor[i]||floor[i+1]!=floor[i]||floor[i+Width]!=floor[i]||floor[i-Width]!=floor[i]);
                float light=floor[i]?161:48;
                if(view!=null)
                {
                    var col=view[i];
                    bool path=col.r>col.g+4&&col.g>col.b+3;
                    light=path?221:Mathf.Clamp(97+(col.g-50)*.68f+mist*33,58,160);
                    if(!floor[i])light*=.55f;
                    if(path&&x>1&&y>1&&x<Width-2&&y<Side-2)
                    {
                        bool Verge(int j)=>view[j].r<=view[j].g+4;
                        if(Verge(i-2)||Verge(i+2)||Verge(i-Width*2)||Verge(i+Width*2))light=58;
                    }
                    if(x>0&&y>0)light-=Mathf.Min(60,Mathf.Abs(col.g-view[i-1].g)+Mathf.Abs(col.g-view[i-Width].g));
                }
                if(edge)light=floor[i]?(zone==0?130:230):14;
                if(!floor[i]&&(x+y)%6==0)light-=15;
                float tint=grain+mist*14;
                if(zone==0&&light<165&&floor[i]&&((int)(mist*19)==10||(int)(mist*19)==7))tint-=11;
                var paper=zone==0&&light<165?Color.Lerp(new Color32(21,40,38,255),new Color32(160,168,116,255),(light+tint-30)/166):
                    Color.Lerp(new Color32(25,43,41,255),new Color32(247,213,147,255),(light+tint)/255);
                float fog=Mathf.SmoothStep(0,1,(dist-(zone==0?21:0))/(zone==0?22:1.1f)+.23f*(mist-.5f));
                if(zone==0&&dist>0)paper=Color.Lerp(paper,new Color32(25,59,60,255),Mathf.Clamp01(dist/9)*.21f);
                var dark=Color.Lerp(new Color32(13,29,31,255),new Color32(44,64,58,255),mist+grain*.012f);
                dark.a=.14f;chart[i]=Color.Lerp(paper,dark,fog);
            }
            if(zone!=0)return;
            var land=Object.FindAnyObjectByType<VeldrathGround>();
            var network=land?.RegionalSurface?.RiverTerrain;
            void Mark(int x,int y,Color32 c)
            {
                if((uint)x<Width&&(uint)y<Side&&distance[y*Width+x]<35*fitScale)chart[y*Width+x]=c;
            }
            void Stroke(Vector3 from,Vector3 to,float radius,bool wood)
            {
                var aa=ToMap(from.x,from.z);var bb=ToMap(to.x,to.z);
                float w=Mathf.Clamp(radius*fitScale,1,40);
                int x0=Mathf.Max(0,Mathf.FloorToInt(Mathf.Min(aa.x,bb.x)-w)),x1=Mathf.Min(Width-1,Mathf.CeilToInt(Mathf.Max(aa.x,bb.x)+w));
                int y0=Mathf.Max(0,Mathf.FloorToInt(Mathf.Min(aa.y,bb.y)-w)),y1=Mathf.Min(Side-1,Mathf.CeilToInt(Mathf.Max(aa.y,bb.y)+w));
                var delta=bb-aa;
                for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++)
                {
                    var p=new Vector2(x,y)-aa;
                    float s=Vector2.Dot(p,delta)/Mathf.Max(.001f,delta.sqrMagnitude);
                    float gap=(p-delta*Mathf.Clamp01(s)).magnitude;
                    if(gap>w)continue;
                    Mark(x,y,wood?(gap>w-.9f||Mathf.FloorToInt(s*delta.magnitude)%4==0?new Color32(79,46,29,255):new Color32(232,177,104,255)):
                        gap>w-.9f?new Color32(123,192,174,255):new Color32(34,99,112,255));
                }
            }
            if(network!=null)
            {
                foreach(var arm in network.Arms)for(int k=1;k<arm.Points.Length;k++)Stroke(arm.Points[k-1],arm.Points[k],network.WaterHalfWidth,false);
                foreach(var bridge in network.Bridges)for(int k=1;k<bridge.Left.Length;k++)
                    Stroke((bridge.Left[k-1]+bridge.Right[k-1])*.5f,(bridge.Left[k]+bridge.Right[k])*.5f,bridge.Width*.5f,true);
            }
            var village=Resources.Load<VeldrathSettlementContent>("F9Settlements");
            if(village!=null)foreach(var home in village.Buildings)
            {
                var at=Vector2Int.RoundToInt(ToMap(home.Position.x,home.Position.z));
                float angle=home.Yaw*Mathf.Deg2Rad,cos=Mathf.Cos(angle),sin=Mathf.Sin(angle);
                int size=Mathf.Clamp(Mathf.CeilToInt(home.Size.magnitude*fitScale*.5f),3,60);
                for(int y=-size;y<=size;y++)for(int x=-size;x<=size;x++)
                {
                    float dx=x*cos-y*sin,dy=x*sin+y*cos;
                    float edgeRoof=Mathf.Min(Mathf.Max(2,home.Size.x*fitScale*.5f)-Mathf.Abs(dx),Mathf.Max(2,home.Size.y*fitScale*.5f)-Mathf.Abs(dy));
                    if(edgeRoof>=0)Mark(at.x+x,at.y+y,edgeRoof<1?new Color32(41,29,23,255):dy<0?new Color32(130,70,52,255):new Color32(217,143,87,255));
                }
            }
            var rocks=new System.Collections.Generic.List<Vector2Int>();
            var woods=new System.Collections.Generic.List<Vector2Int>();
            foreach(var hit in Physics.OverlapBox(new Vector3(startCentre.x,origin.y,startCentre.y),new Vector3(384/fitScale,55,192/fitScale),Quaternion.identity,~0,QueryTriggerInteraction.Ignore))
            {
                string label=hit.name;
                bool stone=label.StartsWith("MossRock_");
                if(!stone&&!label.StartsWith("Trunk_")&&!label.StartsWith("BillboardTrunk_")&&!label.StartsWith("TwistedTree")&&!label.StartsWith("WitheredTree")&&!label.StartsWith("DryTree"))continue;
                var pos=hit.bounds.center;
                var q=Vector2Int.RoundToInt(ToMap(pos.x,pos.z));
                if((uint)q.x<Width&&(uint)q.y<Side&&distance[q.y*Width+q.x]<370*fitScale)(stone?rocks:woods).Add(q);
            }
            foreach(var q in rocks)
            {
                int h=Mathf.Clamp(Mathf.RoundToInt(fitScale*1.6f),3,11);
                for(int y=-h/2;y<=h;y++)
                for(int x=-h;x<=h;x++)
                {
                    if((uint)(q.x+x)>=Width||(uint)(q.y+y)>=Side)continue;
                    int edge=h-Mathf.Abs(x)-Mathf.Max(0,y)/2;
                    if(edge<0)continue;
                    var color=edge==0||y==-h/2||y==h?new Color32(36,43,34,255):
                        x<y/2?new Color32(173,169,131,255):new Color32(94,107,94,255);
                    int i=(q.y+y)*Width+q.x+x;chart[i]=Color.Lerp(chart[i],color,Mathf.Clamp01((37-distance[i]/(10*fitScale))/14));
                }
            }
            woods.Sort((a,b)=>b.y.CompareTo(a.y));
            foreach(var q in woods)
            {
                int seed=q.x*713+q.y*399;
                int size=Mathf.Clamp(Mathf.RoundToInt(fitScale*2.3f),3,11)+seed%3;
                float opacity=Mathf.Clamp01((37-distance[q.y*Width+q.x]/(10*fitScale))/14);
                void Dot(int x,int y,Color32 tone)
                {
                    if((uint)x>=Width||(uint)y>=Side)return;
                    int i=y*Width+x;
                    chart[i]=Color.Lerp(chart[i],tone,opacity);
                }
                var inkTone=new Color32(24,38,30,255);
                for(int y=-4;y<size;y++)for(int x=-1;x<=1;x++)Dot(q.x+x,q.y+y,inkTone);
                for(int layer=2;layer>=0;layer--)
                for(int row=0;row<=size;row++)
                {
                    int half=1+row*(5-layer)/6;
                    for(int x=-half;x<=half;x++)
                    {
                        int y=q.y+size+layer*size/2-row+Mathf.Abs(x)/4;
                        var tone=x==-half||x==half||row==size?inkTone:
                            x<0?new Color32(134,155,97,255):new Color32(56,86,60,255);
                        Dot(q.x+x,y,tone);
                    }
                }
            }
        }
        Color32[] Landscape(Vector3 origin)
        {
            var go=new GameObject("Vista de Veldrath",typeof(Camera));
            var cam=go.GetComponent<Camera>();
            cam.enabled=false;cam.orthographic=true;cam.orthographicSize=192/fitScale;
            cam.aspect=2;cam.nearClipPlane=.1f;cam.farClipPlane=180;
            cam.transform.SetPositionAndRotation(new Vector3(startCentre.x,origin.y+45,startCentre.y),Quaternion.Euler(90,0,0));
            cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.black;
            cam.cullingMask=Camera.main!=null?Camera.main.cullingMask:Physics.DefaultRaycastLayers;
            cam.cullingMask&=~(1<<5);cam.useOcclusionCulling=false;
            var old=RenderTexture.active;
            var rt=RenderTexture.GetTemporary(Width,Side,24,RenderTextureFormat.ARGB32);
            bool fog=RenderSettings.fog;
            try
            {
                RenderSettings.fog=false;cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
                fieldTexture.ReadPixels(new Rect(0,0,Width,Side),0,0,false);
                return fieldTexture.GetPixels32();
            }
            finally
            {
                RenderSettings.fog=fog;cam.targetTexture=null;RenderTexture.active=old;
                RenderTexture.ReleaseTemporary(rt);Destroy(go);
            }
        }
        readonly System.Collections.Generic.List<Vector2Int> serviceIcons=new();
        static void Stamp(char kind,Vector2Int q,System.Action<int,int,Color32> dot)
        {
            Color32 ink=new Color32(11,23,24,255),light=new Color32(255,238,185,255);
            for(int y=-11;y<=11;y++)for(int x=-11;x<=11;x++)
            {
                int d=Mathf.Abs(x),r=x*x+y*y;
                if(r>119)continue;
                bool fill=kind switch{
                    'B'=>y>=-5&&y<=5&&d<=7-Mathf.Abs(y)/2&&!(y>=-1&&y<=1&&d>=2&&d<=4)&&!(y<=-4&&d%2==1)||y>4&&d>=4&&d<=6&&y<=d+2,
                    'O'=>d+Mathf.Abs(y)<8&&x!=0,
                    'R'=>x*x+(y+2)*(y+2)<27||y>0&&d<=5-y*2/3,
                    'P'=>d==0&&y>=-7&&y<=5||d>0&&d<=6&&Mathf.Abs(y-d+(x<0?3:0))<=Mathf.Min(d,7-d),
                    'F'=>x>=-6&&x<=7&&Mathf.Abs(y-(Mathf.Abs(x+2)-4))<=1,
                    'G'=>y>=-5&&y<=7&&d<=8-Mathf.Max(0,y+2)*2/3&&(y>=3-d||d>4),
                    'C'=>y>=-6&&y<=3&&d<=6-Mathf.Abs(y+2)/2||y>=5&&y<=7&&d<=y-3,
                    'H'=>y>=1&&y<=5&&x>=-7+(5-y)&&x<=7||y<1&&y>=-5&&d<=2+Mathf.Max(0,-y-2),
                    'T'=>y>=1&&y<=3&&d<=7||d>=4&&d<=5&&y>=-6&&y<1||y==-3&&d<=4,
                    _=>d<=7&&y>=-7&&y<=7-d/2&&(d>=4||y>=4-d/2)};
                var colour=kind=='B'?new Color32(248,100,98,255):kind=='O'?new Color32(174,198,255,255):kind=='R'?new Color32(253,202,92,255):kind=='F'?new Color32(129,152,145,255):kind=='C'?new Color32(238,160,71,255):kind=='D'?new Color32(214,146,233,255):kind=='H'?new Color32(167,202,232,255):new Color32(140,225,166,255);
                dot(q.x+x,q.y+y,r>=101?light:fill?(y==3||x==-4?light:colour):ink);
            }
        }
        void DrawField()
        {
            var origin=Binding.Host.Actor.transform.position;
            int zone=Binding.FieldZone;
            float best=Mathf.Min(2.5f,Mathf.Max(1.6f,12/scale));near=false;
            Vector2 offset=(centreXZ-startCentre)*fitScale;
            for(int i=0;i<ink.Length;i++)
            {
                int x=i%Width,y=i/Width;
                int u=Mathf.RoundToInt(384+offset.x+(x-384)*fitScale/scale);
                int v=Mathf.RoundToInt(192+offset.y+(y-192)*fitScale/scale);
                ink[i]=(uint)u<Width&&(uint)v<Side?chart[v*Width+u]:new Color32(15,28,29,36);
            }
            void Pixel(int x,int y,Color32 c){if((uint)x<Width&&(uint)y<Side)ink[y*Width+x]=c;}
            Vector2Int At(Vector2 p)=>Vector2Int.RoundToInt((p-centreXZ)*scale)+new Vector2Int(384,192);
            var shade=new Color32(10,23,23,255);
            var white=new Color32(255,249,209,255);
            var amber=new Color32(255,169,54,255);
            foreach(int code in session.Trail)
            {
                if(ExplorationSession.Zone(code)!=zone)continue;
                var p=ExplorationSession.CellPoint(code);
                float gap=(cursor-new Vector2(p.x,p.z)).magnitude;
                if(gap<best){near=true;best=gap;nearestCode=code;}
            }
            // Compass and scale share the same coordinates as the terrain raster.
            for(int y=-21;y<=21;y++)for(int x=-21;x<=21;x++)
            {
                int r=x*x+y*y;
                if(r>=249&&r<=277)Pixel(42+x,Side-42+y,amber);
                if(Mathf.Abs(x)*4+Mathf.Abs(y)<=21||Mathf.Abs(x)+Mathf.Abs(y)*4<=15)
                    Pixel(42+x,Side-42+y,y>0?white:amber);
            }
            int metres=scale>=15?2:scale>=6?5:scale>=2?10:scale>=1?25:50;
            int span=Mathf.RoundToInt(metres*scale);
            for(int x=0;x<=span;x++)for(int y=0;y<((x==0||x==span||x==span/2)?8:3);y++)
                Pixel(24+x,31+y,x<span/2?white:amber);
            atlasState.text="Escala · "+metres+" m";
            MapKeys();string focus=null;float closest=19*19;
            serviceIcons.Clear();
            foreach(var service in shops)
            {
                if(filter!=0&&(filter==1?"HCT".IndexOf(service.symbol)<0:filter==2?"PORF".IndexOf(service.symbol)<0:filter==3?service.symbol!='B':true))continue;
                var anchor=At(service.point);
                var q=anchor;
                if(anchor.x<0||anchor.x>=Width||anchor.y<0||anchor.y>=Side)continue;
                bool Free(Vector2Int spot)
                {
                    if(spot.x<12||spot.x>=Width-12||spot.y<12||spot.y>=Side-12)return false;
                    if((spot-At(new Vector2(origin.x,origin.z))).sqrMagnitude<625)return false;
                    foreach(var rest in knownFires){
                        var r=At(rest);
                        if((r-At(new Vector2(origin.x,origin.z))).sqrMagnitude<1024)r+=new Vector2Int(26,13);
                        if((spot-r-new Vector2Int(0,10)).sqrMagnitude<625)return false;
                    }
                    foreach(var old in serviceIcons)if((spot-old).sqrMagnitude<576)return false;
                    return true;
                }
                for(int k=0;k<24&&!Free(q);k++)
                {
                    float angle=k*Mathf.PI*.25f;
                    q=anchor+Vector2Int.RoundToInt(new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*(27+24*(k/8)));
                }
                serviceIcons.Add(q);
                if(anchor!=q)for(int i=0;i<80;i++)
                {
                    var link=Vector2Int.RoundToInt(Vector2.Lerp(anchor,q,i/80f));
                    bool under=false;
                    foreach(var old in serviceIcons)if((link-old).sqrMagnitude<=108){under=true;break;}
                    if(!under)Pixel(link.x,link.y,white);
                }
                float gap=Mathf.Min((At(cursor)-q).sqrMagnitude,(At(cursor)-anchor).sqrMagnitude);
                if(gap<closest){closest=gap;atlasState.text=service.name;focus=tradeInfo.ContainsKey(service.name)?service.name:null;}
                Stamp(service.symbol,q,Pixel);
            }
            int lastStop=aimedStop;aimedStop=-1;stopIcons.Clear();
            if(filter==0||filter==4)foreach(var pair in stopsByPosition){
                var q=At(pair.Key);
                if((q-At(new Vector2(origin.x,origin.z))).sqrMagnitude<1024)q+=new Vector2Int(26,13);
                q.y+=10;
                if(q.x<0||q.x>=Width||q.y<0||q.y>=Side)continue;
                stopIcons[pair.Value]=q;
                if((At(cursor)-q).sqrMagnitude<=14*14)aimedStop=pair.Value;
            }
            if(aimedStop>=0&&Binding.Waypoints.MapStop(aimedStop,out var stop,out var label)){
                inspected=null;atlasState.text="Descanso";
                if(lastStop!=aimedStop){
                    float distance=Vector3.Distance(origin,stop);
                    Description.text="<b>"+label+"</b>\n\n"+(distance<=2.2f?"Ya estás en este descanso.":Mathf.RoundToInt(distance)+" m de vos\n\nClic o T / R3 para elegir este destino.\n\nConfirmá el viaje en el siguiente paso.");
                    ReflowDescription();
                }
            }
            else if(inspected!=focus||lastStop>=0){
                inspected=focus;
                Description.text=focus==null?legend:"<b>"+focus+"</b>\n\n"+tradeInfo[focus]+"\n\nDiario · Oficios\n\nMové el cursor fuera del icono para volver a las referencias.";
                ReflowDescription();
            }
            if(filter==0||filter==4)foreach(var fire in knownFires)
            {
                var q=At(fire);
                if((q-At(new Vector2(origin.x,origin.z))).sqrMagnitude<1024)
                {
                    for(int i=0;i<26;i++)Pixel(q.x+i,q.y+i/2,white);
                    q+=new Vector2Int(26,13);
                }
                if(stopsByPosition.TryGetValue(fire,out var slot)&&slot==aimedStop)
                    for(int y=-16;y<=16;y++)for(int x=-16;x<=16;x++){
                        int r=x*x+y*y;if(r>=188&&r<=249)Pixel(q.x+x,q.y+10+y,amber);
                    }
                for(int y=0;y<=22;y++)for(int x=-12;x<=12;x++)
                {
                    int w=(22-y)/2;
                    if(Mathf.Abs(x)>w)continue;
                    Pixel(q.x+x,q.y+y,y<2||Mathf.Abs(x)>=w-1?shade:y<6?white:new Color32(255,127,57,255));
                }
            }
            foreach(int key in session.Pins)if(ExplorationSession.Zone(key)==zone)
            {
                var p=ExplorationSession.CellPoint(key);var q=At(new Vector2(p.x,p.z));
                int style=session.PinStyle(key);
                if(style!=0){
                    var tone=style==1?new Color32(255,93,78,255):style==2?new Color32(116,245,143,255):new Color32(215,149,255,255);
                    for(int y=-12;y<=12;y++)for(int x=-12;x<=12;x++){
                        int ax=Mathf.Abs(x),ay=Mathf.Abs(y);
                        if(style==1?ax+ay<=12:style==2?x*x+y*y<=121:ax*ay<=17&&ax+ay<=12)
                            Pixel(q.x+x,q.y+y+12,(style==1?ax<2&&y<6&&y!=-3:ax+ay<4)?shade:tone);
                    }
                    continue;
                }
                for(int y=0;y<27;y++)for(int x=-2;x<17;x++)
                {
                    if(Mathf.Abs(x)<=2)Pixel(q.x+x,q.y+y,Mathf.Abs(x)==2?shade:white);
                    else if(y>=14+x/3&&y<=26-x/3)Pixel(q.x+x,q.y+y,y==14+x/3||y==26-x/3?shade:amber);
                }
            }
            var hero=At(new Vector2(origin.x,origin.z));var aim=At(cursor);
            for(int y=-16;y<=16;y++)for(int x=-16;x<=16;x++)
            {
                int r=x*x+y*y;
                if(r<=118)Pixel(hero.x+x,hero.y+y,r>80?shade:r>56?white:new Color32(0,194,223,255));
                if(r>=156&&r<=255&&Mathf.Min(Mathf.Abs(x),Mathf.Abs(y))>4)
                    Pixel(aim.x+x,aim.y+y,r<184||r>223?shade:white);
            }
            fieldTexture.SetPixels32(ink);fieldTexture.Apply(false);
            if(aimedStop>=0&&Binding.Waypoints.MapStop(aimedStop,out var destination,out var restName)){
                notes.text=restName+"   ·   "+Mathf.RoundToInt(Vector3.Distance(origin,destination))+" m   ·   Descanso activo";
                return;
            }
            notes.text="×"+(scale/fitScale).ToString("F1")+"   ·   Norte arriba   ·   "+Mathf.RoundToInt(Vector2.Distance(cursor,new Vector2(origin.x,origin.z)))+" m de vos   ·   "+(near?"Altura "+ExplorationSession.CellPoint(nearestCode).y+" m":"Sin explorar");
        }
    }
}
