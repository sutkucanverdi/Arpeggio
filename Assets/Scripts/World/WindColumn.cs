using System.Collections.Generic;
using UnityEngine;

namespace Arpeggio
{
    /// <summary>A rising wind that lifts the cat while it holds its hat open, or (with a negative speed) a cushion of petals that lets it fall softly.</summary>
    public class WindColumn : MonoBehaviour
    {
        [SerializeField] private float speed = 13f;
        [SerializeField] private Vector2 size = new Vector2(4f, 12f);
        [SerializeField] private string flag = string.Empty;   // sleeps until this happened
        [SerializeField] private int ability = -1;             // or until this skill is known
        [SerializeField] private GameObject visual;
        [SerializeField] private Color tint = Color.white;
        private float _hum; private bool _awake; private WindSheet _sheet;

        // Leaves near a rising wind are drawn towards it and up (Arpeggio/Foliage reads this).
        private static readonly int BendId = Shader.PropertyToID("_ArpWinds"); private static readonly Vector4[] _bends = new Vector4[4]; private static int _bendCount, _bendFrame = -1;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void ResetBends() { _bendCount = 0; _bendFrame = -1; System.Array.Clear(_bends, 0, 4); Shader.SetGlobalVectorArray(BendId, _bends); }
        private void Bend()
        {
            if (Time.frameCount != _bendFrame) { _bendFrame = Time.frameCount; for (int i = _bendCount; i < 4; i++) _bends[i] = Vector4.zero; Shader.SetGlobalVectorArray(BendId, _bends); _bendCount = 0; }
            var cam = Camera.main; if (cam == null || speed <= 0f || !_awake || _bendCount >= 4) return; Vector3 at = transform.position, d = cam.transform.position - at; if (Mathf.Abs(d.x) > 34f || d.y < -22f || d.y > size.y + 22f) return;
            _bends[_bendCount++] = new Vector4(at.x, at.y, at.y + size.y, size.x * 0.5f + 2.4f);
        }
        private void OnDisable() { System.Array.Clear(_bends, 0, 4); _bendCount = 0; Shader.SetGlobalVectorArray(BendId, _bends); }

        public bool Awake_ => _awake;
        public void Configure(float s, Vector2 box, string f, int skill, GameObject v, Color c) { speed = s; size = box; flag = f; ability = skill; visual = v; tint = c; }

        private bool Ready() => (string.IsNullOrEmpty(flag) || ArpeggioSession.HasFlag(flag)) && (ability < 0 || GameManager.Instance != null && GameManager.Instance.IsAbilityUnlocked((AbilityType)ability));

        private void Update()
        {
            _awake = Ready(); if (visual != null && visual.activeSelf != _awake) visual.SetActive(_awake); if (_sheet != null && _sheet.gameObject.activeSelf != _awake) _sheet.gameObject.SetActive(_awake); Bend(); if (!_awake) return;
            if (_sheet == null) { _sheet = WindSheet.Make(transform, size, speed, tint); if (visual != null) foreach (var r in visual.GetComponentsInChildren<MeshRenderer>()) r.enabled = false; }
            var gm = GameManager.Instance; var cat = gm != null ? gm.Player : null; if (cat == null) return;
            Vector3 d = cat.transform.position - transform.position; if (Mathf.Abs(d.x) > size.x * 0.5f + 14f || d.y < -14f || d.y > size.y + 14f) return;
            bool up = speed > 0f; float top = size.y + (up ? 3.4f : 0f);
            if (!gm.IsGameplayActive || Mathf.Abs(d.x) > size.x * 0.5f || d.y < -0.5f || d.y > top) return;
            if (up) { cat.FeelWind(); if (!cat.IsGliding && !(cat.IsGrounded && GameInput.GlideHeld)) return; } // the wind lifts the hat, not the cat
            float fade = up ? Mathf.Clamp01((top - d.y) / 2.5f) : 1f; cat.Carry(up ? Mathf.Lerp(3f, speed * 1.2f, fade) : speed, up ? 70f : 90f);
            if ((_hum -= Time.deltaTime) <= 0f) { _hum = 1.1f; ArpeggioMusicManager.Instance?.PlayGust(); }
        }
    }
}
