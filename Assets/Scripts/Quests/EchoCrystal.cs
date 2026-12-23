using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Arpeggio
{
    /// <summary>A crystal that kept a bit of music. One strike sets it free, once.</summary>
    public class EchoCrystal : MonoBehaviour, IStrikeable
    {
        [SerializeField] private string flag;
        [SerializeField] private int value = 15;
        public void Configure(string f, int v) { flag = f; value = v; }
        private void Start() { if (ArpeggioSession.HasFlag(flag)) gameObject.SetActive(false); }
        private void Update() => transform.GetChild(0).localPosition = Vector3.up * Mathf.Sin(Time.time * 1.8f + transform.position.x) * 0.06f;

        public void OnStruck(SamuraiCatController cat)
        {
            if (ArpeggioSession.HasFlag(flag)) return;
            ArpeggioSession.SetFlag(flag);
            EchoOrb.Burst(transform.position + Vector3.up * 0.7f, value);
            ArpeggioMusicManager.Instance?.PlayCrit();
            GameFeelManager.Instance?.SpawnSparkBurst(transform.position + Vector3.up * 0.7f, new Color(1f, 0.72f, 0.36f), 16, 6f, 0.12f);
            gameObject.SetActive(false);
        }
    }
}
