using UnityEngine;

namespace Arpeggio
{
    /// <summary>Slow breathing camera for the title.</summary>
    public class TitleCamera : MonoBehaviour
    {
        private Vector3 _home; private float _age;
        private void Start() => _home = transform.position;
        private void LateUpdate()
        {
            _age += Time.deltaTime; float settle = 1f - UiKit.Ease(_age / 5f);
            transform.position = _home + new Vector3(Mathf.Sin(_age * 0.16f) * 0.35f, Mathf.Sin(_age * 0.22f) * 0.14f + settle * 1.1f, -settle * 2.2f + Mathf.Sin(_age * 0.11f) * 0.25f);
        }
    }
}
