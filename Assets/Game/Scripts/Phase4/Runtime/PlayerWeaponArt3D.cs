using Edrath.Character;
using Edrath.Weapons;
using UnityEngine;
using UnityEngine.Rendering;

namespace Edrath.Enemies
{
    // Weapon visuals sample the committed action and the world's existing projectile instances.
    [DefaultExecutionOrder(410), DisallowMultipleComponent]
    public sealed class PlayerWeaponArt3D : MonoBehaviour
    {
        struct Flight
        {
            public Transform view;
            public WeaponKind kind;
            public WeaponMove move;
            public Vector3 origin, direction;
            public ulong id;
            public bool fire;
        }

        struct Spark
        {
            public bool active;
            public WeaponKind kind;
            public WeaponMove move;
            public Vector3 point, axis;
            public float began, burstRadius;public bool critical;
            public Edrath.Inventory.ItemEffect spell;
        }

        readonly Flight[] flights = new Flight[32];
        readonly Spark[] sparks = new Spark[12];
        MaterialPropertyBlock properties;
        WeaponCombat combat;
        CharacterVitals vitals;
        WeaponHandSockets hands;
        Mesh mesh;
        MeshRenderer surface;
        EnemyAbilityGeometry3D geometry;
        float releaseTime, duration, reach, arc;
        WeaponKind kind;
        WeaponMove move;
        Vector3 forward, trapPoint;
        int combo, nextSpark;
        bool releasing, connected;
        public int VertexCount => surface != null && surface.enabled ? mesh.vertexCount : 0;
        public bool Overflowed => geometry != null && geometry.Overflowed;

        void Awake()
        {
            combat = GetComponent<WeaponCombat>();
            vitals = GetComponent<CharacterVitals>();
            hands = GetComponent<WeaponHandSockets>();
            var material = Resources.Load<Material>("EnemyAttackArt_v001/Filament");
            if (combat == null || material == null) { enabled = false; return; }
            var child = new GameObject("Weapon strokes and flight");
            child.layer = gameObject.layer;
            child.transform.SetParent(transform, false);
            mesh = new Mesh { name = "Player weapon volume" };
            mesh.MarkDynamic();
            properties = new MaterialPropertyBlock();
            child.AddComponent<MeshFilter>().sharedMesh = mesh;
            surface = child.AddComponent<MeshRenderer>();
            surface.sharedMaterials = new[] { material, material };
            surface.shadowCastingMode = ShadowCastingMode.Off;
            surface.receiveShadows = false;
            surface.enabled = false;
            geometry = new EnemyAbilityGeometry3D(transform);
        }

        void OnEnable()
        {
            if (mesh == null) return;
            combat.AttackReleased += Release;
            combat.World.ProjectileVisualChanged += Projectile;
            combat.World.Offered += Contact;
            combat.World.BurstResolved += Burst;
            combat.World.SurfaceImpacted += Wall;
            combat.World.TransientsCleared += Clear;
            combat.World.SourceCancelled += Cancel;
            vitals.Died += Clear;
            connected = true;
        }

        void OnDisable()
        {
            if (!connected) return;
            combat.AttackReleased -= Release;
            combat.World.ProjectileVisualChanged -= Projectile;
            combat.World.Offered -= Contact;
            combat.World.BurstResolved -= Burst;
            combat.World.SurfaceImpacted -= Wall;
            combat.World.TransientsCleared -= Clear;
            combat.World.SourceCancelled -= Cancel;
            vitals.Died -= Clear;
            connected = false;
            Clear();
        }

        void OnDestroy() { if (mesh != null) Destroy(mesh); }
        void Cancel(GameObject source) { if (source == gameObject) Clear(); }
        void Clear()
        {
            System.Array.Clear(flights, 0, flights.Length);
            System.Array.Clear(sparks, 0, sparks.Length);
            releasing = false;
            if (surface != null) surface.enabled = false;
        }

        void Release(WeaponCombat source)
        {
            kind = source.Equipped;
            move = source.Move;
            combo = source.ComboStep;
            forward = source.AttackDirection;
            trapPoint = source.PlacedTrapPoint;
            reach = source.CommittedReach;
            arc = source.CommittedArc;
            duration = Mathf.Clamp(source.CommittedActiveSeconds + .09f, .15f, .48f);
            releaseTime = Time.time;
            releasing = true;
        }

