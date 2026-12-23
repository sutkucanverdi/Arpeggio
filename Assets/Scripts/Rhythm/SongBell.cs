using UnityEngine;

namespace Arpeggio
{
    /// <summary>A bell on the song road. It rings for the blade.</summary>
    public class SongBell : MonoBehaviour, IStrikeable
    {
        public void OnStruck(SamuraiCatController cat) => SongRoad.Instance?.Struck(transform);
    }
}
