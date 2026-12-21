using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Arpeggio
{
    /// <summary>
    /// Central coordinator for Arpeggio across all 3 scenes (00_MainMenu, 01_MountainSanctuary, 02_BossSanctum):
    /// syncs with persistent ArpeggioSession state, works seamlessly both sequentially and standalone,
    /// drives cutscenes, Sanctum Gate unsealing, Boss encounter, and Resonance Altar victory flow.
    /// </summary>
    [DefaultExecutionOrder(-9000)]
    public class GameManager : MonoBehaviour
    {
        public const string SceneMainMenu = "00_MainMenu";
        public const string SceneMountainSanctuary = "01_MountainSanctuary";
        public const string SceneBossSanctum = "02_BossSanctum";

        public static GameManager Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticInstance() => Instance = null;

        [Header("Scene Identity")]
        [SerializeField] private ArpeggioSceneRole sceneRole = ArpeggioSceneRole.MountainSanctuary;

        [Header("Scene Links")]
        [SerializeField] private SamuraiCatController player;
        [SerializeField] private SanctumGate sanctumGate;
        [SerializeField] private WarlordBossController boss;
        [SerializeField] private ResonanceAltar resonanceAltar;
        [SerializeField] private LayeredMangaCutsceneUI cutsceneUI;
        [SerializeField] private OriWorldMapUI worldMapUI;
        [SerializeField] private BambooFluteRhythmUI rhythmUI;

        private readonly bool[] _notesInSack = new bool[4];
        private readonly bool[] _discoveredZones = new bool[6];
        private bool _windDashUnlocked;
        private bool _spiritArcUnlocked;
        private bool _chordSmashUnlocked;
        private bool _preBossCutscenePlayed;

        public ArpeggioSceneRole SceneRole => sceneRole;
        public bool IsTitleOpen { get; private set; } = true;
        public bool IsCutsceneOpen { get; private set; }
        public bool IsRhythmOpen { get; private set; }
        public bool IsMapOpen { get; private set; }
        public bool IsBossDefeated { get; private set; }
        public bool IsVictory { get; private set; }
        public bool IsTransitioning { get; private set; }
        public bool IsGoldHarmonyBossBuffActive => sceneRole == ArpeggioSceneRole.BossSanctum && ArpeggioSession.GoldHarmonyAchieved;

        public bool IsGameplayActive =>
            sceneRole != ArpeggioSceneRole.MainMenu
            && !IsTitleOpen
            && !IsCutsceneOpen
            && !IsRhythmOpen
            && !IsMapOpen
            && !IsVictory
            && !IsTransitioning;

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
            if (gameObject.scene.name == SceneMainMenu)
            {
                CitySpiritsPlayer.Launch(gameObject);
                return;
            }
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            InitializeForSceneRole();
        }

        private void InitializeForSceneRole()
        {
            if (sceneRole == ArpeggioSceneRole.MainMenu)
            {
                IsTitleOpen = true;
                CurrentZone = SanctuaryZone.Courtyard;
                ArpeggioSession.ResetNewRun();
            }
            else if (sceneRole == ArpeggioSceneRole.MountainSanctuary)
            {
                IsTitleOpen = false;
                CurrentZone = SanctuaryZone.Courtyard;
                if (!ArpeggioSession.HasActiveSession)
                    ArpeggioSession.ResetNewRun();
            }
            else // BossSanctum
            {
                IsTitleOpen = false;
                CurrentZone = SanctuaryZone.BossSanctum;
                if (!ArpeggioSession.HasActiveSession)
                    ArpeggioSession.GrantBossStandaloneLoadout();
                else
                {
                    ArpeggioSession.EnsureAllNotesInSack();
                    ArpeggioSession.DiscoverZone(SanctuaryZone.BossSanctum);
                }
            }

            PullFromSession();
        }

        private void PullFromSession()
        {
            for (int i = 0; i < _notesInSack.Length; i++)
                _notesInSack[i] = ArpeggioSession.NotesInSack[i];
            for (int i = 0; i < _discoveredZones.Length; i++)
                _discoveredZones[i] = ArpeggioSession.DiscoveredZones[i];

            _windDashUnlocked = ArpeggioSession.WindDashUnlocked;
            _spiritArcUnlocked = ArpeggioSession.SpiritArcUnlocked;
            _chordSmashUnlocked = ArpeggioSession.ChordSmashUnlocked;
        }

        private void Start()
        {
            ArpeggioMusicManager.Instance?.SyncWithSession();
            AtmosphereManager.Instance?.SetZone(CurrentZone);
            AtmosphereManager.Instance?.OnNoteAwakened(CollectedNoteCount - 1);

            if (sceneRole == ArpeggioSceneRole.MountainSanctuary)
            {
                if (ArpeggioSession.SpawnAtCheckpointOnNextLoad && ArpeggioSession.HasCheckpoint && player != null)
                {
                    ArpeggioSession.SpawnAtCheckpointOnNextLoad = false;
                    player.TeleportAndRestore(ArpeggioSession.CheckpointPos, ArpeggioSession.SavedLifeCells, ArpeggioSession.SavedEnergyCells);
                    ShowSubtleToast($"Loaded Save — {ArpeggioSession.CheckpointWellName}", 3.2f);
                }
                else
                {
                    ShowSubtleToast("Venture East — kindle Spirit Wells [E] to save progress.", 3.8f);
                }

                if (CollectedNoteCount >= 5)
                    sanctumGate?.UnsealGate();
            }
            else if (sceneRole == ArpeggioSceneRole.BossSanctum)
            {
                if (ArpeggioSession.SpawnAtCheckpointOnNextLoad && ArpeggioSession.HasCheckpoint && player != null)
                {
                    ArpeggioSession.SpawnAtCheckpointOnNextLoad = false;
                    player.TeleportAndRestore(ArpeggioSession.CheckpointPos, player.MaxLifeCells, Mathf.Max(3, ArpeggioSession.SavedEnergyCells));
                }

                if (!_preBossCutscenePlayed && boss != null && !boss.IsDead)
                {
                    _preBossCutscenePlayed = true;
                    PlayCutscene(CutsceneId.PreBoss, BeginPreBossRhythmPhase);
                }
            }

            NotifyStateChanged();
        }

        private bool showGuide;

        private void OnGUI()
        {
            if (!IsGameplayActive) return;
            var matrix = GUI.matrix;
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float cx = Screen.width / scale / 2f;
            float bottom = Screen.height / scale;
            var style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 16, fontStyle = FontStyle.Bold };
            style.normal.textColor = new Color(1f, .92f, .72f);
            void Panel(Rect area, string message)
            {
                Color old = GUI.color;
                GUI.color = new Color(.045f, .035f, .105f, .82f);
                GUI.DrawTexture(area, Texture2D.whiteTexture);
                GUI.color = old;
                GUI.Label(area, message, style);
            }
            Panel(new Rect(cx - 180, 14, 360, 35), $"Do   •   Notes {CollectedNoteCount}/5      [H] Guide    [M] Map");
            Panel(new Rect(cx - 233, bottom - 30, 466, 29), "J   Slash       K   Arc       L   Dash       Q   Smash");
            if (showGuide)
                Panel(new Rect(cx - 305, 75, 610, 150),
                    "THE LOST VOICES     •     [H] Close\nA / D   Move     Space or W   Jump twice     E   Shrine / Save\nJ or LMB   Slash +1      K or RMB   Arc -1 (Golden Bell)\nL or Shift   Dash -1      Q   Break guard -2\nRestore Re, Mi, Sol and La. Play D / F / Space / J / K at the summit.");
            GUI.matrix = matrix;
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || IsTransitioning) return;
            if (IsGameplayActive && kb.hKey.wasPressedThisFrame) showGuide = !showGuide;
            if (IsRhythmOpen) return;

            if (sceneRole != ArpeggioSceneRole.MainMenu && !IsTitleOpen && !IsCutsceneOpen && !IsVictory)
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

        public void ConfigureSceneRole(ArpeggioSceneRole role)
        {
            sceneRole = role;
        }

        public void ConfigureSceneRefs(
            SamuraiCatController cat,
            SanctumGate gate,
            WarlordBossController warlord,
            ResonanceAltar altar,
            LayeredMangaCutsceneUI cutscene,
            OriWorldMapUI mapUi,
            BambooFluteRhythmUI fluteRhythm = null)
        {
            player = cat;
            sanctumGate = gate;
            boss = warlord;
            resonanceAltar = altar;
            cutsceneUI = cutscene;
            worldMapUI = mapUi;
            rhythmUI = fluteRhythm;
        }

        public void BeginPreBossRhythmPhase()
        {
            if (rhythmUI == null)
            {
                ArpeggioSession.GoldHarmonyAchieved = false;
                boss?.ActivateBoss(false);
                NotifyStateChanged();
                return;
            }

            SetMapOpen(false);
            IsRhythmOpen = true;
            NotifyStateChanged();

            rhythmUI.BeginRhythmPhase((hits, isGoldHarmony) =>
            {
                IsRhythmOpen = false;
                ArpeggioSession.LastHarmonyHits = hits;
                ArpeggioSession.GoldHarmonyAchieved = isGoldHarmony;

                if (isGoldHarmony && player != null)
                {
                    player.RestoreFullVitals();
                    ShowSubtleToast("GOLDEN HARMONY! Silence Armor Shattered • 5/5 Energy • 50% Crit!", 4.2f);
                }
                else
                {
                    ShowSubtleToast("Guardian of Silence keeps Silence Armor — Break it with Chord Smash [Q]!", 4.0f);
                }

                boss?.ActivateBoss(isGoldHarmony);
                NotifyStateChanged();
            });
        }

        public void BeginStoryFromTitle(bool playIntroCutscene = true)
        {
            ArpeggioSession.ResetNewRun();
            PullFromSession();
            ArpeggioMusicManager.Instance?.SyncWithSession();

            IsTitleOpen = false;
            NotifyStateChanged();

            if (sceneRole == ArpeggioSceneRole.MainMenu)
            {
                if (playIntroCutscene && cutsceneUI != null)
                {
                    PlayCutscene(CutsceneId.Intro, () => LoadSceneWithFade(SceneMountainSanctuary));
                }
                else
                {
                    LoadSceneWithFade(SceneMountainSanctuary);
                }
                return;
            }

            if (playIntroCutscene && cutsceneUI != null)
            {
                PlayCutscene(CutsceneId.Intro, () =>
                {
                    ShowSubtleToast("Do survived in your flute. Find the four missing voices.", 3.6f);
                });
            }
            else
            {
                ShowSubtleToast("Venture East — recover the 4 Sacred Notes.", 3.0f);
            }
        }

        public void ContinueSavedGame()
        {
            if (!ArpeggioSession.TryLoadFromDisk(out string targetScene))
            {
                BeginStoryFromTitle(true);
                return;
            }

            PullFromSession();
            ArpeggioMusicManager.Instance?.SyncWithSession();
            IsTitleOpen = false;
            NotifyStateChanged();
            LoadSceneWithFade(targetScene);
        }

        public void ActivateSpiritWell(SpiritSaveWell well)
        {
            if (well == null || player == null) return;

            // Dim any other Spirit Wells and illuminate this active Sanctuary checkpoint
            var allWells = FindObjectsByType<SpiritSaveWell>();
            for (int i = 0; i < allWells.Length; i++)
            {
                if (allWells[i] != null)
                    allWells[i].SetVisualActive(allWells[i] == well);
            }

            player.RestoreFullVitals();

            string currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            ArpeggioSession.SaveCheckpointToDisk(
                currentScene,
                well.WellId,
                well.WellDisplayName,
                well.RespawnPosition,
                player.LifeCells,
                player.EnergyCells);

            ArpeggioMusicManager.Instance?.PlayShrineChime();
            GameFeelManager.Instance?.SpawnSoundRing(well.transform.position + Vector3.up * 1.4f, new Color(1f, 0.88f, 0.36f), 4.4f, 0.55f);
            GameFeelManager.Instance?.SpawnSparkBurst(well.transform.position + Vector3.up * 1.5f, new Color(1f, 0.92f, 0.55f), 22, 5.4f, 0.14f);
            ShowSubtleToast($"Progress Saved — {well.WellDisplayName} (Life & Energy Restored)", 3.2f);
            NotifyStateChanged();
        }

        public void HandlePlayerDeath()
        {
            if (IsTransitioning || IsVictory) return;

            if (sceneRole == ArpeggioSceneRole.BossSanctum)
            {
                ArpeggioSession.ResetVitalsForBossRetry();
                ArpeggioSession.SpawnAtCheckpointOnNextLoad = true;
                ShowSubtleToast($"Defeated — Returning to {ArpeggioSession.CheckpointWellName}...", 1.4f);
                LoadSceneWithFade(SceneBossSanctum);
                return;
            }

            string currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (ArpeggioSession.HasCheckpoint && !string.Equals(ArpeggioSession.CheckpointSceneName, currentScene, StringComparison.Ordinal))
            {
                ArpeggioSession.SpawnAtCheckpointOnNextLoad = true;
                LoadSceneWithFade(ArpeggioSession.CheckpointSceneName);
                return;
            }

            IsTransitioning = true;
            SetMapOpen(false);
            NotifyStateChanged();

            ScreenFader.EnsureInstance().FadeAction(() =>
            {
                if (player != null)
                {
                    Vector3 respawnPos = ArpeggioSession.HasCheckpoint
                        ? ArpeggioSession.CheckpointPos
                        : new Vector3(-3.0f, 0.8f, 0f);
                    player.TeleportAndRestore(respawnPos, player.MaxLifeCells, player.MaxEnergyCells);
                }
            }, 0.40f, 0.45f, () =>
            {
                IsTransitioning = false;
                string wellLabel = ArpeggioSession.HasCheckpoint ? ArpeggioSession.CheckpointWellName : "Courtyard Spirit Well";
                ShowSubtleToast($"Awakened at {wellLabel}", 2.8f);
                NotifyStateChanged();
            });
        }

        public void LoadSceneWithFade(string sceneName)
        {
            if (IsTransitioning || string.IsNullOrEmpty(sceneName)) return;
            IsTransitioning = true;
            SetMapOpen(false);
            if (player != null && sceneRole == ArpeggioSceneRole.MountainSanctuary)
                ArpeggioSession.SavePlayerVitals(player);

            NotifyStateChanged();
            ScreenFader.EnsureInstance().TransitionToScene(sceneName);
        }

        public void ReturnToMainMenu()
        {
            Time.timeScale = 1f;
            ArpeggioSession.ResetNewRun();
            ArpeggioMusicManager.Instance?.SyncWithSession();
            LoadSceneWithFade(SceneMainMenu);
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
            if (note == NoteId.Do) return true;
            int idx = (int)note;
            return idx >= 0 && idx < _notesInSack.Length && _notesInSack[idx];
        }

        public int CollectedNoteCount
        {
            get
            {
                int c = 1; // Do is always carried.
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
            ArpeggioSession.UnlockAbility(ability);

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
            ArpeggioSession.SetNoteCollected(note);

            ArpeggioMusicManager.Instance?.PlayNoteTone(note, 0.9f);
            ArpeggioMusicManager.Instance?.UnlockNoteLayer(idx);
            AtmosphereManager.Instance?.OnNoteAwakened(CollectedNoteCount - 1);

            if (player != null)
            {
                player.PulseBackpackSack();
                GameFeelManager.Instance?.SpawnSparkBurst(
                    player.GetSackWorldPosition(),
                    new Color(1f, 0.86f, 0.34f), 20, 4.8f);
            }

            int total = CollectedNoteCount;
            if (total >= 5)
            {
                sanctumGate?.UnsealGate();
                ArpeggioMusicManager.Instance?.PlayGateUnseal();
                ShowSubtleToast($"Note {note} recovered (5/5) — Enter the Sanctum Gate to play your Bamboo Flute!", 4.2f);
            }
            else
            {
                string[] layerNames = { "Bamboo Flute", "Taiko Drums", "Koto Strings", "Temple Chimes" };
                string layerLabel = idx >= 0 && idx < layerNames.Length ? layerNames[idx] : "Harmony";
                ShowSubtleToast($"Note {note} recovered ({total}/5) — {layerLabel} layer awakened!", 3.2f);
            }

            NotifyStateChanged();
        }

        public void EnterZone(SanctuaryZone zone)
        {
            CurrentZone = zone;
            _discoveredZones[(int)zone] = true;
            ArpeggioSession.DiscoverZone(zone);
            AtmosphereManager.Instance?.SetZone(zone);
            NotifyStateChanged();

            if (zone == SanctuaryZone.BossSanctum && !_preBossCutscenePlayed && boss != null && !boss.IsDead)
            {
                _preBossCutscenePlayed = true;
                PlayCutscene(CutsceneId.PreBoss, BeginPreBossRhythmPhase);
            }
        }

        public void HandleBossDefeated()
        {
            if (IsBossDefeated) return;
            IsBossDefeated = true;
            ArpeggioMusicManager.Instance?.SetBossDefeated();
            ShowSubtleToast("The Guardian of Silence falls — music and color return to the valley!", 4.2f);
            TriggerVictory();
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
            if (IsVictory || sceneRole == ArpeggioSceneRole.MainMenu)
            {
                ReturnToMainMenu();
                return;
            }

            if (sceneRole == ArpeggioSceneRole.BossSanctum)
            {
                ArpeggioSession.ResetVitalsForBossRetry();
                ArpeggioMusicManager.Instance?.SyncWithSession();
                LoadSceneWithFade(SceneBossSanctum);
                return;
            }

            ArpeggioSession.ResetNewRun();
            ArpeggioMusicManager.Instance?.SyncWithSession();
            LoadSceneWithFade(SceneMountainSanctuary);
        }

        private static string FormatAbility(AbilityType ability)
        {
            switch (ability)
            {
                case AbilityType.WindDash: return "Wind Dash [Shift / L]";
                case AbilityType.SpiritArc: return "Spirit Arc [RMB / K]";
                case AbilityType.ChordSmash: return "Chord Smash [Q]";
                default: return "Spirit Slash [LMB / J]";
            }
        }
    }
}