        void Projectile(GameObject model, DamageHit hit, WeaponKind weapon, bool active)
        {
            if (hit.Source != gameObject || model == null) return;
            for (int i = 0; i < flights.Length; i++)
            {
                if (active && flights[i].view == null)
                {
                    flights[i] = new Flight { view = model.transform, id = hit.AttackId, kind = weapon,
                        fire=(hit.Kind & DamageKind.Heat)!=0, move = combat.Move, origin = model.transform.position, direction = hit.Direction.normalized };
                    return;
                }
                if (!active && flights[i].id == hit.AttackId && flights[i].view == model.transform)
                { flights[i] = default; return; }
            }
        }

        void Burst(DamageHit hit,float radius)
        {
            if(hit.Source!=gameObject || !vitals.Alive || radius<=0)return;
            sparks[nextSpark]=new Spark {active=true,kind=WeaponKind.Staff,point=hit.Point,
                axis=hit.Direction,burstRadius=radius,began=Time.time};
            nextSpark=(nextSpark+1)%sparks.Length;
        }

        void Wall(DamageHit hit, WeaponKind weapon) { Impact(hit, weapon); }
        void Contact(IDamageReceiver target, DamageHit hit, bool accepted)
        { if (accepted) Impact(hit, combat.Equipped); }

        void Impact(DamageHit hit, WeaponKind weapon)
        {
            if (hit.Source != gameObject || !vitals.Alive) return;
            var attack = combat.Move;
            foreach (var flight in flights)
                if (flight.view != null && flight.id == hit.AttackId)
                { weapon = flight.kind; attack = flight.move; break; }
            if ((hit.Kind & DamageKind.Trap) != 0) { weapon = WeaponKind.Bow; attack = WeaponMove.Trap; }
            sparks[nextSpark] = new Spark { active = true, kind = weapon, move = attack,
                critical=(hit.Kind&DamageKind.Critical)!=0, point = hit.Point, axis = hit.Direction.sqrMagnitude > .01f ? -hit.Direction.normalized : Vector3.up,
                spell=(hit.Kind & DamageKind.Heat)!=0?Edrath.Inventory.ItemEffect.FireLance:Edrath.Inventory.ItemEffect.None, began = Time.time };
            nextSpark = (nextSpark + 1) % sparks.Length;
        }

        static Color Ink(WeaponKind weapon, float alpha)
        {
            Color color;
            switch (weapon)
            {
                case WeaponKind.Rapier: color = new Color(.65f, 1.03f, 1.2f); break;
                case WeaponKind.Axe: color = new Color(1.24f, .53f, .19f); break;
                case WeaponKind.Bow: color = new Color(.72f, .93f, .47f); break;
                default: color = new Color(.61f, .57f, 1.24f); break;
            }
            color.a = Mathf.Clamp01(alpha);
            return color;
        }

        void LateUpdate()
        {
            if (!vitals.Alive || !combat.isActiveAndEnabled) { if (surface.enabled) Clear(); return; }
            if (Time.timeScale <= 0) return;
            geometry.Clear();
            if (combat.IsCharging)
            {
                float charge = combat.ChargeRatio;
                if (combat.Equipped == WeaponKind.Staff)
                    Orbit(combat.Muzzle, combat.AttackDirection, .13f + .19f * charge, Time.time * 3, combat.Equipped, .3f + charge * .6f);
                else
                {
                    var d = combat.AttackDirection;
                    var side = Vector3.Cross(Vector3.up, d);
                    for (int i = -1; i <= 1; i+=2)
                        geometry.Segment(combat.Muzzle + side * i * (.25f - charge * .14f), combat.Muzzle + d * .42f,
                            .021f, .004f, Ink(WeaponKind.Bow, .35f + .5f * charge), 5, 1);
                }
            }
            if (releasing)
            {
                float t = (Time.time - releaseTime) / duration;
                if (t >= 1 || !combat.ActiveAttack) releasing = false;
                else Stroke(Mathf.Clamp01(t));
            }
            foreach (var flight in flights)
                if (flight.view != null && flight.view.gameObject.activeInHierarchy) DrawFlight(flight);
            for (int i = 0; i < sparks.Length; i++)
            {
                if (!sparks[i].active) continue;
                float t = (Time.time - sparks[i].began) / .50f;
                if (t >= 1) sparks[i].active = false;
                else if (geometry.VertexCount + 1600 < EnemyAbilityGeometry3D.VertexLimit) DrawImpact(sparks[i], t);
            }
            if (geometry.VertexCount != 0)
            {
                geometry.Apply(mesh);
                properties.SetFloat("_Clock", Time.time);
                surface.SetPropertyBlock(properties);
            }
            surface.enabled = geometry.VertexCount != 0;
        }

