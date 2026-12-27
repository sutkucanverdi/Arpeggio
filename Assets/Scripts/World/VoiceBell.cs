using UnityEngine;

namespace Arpeggio
{
    /// <summary>One of the five great bells that hang around the summit stage.</summary>
    public class VoiceBell : MonoBehaviour, IStrikeable
    {
        public static readonly Color[] Tints = { new Color(1f, 0.80f, 0.42f), new Color(0.56f, 0.90f, 1f), new Color(0.66f, 1f, 0.62f), new Color(1f, 0.62f, 0.72f), new Color(0.80f, 0.68f, 1f) };

        public static readonly NoteId[] Scale = { NoteId.Do, NoteId.Re, NoteId.Mi, NoteId.Sol, NoteId.La };

        [SerializeField] private int index;
        [SerializeField] private Renderer face;
        [SerializeField] private Transform sign; // the glowing note above it
        [SerializeField] private Light glow;
        private float _swing, _k; private bool _awake; private MaterialPropertyBlock _mpb; private Vector3 _signAt;

        public bool IsAwake => _awake;
        public void Configure(int i, Renderer body, Transform note, Light lamp) { index = i; face = body; sign = note; glow = lamp; }

        private void Awake() => _signAt = sign.localPosition;

        /// <summary>Its part of the song has been played.</summary>
        public void Wake(bool loud) { _awake = true; if (loud) { _swing = 1f; ArpeggioMusicManager.Instance?.PlayNoteTone(Scale[index], 0.5f); } else _k = 1f; }

        public void OnStruck(SamuraiCatController cat) => Swing();
        private void Swing() { _swing = 1f; ArpeggioMusicManager.Instance?.PlayNoteTone(Scale[index], 0.7f); GameFeelManager.Instance?.SpawnSoundRing(transform.position, Tints[index], 5f, 0.8f); }

        private void Update()
        {
            float t = Time.time; _k = Mathf.MoveTowards(_k, _awake ? 1f : 0f, Time.deltaTime);
            if (_swing > 0f) { _swing = Mathf.MoveTowards(_swing, 0f, Time.deltaTime * 0.5f); face.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(_swing * 26f) * 15f * _swing); }
            sign.localPosition = _signAt + Vector3.up * (Mathf.Sin(t * 2f + index) * 0.12f); sign.localRotation = Quaternion.Euler(0f, Mathf.Sin(t * 1.2f) * 30f, 0f); sign.localScale = Vector3.one * (0.85f + (_awake ? 0f : 0.12f * Mathf.Sin(t * 4f)));
            glow.intensity = Mathf.Lerp(1.4f + 0.8f * Mathf.Sin(t * 4f), 3.6f, _k); _mpb ??= new MaterialPropertyBlock(); _mpb.SetColor("_BaseColor", Color.Lerp(new Color(0.50f, 0.48f, 0.60f), new Color(1.2f, 1.12f, 1.0f), _k)); face.SetPropertyBlock(_mpb);
        }
    }
}
