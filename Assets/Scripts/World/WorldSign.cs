using System.Collections.Generic;
using UnityEngine;

namespace Arpeggio
{
    /// <summary>Says from far away what a place is for. PlaceSigns draws it.</summary>
    public class WorldSign : MonoBehaviour
    {
        public enum Kind { Save, Skill, Down }
        public static readonly List<WorldSign> All = new List<WorldSign>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void ResetAll() => All.Clear();

        [SerializeField] private Kind kind;
        [SerializeField] private string label;
        [SerializeField] private string doneFlag; // gone after this
        private SpiritSaveWell _well; private AbilityShrine _shrine; private float _rain;

        public Kind What => kind;
        public bool Lit => _well != null && _well.IsActiveCheckpoint;
        public string Label => Lit ? "SAVED HERE" : label;
        public bool Wanted => (_shrine == null || !_shrine.IsClaimed) && (string.IsNullOrEmpty(doneFlag) || !ArpeggioSession.HasFlag(doneFlag));

        public void Configure(Kind k, string text, string flag = "") { kind = k; label = text; doneFlag = flag; }
        private void Awake() { _well = GetComponentInParent<SpiritSaveWell>(); _shrine = GetComponentInParent<AbilityShrine>(); }
        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        // Lights sink into a hole that is meant to be entered. Nothing sinks into one that is not.
        private void Update()
        {
            if (kind != Kind.Down || !Wanted || (_rain -= Time.deltaTime) > 0f) return; _rain = 0.12f; var cat = GameManager.Instance != null ? GameManager.Instance.Player : null;
            if (cat == null || Mathf.Abs(cat.transform.position.x - transform.position.x) > 18f) return;
            GameFeelManager.Instance?.Drift(transform.position + new Vector3(Random.Range(-1.9f, 1.9f), Random.Range(-4.4f, -2.4f), Random.Range(-0.6f, 0.8f)), Vector3.down * 5.5f, new Color(0.52f, 0.88f, 1f));
        }
    }
}
