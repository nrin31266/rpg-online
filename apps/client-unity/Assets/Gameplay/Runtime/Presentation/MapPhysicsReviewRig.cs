using System;
using UnityEngine;

namespace HuyenLo.Probes.Presentation
{
    /// <summary>Owned temporary review references; no movement or gameplay simulation.</summary>
    public sealed class MapPhysicsReviewRig : MonoBehaviour
    {
        [Serializable] public sealed class Sample { public string id; public Vector2 feet; }
        [Serializable] public sealed class Route { public string id; public Vector2[] points; }
        public Route[] routes;
        public BambooProbeMotor player;
        public Camera output;
        public Collider2D cameraBounds;
        public GameObject overlay;
        public GameObject ownerCamera;
        public Sample[] samples;
        public string sourceLayoutHash;
        public Vector2 origin;
        private void Awake()
        {
            if(ownerCamera!=null)ownerCamera.SetActive(true);
            if(output!=null)output.gameObject.SetActive(true);
        }
        public Vector2 SampleFeet(string id)
        {
            foreach (var p in samples) if (p.id == id) return p.feet;
            throw new ArgumentException("Missing source sample: " + id);
        }
    }
}
