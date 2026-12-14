using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// Soft glowing green life mote dropped by defeated beast bandits, magnetically drifting into the Samurai Cat.
    /// </summary>
    public class HealthMote : MonoBehaviour
    {
        private float _bobSeed;

        public static void Spawn(Vector3 pos)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "LifeMote";
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * 0.30f;
            go.GetComponent<Collider>().isTrigger = true;

            var mr = go.GetComponent<MeshRenderer>();
            var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            var mat = new Material(shader);
            Color c = new Color(0.32f, 0.96f, 0.56f) * 1.9f;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
            else mat.color = c;
            mr.material = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var m = go.AddComponent<HealthMote>();
            m._bobSeed = Random.Range(0f, 6.28f);
        }

        private void Update()
        {
            transform.position += Vector3.up * (Mathf.Sin(Time.time * 4f + _bobSeed) * 0.25f * Time.deltaTime);
            var cat = GameManager.Instance?.Player;
            if (cat != null && Vector3.Distance(transform.position, cat.transform.position + Vector3.up * 0.8f) < 3.5f)
            {
                transform.position = Vector3.MoveTowards(transform.position, cat.transform.position + Vector3.up * 0.8f, Time.deltaTime * 7.5f);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.TryGetComponent<SamuraiCatController>(out var cat))
            {
                cat.Heal(1);
                Destroy(gameObject);
            }
        }
    }
}
