using System.Collections;
using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// Final 4-Pedestal Resonance Altar behind Shogun Kurokiba.
    /// Once the Warlord falls, plays an ascending Do -> Mi -> Sol -> Si audio/visual preview.
    /// Each correct key [1-4] draws that note visually out of the Samurai Cat's backpack sack
    /// onto its pedestal until the full Arpeggio awakens the Great Sakura Tree!
    /// </summary>
    public class ResonanceAltar : MonoBehaviour, IInteractable
    {
        [SerializeField] private Renderer[] pedestals = new Renderer[4];

        private bool _active;
        private bool _done;
        private int _nextStep;
        private Coroutine _previewCo;

        private static readonly Color DimColor = new Color(0.22f, 0.22f, 0.30f);
        private static readonly Color HintCyan = new Color(0.45f, 0.92f, 1f);
        private static readonly Color LitGold = new Color(1f, 0.85f, 0.30f);

        public void Configure(Renderer[] peds) => pedestals = peds;

        private void Start() => ResetVisuals();

        public void ActivateAltar()
        {
            _active = true;
            _nextStep = 0;
            PlayPreview();
        }

        public void PlayPreview()
        {
            if (_previewCo != null) StopCoroutine(_previewCo);
            _previewCo = StartCoroutine(PreviewCo());
        }

        private IEnumerator PreviewCo()
        {
            for (int i = 0; i < 4; i++)
            {
                SetPedestal(i, HintCyan, true);
                ArpeggioMusicManager.Instance?.PlayNoteTone((NoteId)i, 0.85f);
                yield return new WaitForSeconds(0.46f);
                SetPedestal(i, i < _nextStep ? LitGold : DimColor, i < _nextStep);
                yield return new WaitForSeconds(0.14f);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!_active || _done) return;
            if (other.TryGetComponent<SamuraiCatController>(out var cat))
                cat.SetNearbyInteractable(this, "[1] Do   [2] Mi   [3] Sol   [4] Si   •   [E] Replay Melody");
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.TryGetComponent<SamuraiCatController>(out var cat))
                cat.ClearNearbyInteractable(this);
        }

        public void Interact(SamuraiCatController player)
        {
            if (!_active || _done) return;
            PlayPreview();
        }

        public void PlayNoteInput(NoteId note, SamuraiCatController player)
        {
            if (!_active || _done) return;

            int idx = (int)note;
            if (idx == _nextStep)
            {
                player.PulseBackpackSack();
                if (pedestals != null && idx < pedestals.Length && pedestals[idx] != null)
                {
                    StartCoroutine(RiseNoteFromSack(player.GetSackWorldPosition(), pedestals[idx].transform.position + Vector3.up * 0.9f, idx));
                }
                else
                {
                    SetPedestal(idx, LitGold, true);
                }

                ArpeggioMusicManager.Instance?.PlayNoteTone(note, 1.0f);
                _nextStep++;

                if (_nextStep >= 4)
                {
                    _done = true;
                    player.ClearNearbyInteractable(this);
                    StartCoroutine(DelayedVictory());
                }
            }
            else
            {
                ArpeggioMusicManager.Instance?.PlayDissonance();
                _nextStep = 0;
                ResetVisuals();
                player.TakeDamage(1, true);
                GameManager.Instance?.ShowSubtleToast("Dissonant order — play [1] Do -> [2] Mi -> [3] Sol -> [4] Si", 2.8f);
            }
        }

        private IEnumerator RiseNoteFromSack(Vector3 from, Vector3 to, int idx)
        {
            var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.transform.position = from;
            orb.transform.localScale = Vector3.one * 0.34f;
            Destroy(orb.GetComponent<Collider>());
            var mr = orb.GetComponent<MeshRenderer>();
            var sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            var mat = new Material(sh);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", LitGold * 2.2f);
            mr.material = mat;

            float t = 0f;
            while (t < 0.36f)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / 0.36f);
                orb.transform.position = Vector3.Lerp(from, to, u) + Vector3.up * (Mathf.Sin(u * Mathf.PI) * 1.2f);
                yield return null;
            }
            SetPedestal(idx, LitGold, true);
            GameFeelManager.Instance?.SpawnSoundRing(to, LitGold, 2.2f, 0.4f);
            Destroy(mat);
            Destroy(orb);
        }

        private IEnumerator DelayedVictory()
        {
            yield return new WaitForSeconds(0.75f);
            GameManager.Instance?.TriggerVictory();
        }

        private void ResetVisuals()
        {
            for (int i = 0; i < 4; i++) SetPedestal(i, DimColor, false);
        }

        private void SetPedestal(int idx, Color c, bool glow)
        {
            if (pedestals == null || idx < 0 || idx >= pedestals.Length || pedestals[idx] == null) return;
            var m = pedestals[idx].material;
            if (m == null) return;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            else m.color = c;
            if (m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", glow ? c * 1.7f : Color.black);
            }
        }
    }
}
