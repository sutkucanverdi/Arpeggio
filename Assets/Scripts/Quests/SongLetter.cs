using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Arpeggio
{
    /// <summary>Hane's lost post.</summary>
    public class SongLetter : MonoBehaviour
    {
        [SerializeField] private string flag;
        private Vector3 _home;
        [SerializeField] private bool golden; // a koto string instead of a letter
        public void Configure(string f) => flag = f;
        public void ConfigureString(string f) { flag = f; golden = true; }
        private void Start() { _home = transform.position; if (ArpeggioSession.HasFlag(flag)) gameObject.SetActive(false); }

        private void Update()
        {
            transform.position = _home + new Vector3(Mathf.Sin(Time.time * 0.9f + _home.x) * 0.25f, Mathf.Sin(Time.time * 1.7f + _home.x) * 0.22f, 0f);
            transform.rotation = Quaternion.Euler(Mathf.Sin(Time.time * 1.3f) * 16f, Mathf.Sin(Time.time * 0.8f) * 38f, Mathf.Sin(Time.time * 1.1f + 1f) * 14f);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.TryGetComponent<SamuraiCatController>(out _) || ArpeggioSession.HasFlag(flag)) return;
            ArpeggioSession.SetFlag(flag);
            ArpeggioMusicManager.Instance?.PlayShrineChime();
            GameFeelManager.Instance?.SpawnSparkBurst(transform.position, new Color(0.62f, 0.86f, 1f), 18, 4.6f, 0.12f);
            if (golden) { Quests.Start("strings"); GameFeelManager.Instance?.SpawnSoundRing(transform.position, new Color(1f, 0.84f, 0.42f), 5f, 0.7f); Quests.Signal("string"); gameObject.SetActive(false); return; }
            if (!Quests.IsActive("letters")) GameManager.Instance?.ShowSubtleToast("A letter that hums. Somebody must be missing it.", 3f);
            Quests.Signal("letter");
            gameObject.SetActive(false);
        }
    }
}