        void Stroke(float t)
        {
            var hand = combat.Muzzle;
            if (hands != null && hands.CurrentBinding != null)
            {
                var socket = hands.CurrentBinding.LeftHand ? hands.LeftHand : hands.RightHand;
                if (socket != null) hand = socket.position;
            }
            float fade = 1 - t * t;
            var side = Vector3.Cross(Vector3.up, forward);
            if (kind == WeaponKind.Rapier)
            {
                float extension = Mathf.Sin(Mathf.Pow(t,.65f) * Mathf.PI);
                var tip = hand + forward * (reach * (.27f + .71f * extension));
                var basePoint = Vector3.Lerp(hand, tip, .18f + .37f * t);
                CombatRelief.Thrust(geometry,basePoint,tip,forward,move==WeaponMove.Basic?.105f:.155f,Ink(kind,fade));
                if (move != WeaponMove.Basic)
                    Orbit(Vector3.Lerp(basePoint, tip, .65f), forward, (move == WeaponMove.Special ? .16f : .10f) * fade, t * 4, kind, fade);
            }
            else if (kind == WeaponKind.Axe)
            {
                float sign = move == WeaponMove.Basic && combo % 2 == 0 ? -1 : 1;
                float turn = Mathf.SmoothStep(0,1,Mathf.Min(1,t*1.45f));
                var color = Ink(kind,fade);
                for (int i = 0; i < 14; i++)
                {
                    float a = i / 14f, b = (i + 1) / 14f;
                    Vector3 Edge(float u, float radius)
                    {
                        float angle = (-.50f + turn - (1-u)*.42f) * arc * Mathf.Deg2Rad;
                        float drop = move == WeaponMove.Basic ? .22f : move == WeaponMove.Strong ? .62f : .8f;
                        return hand + (forward*Mathf.Cos(angle) + side*(sign*Mathf.Sin(angle))) * radius
                            + Vector3.up * (-Mathf.Sin(angle)*drop);
                    }
                    float outer = reach*(move==WeaponMove.Basic && combo==3?.96f:.85f);
                    float Width(float u) => (.04f + Mathf.Sin(u*Mathf.PI)*.18f) * (move == WeaponMove.Basic ? (combo==3?1.18f:.75f) : 1.65f);
                    var lipA=Edge(a,outer-Width(a)*.33f)+Vector3.up*Width(a)*.31f;
                    var lipB=Edge(b,outer-Width(b)*.33f)+Vector3.up*Width(b)*.31f;
                    var bronze=new Color(.62f,.23f,.08f,fade*.85f);
                    geometry.Quad(Edge(a,outer-Width(a)),lipA,lipB,Edge(b,outer-Width(b)),bronze,1);
                    geometry.Quad(lipA,Edge(a,outer),Edge(b,outer),lipB,color,1);
                    geometry.Segment(Edge(a,outer),Edge(b,outer),.021f*b,.023f*b,Ink(kind,b*fade),5,1);
                }
            }
            else if (move == WeaponMove.Trap)
            {
                for (int i=0;i<4;i++)
                {
                    var dir=Quaternion.Euler(0,45+i*90,0)*Vector3.forward;
                    var pin=trapPoint+dir*.35f+Vector3.up*.04f;
                    geometry.Crystal(pin,-dir*.6f+Vector3.up,.16f+.2f*fade,.055f,i,Ink(kind,fade));
                }
            }
            else if (kind == WeaponKind.Staff)
                Orbit(combat.Muzzle, forward, .12f + t*(move==WeaponMove.Special?.45f:.21f),t*4,kind,fade);
            else
                geometry.Segment(hand-forward*.1f,hand+forward*.38f,.043f*fade,.002f,Ink(kind,fade),5,1);
        }

