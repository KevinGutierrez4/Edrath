using System;
using Edrath.Character;
using UnityEngine;

namespace Edrath.Veldrath
{
    // Presentation-only residents. Inventory, quests and combat remain owned by existing services.
    public sealed class UrbanLifeDefinition:ScriptableObject
    {
        [Serializable]public sealed class Street{public string Label;public Vector3[] Points;public float Width;}
        [Serializable]public sealed class Resident
        {
            public string Id,Label;
            public ActorDirectionalArt Idle,Walk;
            public Vector3[] Route;
            public Vector3 ConversationFocus;
            public float Scale=1,Speed=1.05f,WaitSeconds=3.5f;
            public bool Conversing;
        }
        public Resident[] Residents=Array.Empty<Resident>();
        public Vector3 Plaza;
        public Street[] Streets=Array.Empty<Street>();
        public void Validate()
        {
            var ids=new System.Collections.Generic.HashSet<string>();
            foreach(var r in Residents)
            {
                if(r==null||string.IsNullOrWhiteSpace(r.Id)||!ids.Add(r.Id)||string.IsNullOrEmpty(r.Label)||r.Idle==null||!r.Idle.Complete||r.Walk==null||!r.Walk.Complete||r.Route==null||r.Route.Length==0||r.Scale<=0||r.Speed<.4f||r.Speed>1.8f||r.WaitSeconds<1)throw new ArgumentException("Invalid urban resident definition.");
                foreach(var p in r.Route)if(!float.IsFinite(p.x)||!float.IsFinite(p.y)||!float.IsFinite(p.z))throw new ArgumentException("Invalid resident route.");
                if(r.Conversing&&r.Route.Length!=1)throw new ArgumentException("Conversation resident remains in its authored courtyard.");
                if(r.Conversing&&Vector3.ProjectOnPlane(r.ConversationFocus-r.Route[0],Vector3.up).sqrMagnitude<.1f)throw new ArgumentException("Conversation focus must face a neighbour.");
            }
            if(Residents.Length==0||Streets.Length==0)throw new ArgumentException("An urban life definition requires residents and streets.");
            foreach(var street in Streets)if(street==null||string.IsNullOrEmpty(street.Label)||street.Points==null||street.Points.Length<2||street.Width<1.8f)throw new ArgumentException("Invalid pedestrian street.");
        }
    }
}
