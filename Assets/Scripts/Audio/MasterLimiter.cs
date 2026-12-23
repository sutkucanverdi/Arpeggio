using UnityEngine;

namespace Arpeggio
{
    /// <summary>Sits on the listener and holds the whole mix just under full scale, so that a big blow in a loud bar never crackles.</summary>
    public class MasterLimiter : MonoBehaviour
    {
        private const float Ceiling = 0.89f;
        private float _gain = 1f, _back = 0.0002f;
        /// <summary>Loudest sample that left the game so far.</summary>
        public static float Peak;

        private void OnEnable() => _back = 1f / (0.14f * AudioSettings.outputSampleRate);

        private void OnAudioFilterRead(float[] data, int channels)
        {
            float g = _gain, peak = Peak;
            for (int i = 0; i < data.Length; i += channels)
            {
                float top = 0f; for (int c = 0; c < channels; c++) { float a = data[i + c]; if (a < 0f) a = -a; if (a > top) top = a; }
                float want = top > Ceiling ? Ceiling / top : 1f; g = want < g ? want : g + (1f - g) * _back * 6f; if (g > 1f) g = 1f; if (want < g) g = want;
                for (int c = 0; c < channels; c++) data[i + c] *= g; if (top * g > peak) peak = top * g;
            }
            _gain = g; Peak = peak;
        }
    }
}
