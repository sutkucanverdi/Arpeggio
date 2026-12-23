using UnityEngine;

namespace Arpeggio
{
    /// <summary>Uncovers the world map around the cat as it travels.</summary>
    public class MapExplorer : MonoBehaviour
    {
        private const float SightRange = 15f;
        private float _timer;

        private void Update()
        {
            _timer -= Time.deltaTime;
            if (_timer > 0f) return;
            _timer = 0.2f;
            var gm = GameManager.Instance;
            if (gm == null || gm.Player == null || gm.SceneRole != ArpeggioSceneRole.MountainSanctuary) return;
            Vector3 p = gm.Player.transform.position;
            ArpeggioSession.Explore(p.x - SightRange, p.x + SightRange, p.y - 9f, p.y + 12f);
        }
    }
}
