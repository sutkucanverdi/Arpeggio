using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Arpeggio
{
    /// <summary>One of Ponta's dark lanterns. A strike lights it and it answers with a note.</summary>
    public class SleepingLantern : MonoBehaviour, IStrikeable
    {
        [SerializeField] private string flag;
        [SerializeField] private int pitch;
        [SerializeField] private GameObject dark, lit;
        [SerializeField] private Light glow;
        private float _swing;

        public void Configure(string f, int step, GameObject darkVis, GameObject litVis, Light l) { flag = f; pitch = step; dark = darkVis; lit = litVis; glow = l; }
        private void Start() => Show(ArpeggioSession.HasFlag(flag));
        private void Show(bool on) { dark.SetActive(!on); lit.SetActive(on); glow.enabled = on; }

        private void Update()
        {
            _swing = Mathf.MoveTowards(_swing, 0f, Time.deltaTime * 0.7f);
            transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 1.4f + pitch) * 2.5f + Mathf.Sin(Time.time * 13f) * 20f * _swing);
        }

        public void OnStruck(SamuraiCatController cat)
        {
            _swing = 1f;
            ArpeggioMusicManager.Instance?.PlayChimeBounce(pitch);
            if (ArpeggioSession.HasFlag(flag)) return;
            ArpeggioSession.SetFlag(flag);
            Show(true);
            GameFeelManager.Instance?.SpawnSoundRing(transform.position, new Color(1f, 0.66f, 0.34f), 4f, 0.6f);
            GameFeelManager.Instance?.SpawnSparkBurst(transform.position, new Color(1f, 0.72f, 0.36f), 18, 5f, 0.13f);
            Quests.Signal("lantern");
        }
    }
}
