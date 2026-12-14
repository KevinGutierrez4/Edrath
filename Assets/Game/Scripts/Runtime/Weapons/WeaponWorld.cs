using System;
using System.Collections.Generic;
using Edrath.Character;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Edrath.Weapons
{
    public interface ICombatContactAudio { AudioClip ContactClip(); }
    // Owns only transient projectiles/traps/effects. Character motion stays in CharacterMotor3D.
    [DefaultExecutionOrder(120), DisallowMultipleComponent]
    public sealed class WeaponWorld : MonoBehaviour
    {
        private sealed class Shot
        {
            public bool Active; public Vector3 Position, Direction; public float Remaining;
            public WeaponAttackRules Rules; public DamageHit Hit; public WeaponKind Kind; public int Pierces;
            public GameObject Visual; public readonly HashSet<IDamageReceiver> HitList = new HashSet<IDamageReceiver>();
            public HashSet<IDamageReceiver> SharedHits;
        }
        private sealed class Trap
        {
            public bool Active; public Vector3 Position; public float Elapsed; public WeaponAttackRules Rules; public DamageHit Hit;
            public GameObject Visual; public readonly HashSet<IDamageReceiver> HitList = new HashSet<IDamageReceiver>();
        }
        private sealed class Effect
        {
            public bool Active; public float Elapsed, Radius, Arc; public Vector3 Position, Forward; public LineRenderer Line;
        }
        private static readonly Comparer<RaycastHit> HitOrder = Comparer<RaycastHit>.Create((a, b) => a.distance.CompareTo(b.distance));
        public LayerMask CollisionMask = Physics.DefaultRaycastLayers;
        private readonly RaycastHit[] castBuffer = new RaycastHit[32];
        private readonly Collider[] overlapBuffer = new Collider[32];
        private Shot[] shots; private Trap[] traps; private Effect[] effects; private AudioSource[] voices;
        private GameObject owner, poolRoot; private WeaponCatalogue catalogue; private WeaponFxLibrary library;
        private Mesh orbMesh, arrowMesh;
        private bool[] pausedVoices;
        public int Launched { get; private set; }
        public int Offers { get; private set; }
        public int AcceptedHits { get; private set; }
        public int Impacts { get; private set; }
        public int SoundEvents { get; private set; }
        private float contactReady;
        public int TrapTriggers { get; private set; }
        public int ActiveShots { get { int count = 0; if (shots != null) foreach (var s in shots) if (s.Active) count++; return count; } }
        public int ActiveTraps { get { int count = 0; if (traps != null) foreach (var t in traps) if (t.Active) count++; return count; } }
        public event Action<IDamageReceiver, DamageHit, bool> Offered;
        public event Action<DamageHit, WeaponKind> ProjectileLaunched;
        public event Action<GameObject,DamageHit,WeaponKind,bool> ProjectileVisualChanged;
        public event Action<DamageHit, WeaponKind> SurfaceImpacted;
        public event Action<DamageHit, float> BurstResolved;
        public event Action TransientsCleared;
        public event Action<GameObject> SourceCancelled;
        public bool IntegratedFeedback { get; set; }
        public void Configure(GameObject source, WeaponCatalogue rules, WeaponFxLibrary visuals = null)
        {
            if (source == null || rules == null) throw new ArgumentNullException(); rules.Validate();
            if (shots != null) throw new InvalidOperationException("Weapon world is configured once; reusing a pool must not erase live attacks.");
            owner = source; catalogue = rules; library = visuals;
            poolRoot = new GameObject("WeaponTransientPool"); SceneManager.MoveGameObjectToScene(poolRoot, gameObject.scene);
            if (visuals != null) orbMesh = Primitive("OrbMeshSource_Hidden", PrimitiveType.Sphere).GetComponent<MeshFilter>().sharedMesh;
            shots = new Shot[rules.ProjectileCapacity];
            for (int i = 0; i < shots.Length; i++) { shots[i] = new Shot(); if (visuals != null) shots[i].Visual = Primitive("Shot_" + i, PrimitiveType.Cube); }
            if (visuals != null) arrowMesh = shots[0].Visual.GetComponent<MeshFilter>().sharedMesh;
            traps = new Trap[8];
            for (int i = 0; i < traps.Length; i++)
            {
                traps[i] = new Trap(); if (visuals == null) continue;
                var line = Line("Trap_" + i); line.loop = true; line.positionCount = 4; line.widthMultiplier = .035f; traps[i].Visual = line.gameObject;
            }
            effects = new Effect[rules.EffectCapacity];
            for (int i = 0; i < effects.Length; i++) effects[i] = new Effect { Line = visuals != null ? Line("Effect_" + i) : null };
            voices = new AudioSource[rules.VoiceCapacity];
            pausedVoices = new bool[voices.Length];
            for (int i = 0; i < voices.Length; i++)
            {
                var root = new GameObject("WeaponVoice_" + i); root.transform.SetParent(poolRoot.transform, false);
                var voice = root.AddComponent<AudioSource>(); voice.playOnAwake = false; voice.spatialBlend = .6f; voice.rolloffMode=AudioRolloffMode.Linear; voice.maxDistance = 32; voices[i] = voice;
            }
        }
        private GameObject Primitive(string name, PrimitiveType type)
        {
            var obj = GameObject.CreatePrimitive(type); obj.name = name; obj.transform.SetParent(poolRoot.transform, false);
            var collider = obj.GetComponent<Collider>(); collider.enabled = false; Destroy(collider); obj.SetActive(false); return obj;
        }
        private LineRenderer Line(string name)
        {
            var root = new GameObject(name); root.transform.SetParent(poolRoot.transform, false); var line = root.AddComponent<LineRenderer>();
            line.useWorldSpace = true; line.widthMultiplier = .04f; line.numCapVertices = 0; line.numCornerVertices = 0; root.SetActive(false); return line;
        }
        public bool CanLaunch(int count) => shots != null && count >= 0 && shots.Length - ActiveShots >= count;
        public bool CanPlaceTrap => traps != null && ActiveTraps < traps.Length;
        public bool Launch(Vector3 origin, Vector3 direction, WeaponAttackRules rules, DamageHit hit, WeaponKind kind, HashSet<IDamageReceiver> sharedHits = null,Material projectileMaterial=null)
        {
            rules.Validate(); if (direction.sqrMagnitude < .0001f || rules.ProjectileSpeed <= 0 || !CanLaunch(1)) return false;
            var slot = Array.Find(shots, s => !s.Active); slot.Active = true; slot.Position = origin; slot.Direction = direction.normalized;
            slot.Remaining = rules.Range; slot.Rules = rules.Copy(); slot.Hit = hit; slot.Kind = kind; slot.Pierces = rules.ExtraPiercingTargets; slot.HitList.Clear(); Launched++;
            slot.SharedHits = sharedHits;
            if (slot.Visual != null)
            {
                slot.Visual.GetComponent<MeshFilter>().sharedMesh = kind == WeaponKind.Staff ? orbMesh : arrowMesh;
                slot.Visual.GetComponent<Renderer>().sharedMaterial = projectileMaterial!=null?projectileMaterial:library.Materials[(int)kind]; slot.Visual.SetActive(true);
                slot.Visual.transform.SetPositionAndRotation(origin, Quaternion.LookRotation(slot.Direction));
                slot.Visual.transform.localScale = kind == WeaponKind.Bow ? new Vector3(.045f, .045f, .55f) : Vector3.one * Mathf.Max(.12f, rules.Radius * 2);
            }
            ProjectileLaunched?.Invoke(hit, kind);if(slot.Visual!=null)NotifyVisual(slot.Visual,hit,kind,true);return true;
        }
        public bool PlaceTrap(Vector3 point, WeaponAttackRules rules, DamageHit hit)
        {
            if (!CanPlaceTrap) return false; var trap = Array.Find(traps, t => !t.Active); trap.Active = true; trap.Elapsed = 0;
            trap.Position = point; trap.Rules = rules.Copy(); trap.Hit = hit; trap.HitList.Clear();
            if (trap.Visual != null)
            {
                var line = trap.Visual.GetComponent<LineRenderer>(); line.sharedMaterial = library.Materials[(int)WeaponKind.Bow];
                float r = rules.Radius; var p = point + Vector3.up * .025f;
                line.SetPositions(new[] { p + new Vector3(-r, 0, -r), p + new Vector3(-r, 0, r), p + new Vector3(r, 0, r), p + new Vector3(r, 0, -r) }); trap.Visual.SetActive(true);
            }
            return true;
        }
        public int SweepMelee(Vector3 origin, Vector3 forward, WeaponAttackRules rules, int team, HashSet<IDamageReceiver> hitList,
            Func<Vector3, Vector3, DamageHit> makeHit, WeaponKind kind)
        {
            Physics.SyncTransforms(); int offered = 0;
            foreach (var collider in Overlap(origin, rules.Range))
            {
                if (collider == null || WeaponCollisionQueries.IsOwner(collider, owner)) continue; var receiver = WeaponCollisionQueries.Receiver(collider);
                if (!WeaponCollisionQueries.DamageSurface(collider) || !WeaponCollisionQueries.Eligible(receiver, team) || hitList.Contains(receiver)) continue;
                Vector3 point;
                if(owner!=null&&owner.GetComponent<Edrath.Player.ProtagonistController>()!=null)
                {if(!TryMeleeContact(collider,origin,forward,rules.Range,rules.ArcDegrees,out point))continue;}
                else
                {
                    // Preserve hostile attack geometry; this correction is for player contact.
                    var toward=Vector3.ProjectOnPlane(collider.bounds.center-origin,Vector3.up);
                    if(toward.sqrMagnitude>.0001f&&Vector3.Angle(forward,toward)>rules.ArcDegrees*.5f)continue;
                    point=collider.ClosestPoint(origin);
                }
                if (!WeaponCollisionQueries.ClearOfSolids(origin, point, owner, CollisionMask)) continue;
                hitList.Add(receiver); Offer(receiver, makeHit(point, forward), kind); offered++;
            }
            return offered;
        }
        // Test actual surface contact, not the centre of a large enemy outside the sector.
        // Neither the authored reach/arc nor the receiver's once-per-swing identity grows.
        public static bool TryMeleeContact(Collider target,Vector3 origin,Vector3 forward,float range,float arc,out Vector3 point)
        {
            point=Vector3.zero;forward=Vector3.ProjectOnPlane(forward,Vector3.up).normalized;
            if(target==null||forward.sqrMagnitude<.001f)return false;
            var bounds=target.bounds;
            if(bounds.min.y>origin.y+.7f||bounds.max.y<origin.y-.9f)return false;
            for(int sample=0;sample<4;sample++)
            {
                var probe=sample==0?origin:sample==1?origin+forward*range:origin+Quaternion.AngleAxis((sample==2?1:-1)*arc*.5f,Vector3.up)*forward*range;
                var contact=target.ClosestPoint(probe);var flat=Vector3.ProjectOnPlane(contact-origin,Vector3.up);
                if(flat.sqrMagnitude>range*range+.0001f||Mathf.Abs(contact.y-origin.y)>.9f)continue;
                if(flat.sqrMagnitude>.0001f&&Vector3.Angle(forward,flat)>arc*.5f+.05f)continue;
                point=contact;return true;
            }
            return false;
        }
        // Only adjust elevation for player projectiles already aimed through an enemy's
        // horizontal body. No horizontal magnetism, no new damage, no through-wall shots.
        public Vector3 PlayerProjectileElevation(Vector3 origin,Vector3 direction,float range,int team)
        {
            if(owner==null||owner.GetComponent<Edrath.Player.ProtagonistController>()==null)return direction;
            var flat=Vector3.ProjectOnPlane(direction,Vector3.up).normalized;if(flat.sqrMagnitude<.001f)return direction;
            float nearest=float.PositiveInfinity;Vector3 result=direction;
            foreach(var c in Overlap(origin,range))
            {
                if(!WeaponCollisionQueries.DamageSurface(c)||WeaponCollisionQueries.IsOwner(c,owner)||!WeaponCollisionQueries.Eligible(WeaponCollisionQueries.Receiver(c),team))continue;
                var b=c.bounds;float along=Vector3.Dot(b.center-origin,flat);if(along<.35f||along>range||along>=nearest)continue;
                var point=c.ClosestPoint(origin+flat*along);var lateral=Vector3.ProjectOnPlane(point-origin,Vector3.up)-flat*along;
                if(lateral.sqrMagnitude>.12f*.12f)continue;
                // Original horizontal shot already intersects this body's height.
                if(origin.y>=b.min.y+.04f&&origin.y<=b.max.y-.04f){nearest=along;result=direction;continue;}
                float y=b.center.y-origin.y;
                if(Mathf.Abs(Mathf.Atan2(y,along)*Mathf.Rad2Deg)>18||!WeaponCollisionQueries.ClearOfSolids(origin,b.center,owner,CollisionMask))continue;
                nearest=along;result=(flat*along+Vector3.up*y).normalized;
            }
            return result;
        }
        // A ground pulse is cylindrical, not a sphere at the caster's chest. All zones share the swing hit list.
        public int SweepGround(Vector3 center,float radius,int team,HashSet<IDamageReceiver> hitList,Func<Vector3,Vector3,DamageHit> makeHit,GameObject source)
        {
            Physics.SyncTransforms();int offered=0;
            foreach(var collider in Overlap(center+Vector3.up,Mathf.Sqrt(radius*radius+4)))
            {
                if(collider==null||WeaponCollisionQueries.IsOwner(collider,source))continue;
                var receiver=WeaponCollisionQueries.Receiver(collider);
                if(!WeaponCollisionQueries.DamageSurface(collider)||!WeaponCollisionQueries.Eligible(receiver,team)||hitList.Contains(receiver))continue;
                var point=collider.ClosestPoint(center+Vector3.up*.8f);
                if(Mathf.Abs(point.y-center.y)>2||Vector3.ProjectOnPlane(point-center,Vector3.up).sqrMagnitude>radius*radius)continue;
                if(!WeaponCollisionQueries.ClearOfSolids(center+Vector3.up*.8f,point,source,CollisionMask))continue;
                hitList.Add(receiver);Offer(receiver,makeHit(point,Vector3.ProjectOnPlane(point-center,Vector3.up).normalized),WeaponKind.Staff);offered++;
            }
            return offered;
        }
        private Collider[] Overlap(Vector3 point, float radius)
        {
            int count = Physics.OverlapSphereNonAlloc(point, radius, overlapBuffer, CollisionMask, QueryTriggerInteraction.Collide);
            if (count == overlapBuffer.Length) return Physics.OverlapSphere(point, radius, CollisionMask, QueryTriggerInteraction.Collide);
            var result = new Collider[count]; Array.Copy(overlapBuffer, result, count); return result;
        }
        readonly Collider[] spatialTargets=new Collider[128];
        public int SweepSpatial(Vector3 center,float radius,int team,HashSet<IDamageReceiver> hitList,Func<Vector3,Vector3,DamageHit> makeHit,GameObject source)
        {
            var sourceVitals=source!=null?source.GetComponent<CharacterVitals>():null;
            int count=Physics.OverlapSphereNonAlloc(center,radius,spatialTargets,CollisionMask,QueryTriggerInteraction.Collide),offered=0;
            // A saturated query is rejected instead of silently missing arbitrary receivers.
            if(count==spatialTargets.Length)return 0;
            for(int i=0;i<count;i++)
            {
                if(sourceVitals!=null&&!sourceVitals.Alive)break;
                var c=spatialTargets[i];if(c==null||WeaponCollisionQueries.IsOwner(c,source))continue;
                var receiver=WeaponCollisionQueries.Receiver(c);if(!WeaponCollisionQueries.DamageSurface(c)||!WeaponCollisionQueries.Eligible(receiver,team)||hitList.Contains(receiver))continue;
                var point=c.ClosestPoint(center);if(!WeaponCollisionQueries.ClearOfSolids(center,point,source,CollisionMask))continue;
                hitList.Add(receiver);Offer(receiver,makeHit(point,(point-center).normalized),WeaponKind.Staff);offered++;
            }
            return offered;
        }
        private bool Offer(IDamageReceiver receiver, DamageHit hit, WeaponKind kind)
        {
            Offers++; bool accepted = receiver.Receive(hit); if (accepted) AcceptedHits++; Offered?.Invoke(receiver, hit, accepted);
            if(accepted)PlayContact(kind,hit.Point,hit.Source);
            Impact(hit.Point, kind, accepted ? .25f : .14f); return accepted;
        }
        private bool Contact(Shot shot, Collider collider, Vector3 point, Vector3 burstOrigin)
        {
            if (!WeaponCollisionQueries.DamageSurface(collider) || WeaponCollisionQueries.IsOwner(collider, owner)) return false;
            var receiver = WeaponCollisionQueries.Receiver(collider);
            if (receiver != null)
            {
                if (!WeaponCollisionQueries.Eligible(receiver, shot.Hit.SourceTeam) || !shot.HitList.Add(receiver)) return false;
                if (shot.SharedHits != null && !shot.SharedHits.Add(receiver)) { Stop(shot); return true; }
                Offer(receiver, WeaponCollisionQueries.At(shot.Hit, point, shot.Direction), shot.Kind);
                if (shot.Rules.BurstRadius <= 0 && shot.Pierces > 0) { shot.Pierces--; return false; }
            }
            else if (collider.isTrigger) return false;
            if (shot.Rules.BurstRadius > 0)
            {
                foreach (var nearby in Overlap(point, shot.Rules.BurstRadius))
                {
                    if (WeaponCollisionQueries.IsOwner(nearby, owner)) continue; var target = WeaponCollisionQueries.Receiver(nearby);
                    if (!WeaponCollisionQueries.DamageSurface(nearby) || !WeaponCollisionQueries.Eligible(target, shot.Hit.SourceTeam) || shot.HitList.Contains(target)) continue;
                    var p = nearby.ClosestPoint(point);
                    if (!WeaponCollisionQueries.ClearOfSolids(burstOrigin, p, owner, CollisionMask)) continue;
                    if (shot.SharedHits != null && !shot.SharedHits.Add(target)) continue;
                    shot.HitList.Add(target); Offer(target, WeaponCollisionQueries.At(shot.Hit, p, shot.Direction), shot.Kind);
                }
                BurstResolved?.Invoke(WeaponCollisionQueries.At(shot.Hit, point, shot.Direction), shot.Rules.BurstRadius);
                Ring(point, shot.Rules.BurstRadius, shot.Kind);
            }
            if (receiver == null){SurfaceImpacted?.Invoke(WeaponCollisionQueries.At(shot.Hit, point, shot.Direction), shot.Kind);PlayContact(shot.Kind,point,shot.Hit.Source);}
            Impact(point, shot.Kind, Mathf.Max(.2f, shot.Rules.Radius * 3)); Stop(shot); return true;
        }
        void NotifyVisual(GameObject visual,DamageHit hit,WeaponKind kind,bool active)
        {if(ProjectileVisualChanged==null)return;foreach(Action<GameObject,DamageHit,WeaponKind,bool> observer in ProjectileVisualChanged.GetInvocationList())try{observer(visual,hit,kind,active);}catch(Exception error){Debug.LogException(error);}}
        private void Stop(Shot shot) { bool wasActive=shot.Active;shot.Active = false; if (shot.Visual != null){if(wasActive)NotifyVisual(shot.Visual,shot.Hit,shot.Kind,false);shot.Visual.SetActive(false);} }
        private void Update() => Tick(Time.deltaTime);
        public void Tick(float deltaTime)
        {
            ResourcePool.RequireNonNegative(deltaTime, nameof(deltaTime)); if (shots == null || deltaTime <= 0) return; Physics.SyncTransforms();
            foreach (var shot in shots)
            {
                if (!shot.Active) continue;
                foreach (var collider in Overlap(shot.Position, shot.Rules.Radius)) if (Contact(shot, collider, collider.ClosestPoint(shot.Position), shot.Position)) break;
                if (!shot.Active) continue;
                float travel = Mathf.Min(shot.Remaining, shot.Rules.ProjectileSpeed * deltaTime);
                int count = Physics.SphereCastNonAlloc(shot.Position, shot.Rules.Radius, shot.Direction, castBuffer, travel, CollisionMask, QueryTriggerInteraction.Collide);
                RaycastHit[] hits = castBuffer; if (count == castBuffer.Length) { hits = Physics.SphereCastAll(shot.Position, shot.Rules.Radius, shot.Direction, travel, CollisionMask, QueryTriggerInteraction.Collide); count = hits.Length; }
                Array.Sort(hits, 0, count, HitOrder);
                for (int i = 0; i < count; i++) if (Contact(shot, hits[i].collider, hits[i].point, shot.Position + shot.Direction * Mathf.Max(0, hits[i].distance - .02f))) break;
                if (!shot.Active) continue; shot.Position += shot.Direction * travel; shot.Remaining -= travel;
                if (shot.Visual != null) shot.Visual.transform.position = shot.Position; if (shot.Remaining <= .0001f) Stop(shot);
            }
            foreach (var trap in traps)
            {
                if (!trap.Active) continue; trap.Elapsed += deltaTime;
                if (trap.Elapsed >= catalogue.TrapLifetime) { trap.Active = false; if (trap.Visual != null) trap.Visual.SetActive(false); continue; }
                if (trap.Elapsed < catalogue.TrapArmTime) continue; bool triggered = false;
                foreach (var collider in Overlap(trap.Position, trap.Rules.Radius))
                {
                    if (WeaponCollisionQueries.IsOwner(collider, owner)) continue; var target = WeaponCollisionQueries.Receiver(collider);
                    if (!WeaponCollisionQueries.DamageSurface(collider) || !WeaponCollisionQueries.Eligible(target, trap.Hit.SourceTeam) || trap.HitList.Contains(target) ||
                        !WeaponCollisionQueries.ClearOfSolids(trap.Position + Vector3.up * .15f, collider.ClosestPoint(trap.Position + Vector3.up * .15f), owner, CollisionMask)) continue;
                    trap.HitList.Add(target);
                    Offer(target, WeaponCollisionQueries.At(trap.Hit, collider.ClosestPoint(trap.Position), Vector3.zero), WeaponKind.Bow); triggered = true;
                }
                if (triggered) { TrapTriggers++; trap.Active = false; if (trap.Visual != null) trap.Visual.SetActive(false); Ring(trap.Position, trap.Rules.Radius, WeaponKind.Bow); }
            }
            foreach (var effect in effects)
            {
                if (!effect.Active) continue; effect.Elapsed += deltaTime;
                if (effect.Elapsed >= .25f) { effect.Active = false; if (effect.Line != null) effect.Line.gameObject.SetActive(false); continue; }
                if (effect.Line != null) DrawEffect(effect);
            }
        }
        private void Impact(Vector3 point, WeaponKind kind, float radius) { Impacts++; Ring(point, radius, kind); }
        public void Ring(Vector3 point, float radius, WeaponKind kind, Vector3 forward = default, float arc = 360)
        {
            if (IntegratedFeedback || effects == null || library == null) return; var effect = Array.Find(effects, e => !e.Active); if (effect == null) return;
            effect.Active = true; effect.Elapsed = 0; effect.Position = point; effect.Radius = radius; effect.Arc = arc; effect.Forward = forward.sqrMagnitude > .001f ? forward.normalized : Vector3.forward;
            effect.Line.sharedMaterial = library.Materials[(int)kind]; effect.Line.loop = arc >= 359; effect.Line.positionCount = 12; effect.Line.gameObject.SetActive(true); DrawEffect(effect);
        }
        private static void DrawEffect(Effect effect)
        {
            float radius = effect.Radius * Mathf.Lerp(.45f, 1, effect.Elapsed / .25f);
            for (int i = 0; i < 12; i++)
            {
                float angle = effect.Arc >= 359 ? i * 30 : Mathf.Lerp(-effect.Arc * .5f, effect.Arc * .5f, i / 11f);
                var direction = Quaternion.AngleAxis(angle, Vector3.up) * effect.Forward; effect.Line.SetPosition(i, effect.Position + direction * radius);
            }
            effect.Line.widthMultiplier = Mathf.Lerp(.07f, .02f, effect.Elapsed / .25f);
        }
        public void PlaySound(WeaponKind kind, WeaponMove move, Vector3 point)
        {
            if (Time.timeScale <= 0) return;
            var clip=Edrath.Audio.GameAudioBank.WeaponRelease(kind);
            if(clip==null&&library!=null)clip=library.Sound(kind,move);
            PlayFeedback(clip,point,library!=null?library.Volume:.65f,1);
        }
        public void PlayContact(WeaponKind kind,Vector3 point,GameObject source=null)
        {
            if(Time.timeScale<=0||Time.time<contactReady)return;
            var enemyAudio=source!=null?source.GetComponent<ICombatContactAudio>():null;
            var clip=enemyAudio!=null?enemyAudio.ContactClip():null;
            if(PlayFeedback(clip!=null?clip:Edrath.Audio.GameAudioBank.WeaponContact(kind),point,.58f,1))contactReady=Time.time+.045f;
        }
        public bool PlayFeedback(AudioClip clip,Vector3 point,float volume,float pitch)
        {
            if(clip==null||voices==null||Time.timeScale<=0)return false;
            AudioSource voice=null;for(int i=0;i<voices.Length;i++)if(!voices[i].isPlaying&&!pausedVoices[i]){voice=voices[i];break;}if(voice==null)return false;
            voice.transform.position=point;voice.clip=clip;voice.pitch=Mathf.Clamp(pitch,.8f,1.2f);voice.dopplerLevel=0;voice.minDistance=8;
            Edrath.UI.EdrathAudioChannel.SetBaseVolume(voice,Mathf.Clamp01(volume));voice.Play();SoundEvents++;return true;
        }
        public void SetFeedbackAudioPaused(bool paused)
        {
            if(voices==null)return;
            for(int i=0;i<voices.Length;i++)
            {
                if(voices[i]==null)continue;
                if(paused&&voices[i].isPlaying){pausedVoices[i]=true;voices[i].Pause();}
                else if(!paused&&pausedVoices[i]){pausedVoices[i]=false;voices[i].UnPause();}
            }
        }
        // Scene-owned hostile pools can retire one dead/disabled shooter without deleting
        // the other shooters' committed projectiles. Existing player pools are unchanged.
        public void CancelSource(GameObject source)
        {
            if (source == null || shots == null) return;
            foreach (var shot in shots) if (shot.Active && shot.Hit.Source == source) Stop(shot);
            SourceCancelled?.Invoke(source);
        }
        public void ClearTransients()
        {
            if (shots != null) foreach (var shot in shots) Stop(shot);
            if (traps != null) foreach (var trap in traps) { trap.Active = false; if (trap.Visual != null) trap.Visual.SetActive(false); }
            if (effects != null) foreach (var effect in effects) { effect.Active = false; if (effect.Line != null) effect.Line.gameObject.SetActive(false); }
            // Scene unload can destroy the independent pool before its actor.
            if (voices != null) foreach (var voice in voices) if (voice != null) voice.Stop();
            if (pausedVoices != null) Array.Clear(pausedVoices,0,pausedVoices.Length);
            TransientsCleared?.Invoke();
        }
        private void OnEnable() { if (poolRoot != null) poolRoot.SetActive(true); }
        private void OnDisable() { ClearTransients(); if (poolRoot != null) poolRoot.SetActive(false); }
        private void OnDestroy() { if (poolRoot != null) Destroy(poolRoot); }
    }
}
