using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Arpeggio
{
    /// <summary>
    /// Central coordinator for Arpeggio: tracks the 4 Sacred Notes stored inside the Samurai Cat's
    /// woven backpack sack, unlocked Ori-style abilities, discovered map zones, story cutscenes,
    /// Boss encounter, and Resonance Altar victory flow.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Scene Links")]
        [SerializeField] private SamuraiCatController player;
        [SerializeField] private SanctumGate sanctumGate;
        [SerializeField] private WarlordBossController boss;
        [SerializeField] private ResonanceAltar resonanceAltar;
        [SerializeField] private LayeredMangaCutsceneUI cutsceneUI;
        [SerializeField] private OriWorldMapUI worldMapUI;

        private readonly bool[] _notesInSack = new bool[4];
        private readonly bool[] _discoveredZones = new bool[6];
        private bool _windDashUnlocked;
        private bool _spiritArcUnlocked;
        private bool _chordSmashUnlocked;
        private bool _preBossCutscenePlayed;

        public bool IsTitleOpen { get; private set; } = true;
        public bool IsCutsceneOpen { get; private set; }
        public bool IsMapOpen { get; private set; }
        public bool IsBossDefeated { get; private set; }
        public bool IsVictory { get; private set; }

        public bool IsGameplayActive => !IsTitleOpen && !IsCutsceneOpen && !IsMapOpen && !IsVictory;

        public SanctuaryZone CurrentZone { get; private set; } = SanctuaryZone.Courtyard;
        public SamuraiCatController Player => player;
        public WarlordBossController Boss => boss;
        public ResonanceAltar Altar => resonanceAltar;
        public SanctumGate Gate => sanctumGate;

        public event Action OnStateChanged;
        public event Action<string, float> OnSubtleToast;
        public event Action<string> OnPromptChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            _discoveredZones[(int)SanctuaryZone.Courtyard] = true;
        }

        private void Start()
        {
            NotifyStateChanged();
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (!IsTitleOpen && !IsCutsceneOpen && !IsVictory)
            {
                if (kb.mKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame)
                {
                    ToggleWorldMap();
                }
                else if (IsMapOpen && kb.escapeKey.wasPressedThisFrame)
                {
                    SetMapOpen(false);
                }
            }

            if (IsGameplayActive && kb.rKey.wasPressedThisFrame)
            {
                ResetRun();
            }
        }

        public void ConfigureSceneRefs(
            SamuraiCatController cat,
            SanctumGate gate,
            WarlordBossController warlord,
            ResonanceAltar altar,
            LayeredMangaCutsceneUI cutscene,
            OriWorldMapUI mapUi)
        {
            player = cat;
            sanctumGate = gate;
            boss = warlord;
            resonanceAltar = altar;
            cutsceneUI = cutscene;
            worldMapUI = mapUi;
        }

        public void BeginStoryFromTitle(bool playIntroCutscene = true)
        {
            IsTitleOpen = false;
            if (playIntroCutscene && cutsceneUI != null)
            {
                PlayCutscene(CutsceneId.Intro, () =>
                {
                    ShowSubtleToast("Venture East — recover the 4 Sacred Notes for your pack.", 3.6f);
                });
            }
            else
            {
                ShowSubtleToast("Venture East — recover the 4 Sacred Notes.", 3.0f);
            }
            NotifyStateChanged();
        }

        public void PlayCutscene(CutsceneId id, Action onComplete = null)
        {
            if (cutsceneUI == null)
            {
                onComplete?.Invoke();
                return;
            }
            SetMapOpen(false);
            IsCutsceneOpen = true;
            NotifyStateChanged();

            cutsceneUI.PlayCutscene(id, () =>
            {
                IsCutsceneOpen = false;
                NotifyStateChanged();
                onComplete?.Invoke();
            });
        }

        public void ToggleWorldMap() => SetMapOpen(!IsMapOpen);

        public void SetMapOpen(bool open)
        {
            if (IsMapOpen == open) return;
            IsMapOpen = open;
            if (worldMapUI != null)
                worldMapUI.SetMapVisible(open);
            NotifyStateChanged();
        }

        public bool HasNote(NoteId note)
        {
            int idx = (int)note;
            return idx >= 0 && idx < _notesInSack.Length && _notesInSack[idx];
        }

        public int CollectedNoteCount
        {
            get
            {
                int c = 0;
                for (int i = 0; i < _notesInSack.Length; i++)
                    if (_notesInSack[i]) c++;
                return c;
            }
        }

        public bool IsZoneDiscovered(SanctuaryZone zone)
        {
            int idx = (int)zone;
            return idx >= 0 && idx < _discoveredZones.Length && _discoveredZones[idx];
        }

        public bool IsAbilityUnlocked(AbilityType ability)
        {
            switch (ability)
            {
                case AbilityType.SpiritSlash: return true;
                case AbilityType.WindDash: return _windDashUnlocked;
                case AbilityType.SpiritArc: return _spiritArcUnlocked;
                case AbilityType.ChordSmash: return _chordSmashUnlocked;
                default: return false;
            }
        }

        public void UnlockAbility(AbilityType ability)
        {
            switch (ability)
            {
                case AbilityType.WindDash: _windDashUnlocked = true; break;
                case AbilityType.SpiritArc: _spiritArcUnlocked = true; break;
                case AbilityType.ChordSmash: _chordSmashUnlocked = true; break;
            }

            ArpeggioMusicManager.Instance?.PlayShrineChime();
            if (player != null)
            {
                GameFeelManager.Instance?.SpawnSparkBurst(
                    player.transform.position + Vector3.up * 1.1f,
                    new Color(0.45f, 0.92f, 1f), 18, 5.2f);
            }
            ShowSubtleToast($"Learned {FormatAbility(ability)}", 2.8f);
            NotifyStateChanged();
        }

        public void StoreNoteInSack(NoteId note)
        {
            int idx = (int)note;
            if (idx < 0 || idx >= _notesInSack.Length || _notesInSack[idx]) return;

            _notesInSack[idx] = true;
            ArpeggioMusicManager.Instance?.PlayNoteTone(note, 0.9f);
            ArpeggioMusicManager.Instance?.UnlockNoteLayer(idx);
            AtmosphereManager.Instance?.OnNoteAwakened(CollectedNoteCount);

            if (player != null)
            {
                player.PulseBackpackSack();
                GameFeelManager.Instance?.SpawnSparkBurst(
                    player.GetSackWorldPosition(),
                    new Color(1f, 0.86f, 0.34f), 20, 4.8f);
            }

            int total = CollectedNoteCount;
            if (total >= 4)
            {
                sanctumGate?.UnsealGate();
                ArpeggioMusicManager.Instance?.PlayGateUnseal();
                ShowSubtleToast($"Note {note} stored in pack (4/4) — The Sanctum Gate opens!", 4.0f);
            }
            else
            {
                ShowSubtleToast($"Note {note} stored in pack ({total}/4)", 2.8f);
            }

            NotifyStateChanged();
        }

        public void EnterZone(SanctuaryZone zone)
        {
            CurrentZone = zone;
            _discoveredZones[(int)zone] = true;
            AtmosphereManager.Instance?.SetZone(zone);
            NotifyStateChanged();

            if (zone == SanctuaryZone.BossSanctum && !_preBossCutscenePlayed && boss != null && !boss.IsDead)
            {
                _preBossCutscenePlayed = true;
                PlayCutscene(CutsceneId.PreBoss, () =>
                {
                    boss.ActivateBoss();
                    ShowSubtleToast("Shogun Kurokiba — Break his guard with Chord Smash [Q]", 3.8f);
                    NotifyStateChanged();
                });
            }
        }

        public void HandleBossDefeated()
        {
            if (IsBossDefeated) return;
            IsBossDefeated = true;
            ArpeggioMusicManager.Instance?.SetBossDefeated();
            resonanceAltar?.ActivateAltar();
            ShowSubtleToast("The Silence fades — play Do, Mi, Sol, Si [1-4] at the Altar.", 4.5f);
            NotifyStateChanged();
        }

        public void TriggerVictory()
        {
            if (IsVictory) return;
            IsVictory = true;
            ArpeggioMusicManager.Instance?.PlayVictoryArpeggio();
            AtmosphereManager.Instance?.TriggerFullBloom();
            NotifyStateChanged();

            PlayCutscene(CutsceneId.Victory, () =>
            {
                NotifyStateChanged();
            });
        }

        public void ShowSubtleToast(string message, float duration = 2.6f)
        {
            OnSubtleToast?.Invoke(message, duration);
        }

        public void SetPrompt(string prompt)
        {
            OnPromptChanged?.Invoke(prompt ?? string.Empty);
        }

        public void NotifyStateChanged()
        {
            OnStateChanged?.Invoke();
        }

        public void ResetRun()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private static string FormatAbility(AbilityType ability)
        {
            switch (ability)
            {
                case AbilityType.WindDash: return "Wind Dash [Shift]";
                case AbilityType.SpiritArc: return "Spirit Arc [RMB]";
                case AbilityType.ChordSmash: return "Chord Smash [Q]";
                default: return "Spirit Slash [LMB]";
            }
        }
    }
}
