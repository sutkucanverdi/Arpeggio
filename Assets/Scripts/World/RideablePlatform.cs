using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// Ground that moves or can disappear. It carries the cat along and is never used as a respawn point.
    /// Runs before the player so the cat moves by exactly the same step in the same frame.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public abstract class RideablePlatform : MonoBehaviour
    {
        public Vector3 FrameDelta { get; protected set; }

        /// <summary>Called every frame the cat stands here.</summary>
        public virtual void OnStoodOn(SamuraiCatController cat) { }

        protected static bool Paused => GameManager.Instance != null && !GameManager.Instance.IsGameplayActive;
    }
}
