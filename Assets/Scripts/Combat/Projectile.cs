using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// Crisp luminous projectile for Spirit Arc (player) and Wolf Archer / Boss attacks.
    /// </summary>
    public class Projectile : MonoBehaviour
    {
        private Vector3 _dir;
        private float _speed;
        private int _damage;
        private bool _fromPlayer;
        private float _life = 2.6f;

        public static Projectile Spawn(Vector3 pos, Vector3 dir, float speed, int damage, bool fromPlayer, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = fromPlayer ? "SpiritArcBolt" : "EnemyArrowOrb";
            go.transform.position = pos;
            go.transform.localScale = fromPlayer ? new Vector3(0.55f, 0.24f, 0.24f) : new Vector3(0.42f, 0.42f, 0.42f);

            var col = go.GetComponent<Collider>();
            col.isTrigger = true;
            var rb = go.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.isKinematic = true;

            var mr = go.GetComponent<MeshRenderer>();
            var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            var mat = new Material(shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color * 2.1f);
            else mat.color = color * 2.1f;
            mr.material = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var tr = go.AddComponent<TrailRenderer>();
            tr.time = 0.18f;
            tr.startWidth = 0.20f;
            tr.endWidth = 0.01f;
            tr.material = mat;

            var p = go.AddComponent<Projectile>();
            p._dir = dir.normalized;
            p._speed = speed;
            p._damage = damage;
            p._fromPlayer = fromPlayer;
            return p;
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive) return;

            transform.position += _dir * (_speed * Time.deltaTime);
            _life -= Time.deltaTime;
            if (_life <= 0f) Destroy(gameObject);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_fromPlayer)
            {
                if (other.TryGetComponent<ResonanceBellTarget>(out var bell))
                {
                    bell.RingTargetBell();
                    Destroy(gameObject);
                    return;
                }
                if (other.TryGetComponent<BeastEnemyController>(out var enemy))
                {
                    enemy.TakeDamage(_damage, _dir, false);
                    Destroy(gameObject);
                    return;
                }
                if (other.TryGetComponent<WarlordBossController>(out var boss))
                {
                    boss.TakeDamage(_damage, false);
                    Destroy(gameObject);
                    return;
                }
            }
            else
            {
                if (other.TryGetComponent<SamuraiCatController>(out var cat))
                {
                    cat.TakeDamage(_damage);
                    Destroy(gameObject);
                    return;
                }
            }

            if (!other.isTrigger && !other.CompareTag("Player"))
            {
                Destroy(gameObject);
            }
        }
    }
}