        void DrawFlight(Flight flight)
        {
            if (geometry.VertexCount + 1850 > EnemyAbilityGeometry3D.VertexLimit) return;
            var head=flight.view.position;
            float travelled=Vector3.Distance(head,flight.origin);
            bool special=flight.move==WeaponMove.Special, strong=flight.move==WeaponMove.Strong;
            float length=Mathf.Min(travelled,strong?1.55f:special?1.1f:.72f);
            var tail=head-flight.direction*length;
            if(flight.fire)
            {
                var hot=new Color(1.6f,.72f,.16f,.95f);
                geometry.Segment(tail,head,.014f,.085f,hot,7,1);
                geometry.Crystal(head,flight.direction,.26f,.065f,Time.time*4,hot);
                var lateral=Vector3.Cross(flight.direction,Vector3.up).normalized;
                for(int i=0;i<5;i++)
                {
                    float a=Time.time*7+i*2.4f;
                    var wake=Vector3.Lerp(head,tail,(i+1)/6f)+(lateral*Mathf.Sin(a)+Vector3.up*Mathf.Cos(a))*.085f;
                    geometry.Crystal(wake,-flight.direction,.13f,.031f,a,new Color(1.2f,.24f,.05f,.72f));
                }
                return;
            }
            var axis=flight.direction;
            var rail=Vector3.Cross(axis,Mathf.Abs(axis.y)>.8f?Vector3.forward:Vector3.up).normalized;
            var lift=Vector3.Cross(rail,axis);
            Color flightInk=Ink(flight.kind,.75f), flightEdge=Ink(flight.kind,.97f);
            if(flight.kind==WeaponKind.Bow)
            {
                int vanes=special?3:strong?4:2;
                for(int i=0;i<vanes;i++){
                    float angle=i*2*Mathf.PI/vanes;
                    var wing=rail*Mathf.Cos(angle)+lift*Mathf.Sin(angle);
                    CombatRelief.Ribbon(geometry,tail,Vector3.Lerp(tail,head,.38f)+wing*Mathf.Min(length*.23f,.19f),head,
                        wing,strong?.078f:.05f,flightInk,flightEdge);
                }
            }
            else
            {
                var motif=special?CombatMotif.Crown:strong?CombatMotif.Petal:CombatMotif.Coil;
                CombatMotifArt.Draw(geometry,motif,head,-axis,special?.65f:strong?.43f:.27f,.75f,flightInk,flightEdge);
            }
            if (flight.kind==WeaponKind.Staff)
            {
                float radius=special?.28f:strong?.17f:.094f;
                Orbit(head,flight.direction,radius,Time.time*5,flight.kind,.8f);
                if (special) Orbit(head,Quaternion.AngleAxis(60,Vector3.up)*flight.direction,radius*.86f,-Time.time*4,flight.kind,.7f);
            }
            else if (strong || special)
            {
                var tangent=Vector3.Cross(flight.direction,Mathf.Abs(flight.direction.y)>.8f?Vector3.forward:Vector3.up).normalized;
                for(int i=-1;i<=1;i+=2)
                    geometry.Segment(tail+tangent*.09f*i,head,.014f,.002f,Ink(flight.kind,.65f),5,1);
            }
        }

        void Orbit(Vector3 at, Vector3 axis, float radius, float phase, WeaponKind weapon, float fade)
        {
            var x=Vector3.Cross(axis,Mathf.Abs(axis.y)>.8f?Vector3.forward:Vector3.up).normalized;
            var y=Vector3.Cross(axis,x);
            for (int i=0;i<12;i++)
            {
                float a=phase+i*Mathf.PI/6, b=a+.38f;
                var p=at+(x*Mathf.Cos(a)+y*Mathf.Sin(a))*radius;
                var q=at+(x*Mathf.Cos(b)+y*Mathf.Sin(b))*radius;
                geometry.Segment(p,q,.021f,.012f,Ink(weapon,fade),5,1);
                if(i%4==0)geometry.Crystal(p,q-p,.065f,.027f,a,Ink(weapon,fade));
            }
        }

