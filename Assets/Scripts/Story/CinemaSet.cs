using System.Collections.Generic;
using UnityEngine;

namespace Arpeggio
{
    /// <summary>One film location: a small piece of the valley with its own painting, light and actors. Asleep until a shot needs it.</summary>
    public class CinemaSet : MonoBehaviour
    {
        [SerializeField] private string id;
        [SerializeField] private Texture2D painting;
        [SerializeField] private Color tint = Color.white;
        [SerializeField] private bool mirror;
        [SerializeField] private SanctuaryZone mood = SanctuaryZone.Courtyard;
        [SerializeField] private bool alwaysOn;

        public string Id => id;
        public Texture2D Painting => painting;
        public Color Tint => tint;
        public bool Mirror => mirror;
        public SanctuaryZone Mood => mood;
        public bool AlwaysOn => alwaysOn;

        private Dictionary<string, Transform> _parts;

        public void Configure(string name, Texture2D backdrop, Color color, bool flipped, SanctuaryZone zone, bool stays)
        {
            id = name; painting = backdrop; tint = color; mirror = flipped; mood = zone; alwaysOn = stays;
        }

        public Transform Part(string name)
        {
            if (_parts == null) { _parts = new Dictionary<string, Transform>(); foreach (var t in GetComponentsInChildren<Transform>(true)) if (!_parts.ContainsKey(t.name)) _parts.Add(t.name, t); }
            if (_parts.TryGetValue(name, out var p)) return p;
            Debug.LogError($"[CinemaSet] {id} has no part called {name}"); return transform;
        }

        public CharacterMotion Actor(string name) => Part(name).GetComponent<CharacterMotion>();
    }
}
