using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Arpeggio
{
    /// <summary>One stone of Old Kame's melody.</summary>
    public class SongStone : MonoBehaviour, IStrikeable
    {
        [SerializeField] private int step;           // 0 = Do .. 4 = La
        [SerializeField] private Renderer face;
        [SerializeField] private Light glow;
        private float _lit;
        private MaterialPropertyBlock _mpb;

        public int Step => step;
        public float Lit => _lit;
        public void Configure(int s, Renderer r, Light l) { step = s; face = r; glow = l; }
        public void Flash() { _lit = 1f; ArpeggioMusicManager.Instance?.PlayChimeBounce(step); }
        public void OnStruck(SamuraiCatController cat) { Flash(); SongStones.Instance?.Sing(1f); } // while the melody is wanted, any stone starts it

        private void Update()
        {
            _lit = Mathf.MoveTowards(_lit, 0f, Time.deltaTime * 1.6f);
            glow.intensity = 0.5f + _lit * 8f;
            transform.GetChild(0).localPosition = Vector3.up * _lit * 0.12f;
            _mpb ??= new MaterialPropertyBlock();
            _mpb.SetColor("_BaseColor", Color.Lerp(Color.white, new Color(2.6f, 2.0f, 1.1f), _lit));
            face.SetPropertyBlock(_mpb);
        }
    }
}