        public void SpellApplied(Edrath.Inventory.ItemEffect effect, Vector3 point, float size)
        {
            if(!isActiveAndEnabled||!vitals.Alive)return;
            sparks[nextSpark]=new Spark{active=true,spell=effect,point=point,burstRadius=size,began=Time.time,axis=Vector3.up};
            nextSpark=(nextSpark+1)%sparks.Length;
        }

        void SpellImpact(Spark spark,float t)
        {
            var effect=spark.spell;
            int count=Edrath.UI.EdrathUiTheme.ReducedMotion?5:9;
            float r=spark.burstRadius, fade=1-t*t;
            if(effect!=Edrath.Inventory.ItemEffect.Repulsion)
            {
                CombatMotif motif=effect==Edrath.Inventory.ItemEffect.IcePrison?CombatMotif.Grille:
                    effect==Edrath.Inventory.ItemEffect.ArcaneRupture?CombatMotif.Prism:
                    effect==Edrath.Inventory.ItemEffect.VoidCall?CombatMotif.Coil:CombatMotif.Leaf;
                Color tint=effect==Edrath.Inventory.ItemEffect.FireLance?new Color(1,.32f,.06f):
                    effect==Edrath.Inventory.ItemEffect.IcePrison?new Color(.32f,.81f,1):new Color(.75f,.43f,1);
                tint.a=.72f*fade;
                CombatMotifArt.Draw(geometry,motif,spark.point,Vector3.up,(.22f+Mathf.Sqrt(t))*.85f,t,tint,tint);
            }
            for(int i=0;i<count;i++)
            {
                float a=2*Mathf.PI*i/count;
                var radial=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                switch(effect)
                {
                    case Edrath.Inventory.ItemEffect.IcePrison:
                        var foot=spark.point+radial*r*.85f;
                        geometry.Crystal(foot,Vector3.up-radial*.25f,r*(1.1f+.24f*(i%3))*Mathf.Min(1,.2f+t*6),
                            r*.10f,a,new Color(.33f,.83f,1.2f,fade*.86f));break;
                    case Edrath.Inventory.ItemEffect.ArcaneRupture:
                        var dir=radial+Vector3.up*Mathf.Sin(2*a)*.6f;
                        var at=spark.point+dir*r*(.35f+t*.85f);
                        geometry.Crystal(at,radial+Vector3.up*(.5f-t),r*.39f,r*.12f*(1-t),a+t,new Color(.98f,.43f,1.18f,fade));break;
                    case Edrath.Inventory.ItemEffect.Repulsion:
                        var from=spark.point+radial*r*(.08f+.90f*Mathf.Sqrt(t));
                        var end=spark.point+Quaternion.Euler(0,28,0)*radial*r*(.08f+.90f*Mathf.Sqrt(t));
                        var pressure=new Color(.53f,.94f,.87f,fade);
                        CombatRelief.Ribbon(geometry,from,(from+end)*.5f+Vector3.up*.16f*fade,end,Vector3.up,.09f*fade,
                            new Color(.14f,.48f,.52f,fade),pressure);
                        break;
                    case Edrath.Inventory.ItemEffect.VoidCall:
                        var tip=spark.point+radial*r*(1-t)*.5f;
                        var outside=spark.point+Quaternion.Euler(0,30+60*t,0)*radial*r*(.18f+.85f*(1-t))+Vector3.up*Mathf.Sin(a)*r*.45f;
                        geometry.Segment(outside,tip,.032f,.01f,new Color(.77f,.24f,1.2f,fade),6,1);
                        geometry.Crystal(tip,-radial,.13f,.032f,a,new Color(.98f,.66f,1.1f,fade));break;
                    case Edrath.Inventory.ItemEffect.FireLance:
                        var ember=spark.point+(radial*.4f+Vector3.up)*(.08f+Mathf.Sqrt(t)*.65f);
                        geometry.Crystal(ember,radial*.3f+Vector3.up,.15f*fade,.039f*fade,a,new Color(1.5f,.42f,.09f,fade));break;
                }
            }
        }

