using UnityEngine;
using UnityEngine.UI;

namespace Arpeggio
{
    /// <summary>
    /// Zero-clutter Ori-inspired HUD:
    /// - NO opaque boxes, NO bordered panels, NO permanent control-list text walls.
    /// - Bottom-Center: Floating glowing green Life Orbs (left) | sleek compact Ori Diamond of 4 circular
    ///   Ability Icons (center) | floating glowing cyan Energy Orbs (right).
    /// - Top-Left: Minimal floating 4-Note Pack Emblem showing how many Sacred Notes rest inside the cat's sack.
    /// </summary>
    public class OriHudUI : MonoBehaviour
    {
        [SerializeField] private CanvasGroup hudGroup;
        [SerializeField] private Image[] lifeOrbs = new Image[5];
        [SerializeField] private Image[] energyOrbs = new Image[5];
        [SerializeField] private Image[] abilityRings = new Image[4];
        [SerializeField] private Image[] abilityGlyphs = new Image[4];
        [SerializeField] private Image[] sackNoteDots = new Image[4];

        [SerializeField] private GameObject bossBarRoot;
        [SerializeField] private Text bossNameText;
        [SerializeField] private Image bossHpFill;
        [SerializeField] private Text bossShieldText;

        [SerializeField] private Text promptText;
        [SerializeField] private Text toastText;

        private float _toastTimer;

        private static readonly Color LifeLit = new Color(0.42f, 0.96f, 0.56f, 0.98f);
        private static readonly Color EnergyLit = new Color(0.32f, 0.86f, 1.00f, 0.98f);
        private static readonly Color OrbDim = new Color(0.22f, 0.26f, 0.34f, 0.36f);
        private static readonly Color GoldNote = new Color(1.00f, 0.86f, 0.35f, 1.00f);
        private static readonly Color RingUnlocked = new Color(0.45f, 0.88f, 1.00f, 0.92f);
        private static readonly Color RingLocked = new Color(0.28f, 0.30f, 0.38f, 0.35f);

        public void Bind(
            CanvasGroup group,
            Image[] life, Image[] energy, Image[] rings, Image[] glyphs, Image[] noteDots,
            GameObject bossRoot, Text bossName, Image bossFill, Text bossShield,
            Text prompt, Text toast)
        {
            hudGroup = group;
            lifeOrbs = life;
            energyOrbs = energy;
            abilityRings = rings;
            abilityGlyphs = glyphs;
            sackNoteDots = noteDots;
            bossBarRoot = bossRoot;
            bossNameText = bossName;
            bossHpFill = bossFill;
            bossShieldText = bossShield;
            promptText = prompt;
            toastText = toast;
        }

        private void Start()
        {
            ApplySprites();
            var gm = GameManager.Instance;
            if (gm != null)
            {
                gm.OnStateChanged += Refresh;
                gm.OnSubtleToast += ShowToast;
                gm.OnPromptChanged += ShowPrompt;
            }
            if (promptText != null) promptText.text = string.Empty;
            if (toastText != null) toastText.text = string.Empty;
            if (bossBarRoot != null) bossBarRoot.SetActive(false);
            if (hudGroup != null && gm != null) hudGroup.alpha = gm.IsGameplayActive ? 1f : 0f;
            Refresh();
        }

        private void OnDestroy()
        {
            var gm = GameManager.Instance;
            if (gm != null)
            {
                gm.OnStateChanged -= Refresh;
                gm.OnSubtleToast -= ShowToast;
                gm.OnPromptChanged -= ShowPrompt;
            }
        }

        private void ApplySprites()
        {
            foreach (var img in lifeOrbs) if (img != null) img.sprite = ProceduralUiIcons.GlowOrb;
            foreach (var img in energyOrbs) if (img != null) img.sprite = ProceduralUiIcons.GlowOrb;
            foreach (var img in abilityRings) if (img != null) img.sprite = ProceduralUiIcons.SoftRing;
            foreach (var img in sackNoteDots) if (img != null) img.sprite = ProceduralUiIcons.NoteGlyph;
            if (bossHpFill != null) bossHpFill.sprite = ProceduralUiIcons.WhiteRect;

            Sprite[] glyphs = { ProceduralUiIcons.SlashGlyph, ProceduralUiIcons.DashGlyph, ProceduralUiIcons.ArcGlyph, ProceduralUiIcons.SmashGlyph };
            for (int i = 0; i < abilityGlyphs.Length && i < glyphs.Length; i++)
                if (abilityGlyphs[i] != null) abilityGlyphs[i].sprite = glyphs[i];
        }

        private void Update()
        {
            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.deltaTime;
                if (toastText != null)
                {
                    Color c = toastText.color;
                    c.a = Mathf.Clamp01(_toastTimer / 0.55f);
                    toastText.color = c;
                    if (_toastTimer <= 0f) toastText.text = string.Empty;
                }
            }

            if (hudGroup != null && GameManager.Instance != null)
            {
                float target = GameManager.Instance.IsGameplayActive ? 1f : 0f;
                hudGroup.alpha = Mathf.MoveTowards(hudGroup.alpha, target, Time.unscaledDeltaTime * 4f);
            }
        }

        private void ShowToast(string msg, float dur)
        {
            if (toastText == null) return;
            toastText.text = msg;
            Color c = toastText.color;
            c.a = 1f;
            toastText.color = c;
            _toastTimer = dur;
        }

        private void ShowPrompt(string prompt)
        {
            if (promptText != null) promptText.text = prompt;
        }

        public void Refresh()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;

            var cat = gm.Player != null ? gm.Player : FindAnyObjectByType<SamuraiCatController>();
            if (cat != null)
            {
                for (int i = 0; i < lifeOrbs.Length; i++)
                    if (lifeOrbs[i] != null) lifeOrbs[i].color = i < cat.LifeCells ? LifeLit : OrbDim;

                for (int i = 0; i < energyOrbs.Length; i++)
                    if (energyOrbs[i] != null) energyOrbs[i].color = i < cat.EnergyCells ? EnergyLit : OrbDim;
            }

            for (int i = 0; i < 4; i++)
            {
                bool unlocked = gm.IsAbilityUnlocked((AbilityType)i);
                if (abilityRings[i] != null) abilityRings[i].color = unlocked ? RingUnlocked : RingLocked;
                if (abilityGlyphs[i] != null) abilityGlyphs[i].color = unlocked ? Color.white : new Color(0.55f, 0.58f, 0.65f, 0.35f);

                bool hasNote = gm.HasNote((NoteId)i);
                if (sackNoteDots[i] != null) sackNoteDots[i].color = hasNote ? GoldNote : new Color(0.9f, 0.85f, 0.72f, 0.25f);
            }

            if (bossBarRoot != null)
            {
                var boss = gm.Boss;
                bool show = boss != null && boss.IsActive && !boss.IsDead;
                bossBarRoot.SetActive(show);
                if (show)
                {
                    if (bossNameText != null) bossNameText.text = boss.BossTitle;
                    if (bossHpFill != null) bossHpFill.fillAmount = (float)boss.CurrentHp / Mathf.Max(1, boss.MaxHp);
                    if (bossShieldText != null)
                        bossShieldText.text = !string.IsNullOrEmpty(boss.CurrentDeckStatus)
                            ? boss.CurrentDeckStatus
                            : (boss.HasShield ? $"SILENCE ARMOR ({boss.ShieldHp} HP) — CHORD SMASH [Q]" : string.Empty);
                }
            }
        }
    }
}
