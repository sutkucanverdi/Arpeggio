using UnityEngine;

namespace Arpeggio
{
    /// <summary>The koi leaps now and then behind the player.</summary>
    public class TitleKoi : MonoBehaviour
    {
        private Vector3 _home; private float _t = -5f;
        private void Start() => _home = transform.position;
        public void Leap() => _t = 0.001f;
        private void Update()
        {
            _t += Time.deltaTime / 2.6f; if (_t > 1f) _t = -Random.Range(3f, 6f); float k = Mathf.Clamp01(_t); bool up = _t > 0f;
            transform.position = up ? _home + new Vector3(k * 13f, 5.5f + 26f * k * (1f - k), 0f) : _home; if (up) transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(62f, -66f, k));
        }
    }
}
