using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Arpeggio
{
    /// <summary>Raiders come back when the cat has been gone for a while, so the valley never runs empty.</summary>
    public class RaiderWatch : MonoBehaviour
    {
        public static RaiderWatch Instance { get; private set; }
        private readonly List<(BeastEnemyController raider, float when)> _fallen = new List<(BeastEnemyController, float)>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;
        private void Awake() => Instance = this;
        public void Fell(BeastEnemyController r) => _fallen.Add((r, Time.time + 75f));

        private void Update()
        {
            var gm = GameManager.Instance; if (gm == null || gm.Player == null) return;
            for (int i = _fallen.Count - 1; i >= 0; i--)
            {
                var (r, when) = _fallen[i];
                if (r == null) { _fallen.RemoveAt(i); continue; }
                if (Time.time < when || Mathf.Abs(r.transform.position.x - gm.Player.transform.position.x) < 45f) continue;
                r.Revive(); _fallen.RemoveAt(i);
            }
        }
    }
}
