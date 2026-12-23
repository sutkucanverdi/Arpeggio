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
        public void Configure(string f) => flag = f;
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
            if (!Quests.IsActive("letters")) GameManager.Instance?.ShowSubtleToast("A letter that hums. Somebody must be missing it.", 3f);
            Quests.Signal("letter");
            gameObject.SetActive(false);
        }
    }
}
