using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Arpeggio
{
    /// <summary>Gama's bet: the second run of rafts in one go.</summary>
    public class DrumRun : MonoBehaviour
    {
        [SerializeField] private float startX, endX;
        private SamuraiCatController _cat;
        private bool _running, _crossing;
        public void Configure(float a, float b) { startX = a; endX = b; }

        private void Start() { _cat = FindAnyObjectByType<SamuraiCatController>(); if (_cat != null) _cat.HazardRespawned += Fail; }
        private void OnDestroy() { if (_cat != null) _cat.HazardRespawned -= Fail; }
        private void Fail() { if (_running && _crossing) GameManager.Instance?.ShowSubtleToast("Gama's drum stops. Start again from his island.", 2.6f); _running = _crossing = false; }

        private void Update()
        {
            if (_cat == null || !Quests.IsActive("drum_run")) return;
            float x = _cat.transform.position.x;
            if (x < startX) { _running = true; _crossing = false; } else if (x < endX) _crossing = true; // his island is the starting line
            if (_running && x > endX && _cat.IsGrounded) { _running = false; Quests.Signal("drum_run"); }
        }
    }
}
