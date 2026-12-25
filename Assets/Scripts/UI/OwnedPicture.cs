using UnityEngine;

namespace Arpeggio
{
    /// <summary>Frees a photo that was read from disk when its card goes away.</summary>
    public class OwnedPicture : MonoBehaviour
    {
        public Texture texture;
        private void OnDestroy() { if (texture != null) Destroy(texture); }
    }
}