        void DrawImpact(Spark spark,float t)
        {
            if(spark.spell!=Edrath.Inventory.ItemEffect.None){SpellImpact(spark,t);return;}
            if(spark.burstRadius>0)
            {
                float radius=spark.burstRadius*(1-Mathf.Pow(1-t,3));
                // Shock front at the committed burst center, even when several targets were struck.
                for(int i=0;i<18;i++)
                {
                    float a=i*Mathf.PI/9, b=a+.29f;
                    Vector3 Rim(float angle) => spark.point+radius*new Vector3(Mathf.Cos(angle),.12f*Mathf.Sin(angle*3+t*3),Mathf.Sin(angle));
                    geometry.Segment(Rim(a),Rim(b),.055f*(1-t),.018f*(1-t),Ink(spark.kind,.85f*(1-t)),6,1);
                }
                return;
            }
            CombatMotif motif;
            switch(spark.kind)
            {
                case WeaponKind.Rapier: motif=spark.move==WeaponMove.Special?CombatMotif.Prism:CombatMotif.Quill;break;
                case WeaponKind.Axe: motif=spark.move==WeaponMove.Special?CombatMotif.Crack:spark.move==WeaponMove.Strong?CombatMotif.Anvil:CombatMotif.Blade;break;
                case WeaponKind.Bow: motif=spark.move==WeaponMove.Trap?CombatMotif.Fang:spark.move==WeaponMove.Special?CombatMotif.Quill:CombatMotif.Barb;break;
                default: motif=spark.move==WeaponMove.Basic?CombatMotif.Coil:CombatMotif.Petal;break;
            }
            if(t<.72f)CombatMotifArt.Draw(geometry,motif,spark.point,spark.axis,(spark.move==WeaponMove.Basic?.48f:.8f)*Mathf.Sin(Mathf.Sqrt(t)*2.5f),
                t,Ink(spark.kind,.72f*(1-t)),Ink(spark.kind,1-t));
            int count=Edrath.UI.EdrathUiTheme.ReducedMotion?4:spark.move==WeaponMove.Basic?5:7;
            var tangent=Vector3.Cross(spark.axis,Mathf.Abs(spark.axis.y)>.8f?Vector3.forward:Vector3.up).normalized;
            var bitangent=Vector3.Cross(spark.axis,tangent);
            // Brief refracted star at an accepted critical contact, never at a predicted hit.
            if(spark.critical&&t<.58f&&!Edrath.UI.EdrathUiTheme.ReducedMotion)
            {
                float k=t/.58f,fade=1-k;
                for(int j=0;j<6;j++)
                {
                    float a=j*Mathf.PI/3+.18f*k;
                    Vector3 ray=tangent*Mathf.Cos(a)+bitangent*Mathf.Sin(a);
                    Vector3 p=spark.point+ray*(.07f+.27f*k);
                    geometry.Segment(p,p+ray*fade*(j%3==0?.48f:.21f),.036f*fade,.002f,Color.Lerp(Ink(spark.kind,fade),new Color(1.24f,1.18f,.88f,fade),.55f),4,1);
                }
            }
            for(int i=0;i<count;i++)
            {
                float a=i*2.39996f;
                var radial=tangent*Mathf.Cos(a)+bitangent*Mathf.Sin(a);
                float spread=spark.kind==WeaponKind.Rapier?.4f:1f;
                var d=(radial*spread+spark.axis*(.25f+i%3*.2f)).normalized;
                float scale=spark.move==WeaponMove.Special?1.35f:1;
                var point=spark.point+d*((.08f+Mathf.Sqrt(t)*(.24f+.09f*(i%4)))*scale);
                var color=Ink(spark.kind,1-t*t);
                if(spark.move==WeaponMove.Trap)
                    geometry.Segment(spark.point+radial*.4f,point+Vector3.up*(.1f+t*.3f),.025f*(1-t),.006f,color,5,1);
                else if(spark.kind==WeaponKind.Axe || spark.kind==WeaponKind.Staff)
                    geometry.Crystal(point-Vector3.up*t*t*.28f,d,.16f*(1-t)*scale,.038f*(1-t),a+t,color);
                else geometry.Segment(point,point+d*.19f*(1-t)*scale,.025f*(1-t),.002f,color,6,1);
            }
        }
    }
}
