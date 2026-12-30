using System;
using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// Central coordinator for Arpeggio across all 3 scenes (00_MainMenu, 01_MountainSanctuary, 02_BossSanctum):
    /// syncs with persistent ArpeggioSession state, works seamlessly both sequentially and standalone,
    /// drives cutscenes, Sanctum Gate unsealing, Boss encounter, and Resonance Altar victory flow.
    /// </summary>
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
        [SerializeField] private CinemaDirector cinema;
        [SerializeField] private OriWorldMapUI worldMapUI;

        private readonly bool[] _notesInSack = new bool[4];
        private readonly bool[] _discoveredZones = new bool[ArpeggioSession.ZoneCount];
        private bool _windDashUnlocked;
        private bool _spiritArcUnlocked;
        private bool _chordSmashUnlocked;
        private bool _preBossCutscenePlayed;

        public ArpeggioSceneRole SceneRole => sceneRole;
        public bool IsTitleOpen { get; private set; } = true;
        public bool IsCutsceneOpen { get; private set; }
        public bool IsMapOpen { get; private set; }
        public bool IsDialogueOpen { get; private set; }
        public bool IsMenuOpen { get; private set; }
        private int _resumeFrame = -1; // the key that closes a window must not also act in the world

        public void SetDialogueOpen(bool on)
        {
            IsDialogueOpen = on;
            if (!on) _resumeFrame = Time.frameCount + 1;
            NotifyStateChanged();
        }

        public void SetMenuOpen(bool on)
        {
            IsMenuOpen = on;
            if (!on) _resumeFrame = Time.frameCount + 1;
            NotifyStateChanged();
        }
        public bool IsBossDefeated { get; private set; }
        public bool IsVictory { get; private set; }
        public bool IsTransitioning { get; private set; }
        public bool IsGoldHarmonyBossBuffActive => sceneRole == ArpeggioSceneRole.BossSanctum && ArpeggioSession.GoldHarmonyAchieved;

        public bool IsGameplayActive =>
            sceneRole != ArpeggioSceneRole.MainMenu
            && !IsTitleOpen
            && !IsCutsceneOpen
            && !IsMapOpen
            && !IsDialogueOpen
            && !IsMenuOpen
            && Time.frameCount > _resumeFrame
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
        public event Action<string, string> OnZoneTitle;
        public event Action<string> OnHintChanged;

        // Indexed by SanctuaryZone.
        private static readonly (string title, string line)[] ZoneTitles =
        {
            ("SAKURA COURTYARD", "Only Do still remembers the stones under the water."),
            ("KOI LANTERNS", "The boatmen used to find each other in the fog by flute."),
            ("WATERFALL TEMPLE", "The heart of the falls has stopped. Wake the golden bells."),
            ("BAMBOO PASS", "The wind forgot its chord, and something hollow took its place."),
            ("PILLOW TOWN", "The town that sang kittens to sleep can no longer wake them."),
            ("MOONLIT SUMMIT", "The Guardian of Silence is waiting."),
            ("SUMMIT PATH", "Five voices, one lullaby."),
            ("THE ELDER SAKURA", "Older than the lullaby, and waiting to hear it again."),
            ("LANTERN TOWER", "One flame here used to guide every boat home."),
            ("ECHO CAVES", "What is sung down here is never quite forgotten."),
            ("BAMBOO CROWN", "Up here the wind still knows half of the chord."),
            ("MOON WALL", "The old stair fell with the first silence. The stone still rings.")
        };

        private void Awake()
        {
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
                DemoTour.End(); ArpeggioSession.ResetNewRun();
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
                ArpeggioMusicManager.Instance?.EndFilm(); // the opening film fades its song out for the way here; without this the valley stays silent until the first voice
                if (ArpeggioSession.SpawnAtCheckpointOnNextLoad && ArpeggioSession.HasCheckpoint && player != null)
                {
                    ArpeggioSession.SpawnAtCheckpointOnNextLoad = false;
                    // The valley may have grown since the save was made: go to where that spring stands now.
                    Vector3 at = ArpeggioSession.CheckpointPos; foreach (var w in FindObjectsByType<SpiritSaveWell>()) if (w.WellId == ArpeggioSession.CheckpointWellId) at = w.RespawnPosition;
                    ArpeggioSession.SetInitialCheckpoint(ArpeggioSession.CheckpointSceneName, ArpeggioSession.CheckpointWellId, ArpeggioSession.CheckpointWellName, at); // and whoever falls later wakes up there as well
                    player.TeleportAndRestore(at, ArpeggioSession.SavedLifeCells, ArpeggioSession.SavedEnergyCells);
                    ShowSubtleToast($"Welcome back.   *{ArpeggioSession.CheckpointWellName}*", 3.2f);
                }
                else
                {
                    ShowSubtleToast("The old teacher is waiting by the gate.", 4.2f);
                }

                if (CollectedNoteCount >= 5)
                    sanctumGate?.UnsealGate();
            }
            else if (sceneRole == ArpeggioSceneRole.BossSanctum)
            {
                var road = SummitConcert.Instance;
                if (road != null && player != null && !ArpeggioSession.HasFlag(SummitConcert.DoneFlag))
                {
                    // The bridge to the summit is gone. First the song of the five voices, then the Guardian.
                    ArpeggioSession.SpawnAtCheckpointOnNextLoad = false;
                    player.TeleportAndRestore(road.StartPoint, player.LifeCells, player.EnergyCells); player.ShowSteady(); OriFollowCamera.Instance?.SnapImmediate();
                    road.Open(); ShowTitle("THE FIVE VOICES", "The bridge is gone. Only the whole song can build it again.");
                    NotifyStateChanged(); return;
                }
                road?.Skip();

                if (ArpeggioSession.SpawnAtCheckpointOnNextLoad && ArpeggioSession.HasCheckpoint && player != null)
                {
                    ArpeggioSession.SpawnAtCheckpointOnNextLoad = false;
                    // The last well may stand in the valley. Its place means nothing up here, so the cat starts at the arena gate instead.
                    bool here = string.Equals(ArpeggioSession.CheckpointSceneName, SceneBossSanctum, StringComparison.Ordinal) && SamuraiCatController.HasGroundAt(ArpeggioSession.CheckpointPos);
                    player.TeleportAndRestore(here ? ArenaStart : player.transform.position, player.MaxLifeCells, Mathf.Max(3, ArpeggioSession.SavedEnergyCells));
                }

                if (!_preBossCutscenePlayed && boss != null && !boss.IsDead)
                {
                    _preBossCutscenePlayed = true;
                    PlayCutscene(CutsceneId.PreBoss, BeginDuel);
                }
            }

            NotifyStateChanged();
        }

        private float _autoSave;
        private void OnApplicationQuit() { if (sceneRole != ArpeggioSceneRole.MainMenu && !IsVictory) ArpeggioSession.AutoSave(); }

        private void Update()
        {
            if (sceneRole != ArpeggioSceneRole.MainMenu && !IsVictory && !IsMenuOpen) ArpeggioSession.Minutes += Mathf.Min(Time.unscaledDeltaTime, 0.1f) / 60f; // talks, films and falls are part of the journey
            if (IsTransitioning) return;
            if (IsGameplayActive && (_autoSave += Time.deltaTime) > 60f) { _autoSave = 0f; ArpeggioSession.AutoSave(); }
            if (IsDialogueOpen || IsMenuOpen) return;

            if (sceneRole != ArpeggioSceneRole.MainMenu && !IsTitleOpen && !IsCutsceneOpen && !IsVictory)
            {
                if (GameInput.MapDown)
                {
                    ToggleWorldMap();
                }
                else if (IsMapOpen && GameInput.Back)
                {
                    SetMapOpen(false);
                }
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
            CinemaDirector films,
            OriWorldMapUI mapUi)
        {
            player = cat;
            sanctumGate = gate;
            boss = warlord;
            resonanceAltar = altar;
            cinema = films;
            worldMapUI = mapUi;
        }

        /// <summary>The cat stands in the arena. A song that was played well has broken the Guardian's armor before the duel begins.</summary>
        public void ConcertFinished()
        {
            bool gold = ArpeggioSession.GoldHarmonyAchieved; ArpeggioSession.SetFlag(SummitConcert.DoneFlag);
            ArpeggioSession.DiscoverZone(SanctuaryZone.BossSanctum); if (gold) player.RestoreFullVitals();
            ArpeggioSession.SaveCheckpointToDisk(SceneBossSanctum, ArpeggioSession.SummitId, ArpeggioSession.SummitName, ArenaStart, player.LifeCells, player.EnergyCells); // kept quietly: the song never has to be played twice
            NotifyStateChanged();
            StartCoroutine(MeetGuardian());
        }

        private const float ArenaLeft = -4f;
        /// <summary>Just inside the arena gate. There is no spring up here: whoever falls begins the duel again from this spot.</summary>
        private static readonly Vector3 ArenaStart = new Vector3(3.5f, 5.2f, 0f);

        private System.Collections.IEnumerator MeetGuardian()
        {
            yield return new WaitForSeconds(0.25f); while (!IsGameplayActive) yield return null; // the gate falls shut behind the cat, and he is already there
            if (!_preBossCutscenePlayed && boss != null && !boss.IsDead) { _preBossCutscenePlayed = true; PlayCutscene(CutsceneId.PreBoss, BeginDuel); }
        }

        public void BeginDuel()
        {
            // Whatever happened on the way, nobody may ever stand outside the closed arena.
            if (player != null && boss != null && (player.transform.position.x < ArenaLeft || !SamuraiCatController.HasGroundAt(player.transform.position)))
            {
                player.TeleportAndRestore(ArenaStart, player.LifeCells, player.EnergyCells); OriFollowCamera.Instance?.SnapImmediate();
            }
            if (ArpeggioSession.ReachedSecondMovement) ShowSubtleToast("The voices remember how far you came", 3f);
            else if (ArpeggioSession.GoldHarmonyAchieved) ShowSubtleToast("*Golden Harmony!*   His armor is broken, and your blade sings twice as often", 4.2f);
            boss?.ActivateBoss(ArpeggioSession.GoldHarmonyAchieved); NotifyStateChanged();
        }

        public void BeginStoryFromTitle(bool playIntroCutscene = true, int slot = -1)
        {
            ArpeggioSession.ResetNewRun(); if (slot < 0) slot = Mathf.Max(0, ArpeggioSession.FirstFree()); ArpeggioSession.PlayIn(slot);
            PullFromSession();
            ArpeggioMusicManager.Instance?.SyncWithSession();

            IsTitleOpen = false;
            NotifyStateChanged();

            if (sceneRole == ArpeggioSceneRole.MainMenu)
            {
                if (playIntroCutscene && cinema != null)
                {
                    PlayCutscene(CutsceneId.Intro, () => LoadSceneWithFade(SceneMountainSanctuary));
                }
                else
                {
                    LoadSceneWithFade(SceneMountainSanctuary);
                }
                return;
            }

            if (playIntroCutscene && cinema != null)
            {
                PlayCutscene(CutsceneId.Intro, () =>
                {
                    ShowSubtleToast("Do survived in your flute. Find the four missing voices.", 4.2f);
                });
            }
            else
            {
                ShowSubtleToast("Venture East — find the four missing voices.", 3.0f);
            }
        }

        /// <summary>The short demo: the first chapter of the real journey. It is not saved unless the player walks on from its last page.</summary>
        public void BeginDemo()
        {
            ArpeggioSession.ResetNewRun(); ArpeggioSession.PlayNowhere(); DemoTour.Begin(); PullFromSession(); ArpeggioMusicManager.Instance?.SyncWithSession(); IsTitleOpen = false; NotifyStateChanged();
            PlayCutscene(CutsceneId.Intro, () => LoadSceneWithFade(SceneMountainSanctuary));
        }

        /// <summary>The demo carries the cat to another place: nothing can be pressed on the way.</summary>
        public void SetTravelling(bool on) { IsTransitioning = on; if (!on) _resumeFrame = Time.frameCount + 1; NotifyStateChanged(); }

        /// <summary>-1 = the journey that was played last.</summary>
        public void ContinueSavedGame(int slot = -1)
        {
            if (!ArpeggioSession.TryLoadFromDisk(out string targetScene, slot))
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

            ArpeggioSession.SetFlag("well_" + well.WellId);
            string currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            ArpeggioSession.SaveCheckpointToDisk(
                currentScene,
                well.WellId,
                well.WellDisplayName,
                well.RespawnPosition,
                player.LifeCells,
                player.EnergyCells); SavePicture.Take(ArpeggioSession.Slot);

            ArpeggioMusicManager.Instance?.PlayShrineChime();
            GameFeelManager.Instance?.SpawnSoundRing(well.transform.position + Vector3.up * 1.4f, new Color(1f, 0.88f, 0.36f), 4.4f, 0.55f);
            GameFeelManager.Instance?.SpawnSparkBurst(well.transform.position + Vector3.up * 1.5f, new Color(1f, 0.92f, 0.55f), 22, 5.4f, 0.14f);
            ShowSubtleToast(DemoTour.On ? "Life and Energy are full" : ArpeggioSession.HasFlag("knows_spring") ? "*Saved.*   Life and Energy are full" : "*Saved.*   Life and Energy are full. If you fall, you wake up here", ArpeggioSession.HasFlag("knows_spring") ? 3f : 5f); ArpeggioSession.SetFlag("knows_spring");
            NotifyStateChanged();
        }

        public void HandlePlayerDeath()
        {
            if (IsTransitioning || IsVictory) return;

            if (sceneRole == ArpeggioSceneRole.BossSanctum)
            {
                if (DemoTour.On && boss != null && boss.IsActive) DemoTour.BossHp = boss.CurrentHp;
                ArpeggioSession.ResetVitalsForBossRetry();
                ArpeggioSession.SpawnAtCheckpointOnNextLoad = true;
                ShowSubtleToast("The song breaks off. Once more!", 1.4f);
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
                string wellLabel = ArpeggioSession.HasCheckpoint ? ArpeggioSession.CheckpointWellName : "Courtyard Spirit Spring";
                ShowSubtleToast($"Awakened at {wellLabel}", 2.8f);
                NotifyStateChanged();
            });
        }

        /// <summary>Map travel between kindled wells. Life and Energy stay as they are; resting still needs [E] at the well.</summary>
        public void TravelToWell(string wellId, string label, Vector3 position)
        {
            if (IsTransitioning || IsVictory || player == null || player.IsCarried || sceneRole != ArpeggioSceneRole.MountainSanctuary) return;
            SetMapOpen(false);
            IsTransitioning = true;
            NotifyStateChanged();
            ArpeggioMusicManager.Instance?.PlayShrineChime();
            ScreenFader.EnsureInstance().FadeAction(
                () => player.TeleportAndRestore(position, player.LifeCells, player.EnergyCells), 0.35f, 0.45f,
                () =>
                {
                    IsTransitioning = false;
                    GameFeelManager.Instance?.SpawnSoundRing(player.transform.position + Vector3.up, new Color(1f, 0.88f, 0.42f), 4f, 0.6f);
                    ShowSubtleToast(label, 2.4f);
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
            Time.timeScale = 1f; if (!IsVictory) ArpeggioSession.AutoSave();
            ArpeggioSession.ResetNewRun();
            ArpeggioMusicManager.Instance?.SyncWithSession();
            LoadSceneWithFade(SceneMainMenu);
        }

        public void PlayCutscene(CutsceneId id, Action onComplete = null)
        {
            if (cinema == null)
            {
                onComplete?.Invoke();
                return;
            }
            SetMapOpen(false);
            if (player != null) player.ShowSteady();
            IsCutsceneOpen = true;
            NotifyStateChanged();

            cinema.Play(id, () => CloseFilm(onComplete));
        }

        private void CloseFilm(Action onComplete)
        {
            IsCutsceneOpen = false;
            _resumeFrame = Time.frameCount + 1;
            NotifyStateChanged();
            onComplete?.Invoke();
        }

        public void ToggleWorldMap() => SetMapOpen(!IsMapOpen);

        /// <summary>Not on the back of the koi, not while a voice is heard, a skill is given or a lever is pulled, and not on the stage of the song.</summary>
        public bool CanOpenMap => !AbilityShrine.Giving && !(SummitConcert.Instance != null && SummitConcert.Instance.OnStage) && !(player != null && (player.IsCarried || player.Listening || player.Working));

        /// <summary>Time stands still while the map is open: boats, rafts and the steps of the song wait for the cat.</summary>
        public void SetMapOpen(bool open)
        {
            if (IsMapOpen == open || open && !CanOpenMap) return;
            IsMapOpen = open; Time.timeScale = open ? 0f : 1f;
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
            ArpeggioSession.UnlockAbility(ability); ArpeggioSession.AutoSave();

            ArpeggioMusicManager.Instance?.PlayShrineChime();
            if (player != null)
            {
                GameFeelManager.Instance?.SpawnSparkBurst(
                    player.transform.position + Vector3.up * 1.1f,
                    new Color(0.45f, 0.92f, 1f), 18, 5.2f);
            }
            NotifyStateChanged();
        }

        private static readonly string[] JoinLines = { "The *flute* joins the valley's song.", "The *viola* joins the valley's song.", "The *strings* join the valley's song.", "The *harp* joins the valley's song." };

        public void StoreNoteInSack(NoteId note)
        {
            int idx = (int)note;
            if (idx < 0 || idx >= _notesInSack.Length || _notesInSack[idx]) return;

            _notesInSack[idx] = true;
            ArpeggioSession.SetNoteCollected(note); ArpeggioSession.AutoSave();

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
                ShowSubtleToast("Five voices, one breath. The gate at the summit is open.", 4.2f);
            }
            else
            {
                ShowSubtleToast($"*{note}* is home. {total} of 5 voices.", 3.2f);
            }

            NotifyStateChanged();

            if (cinema != null && player != null && note != NoteId.Do && !cinema.IsPlaying)
            {
                SetMapOpen(false); SetPrompt(string.Empty); IsCutsceneOpen = true; NotifyStateChanged();
                player.ShowSteady();
                cinema.PlayVoice(note, player, () => { CloseFilm(null); ArpeggioMusicManager.Instance?.Feature(idx); ShowSubtleToast(JoinLines[idx], 5f); });
            }
        }

        private bool _zoneTitleShown;

        public void EnterZone(SanctuaryZone zone)
        {
            bool changed = CurrentZone != zone || !_zoneTitleShown;
            CurrentZone = zone;
            _discoveredZones[(int)zone] = true;
            if (changed && sceneRole == ArpeggioSceneRole.MountainSanctuary)
            {
                _zoneTitleShown = true;
                OnZoneTitle?.Invoke(ZoneTitles[(int)zone].title, ZoneTitles[(int)zone].line);
            }
            ArpeggioSession.DiscoverZone(zone);
            AtmosphereManager.Instance?.SetZone(zone);
            NotifyStateChanged();

            if (zone == SanctuaryZone.BossSanctum && !_preBossCutscenePlayed && boss != null && !boss.IsDead)
            {
                _preBossCutscenePlayed = true;
                PlayCutscene(CutsceneId.PreBoss, BeginDuel);
            }
        }

        public void HandleBossDefeated()
        {
            if (IsBossDefeated) return;
            IsBossDefeated = true;
            ArpeggioMusicManager.Instance?.SetBossDefeated();
            TriggerVictory();
        }

        public void TriggerVictory()
        {
            if (IsVictory) return;
            IsVictory = true;
            // The story is told, the valley stays open: this journey goes on at the summit gate.
            ArpeggioSession.SetFlag(ArpeggioSession.FinishedFlag); ArpeggioSession.ReachedSecondMovement = false; ArpeggioSession.ResetVitalsForBossRetry();
            ArpeggioSession.SaveCheckpointToDisk(SceneMountainSanctuary, "SummitGateWell", "Summit Gate Spirit Spring", new Vector3(897f, 92.4f, 0f), ArpeggioSession.SavedLifeCells, ArpeggioSession.SavedEnergyCells);
            AtmosphereManager.Instance?.TriggerFullBloom();
            NotifyStateChanged();

            PlayCutscene(CutsceneId.Victory, () =>
            {
                ArpeggioMusicManager.Instance?.PlayVictoryArpeggio();
                NotifyStateChanged();
            });
        }

        /// <summary>Large words in the middle of the screen, like the name of a region.</summary>
        public void ShowTitle(string title, string line) => OnZoneTitle?.Invoke(title, line);

        public void ShowSubtleToast(string message, float duration = 2.6f)
        {
            OnSubtleToast?.Invoke(message, duration);
        }

        private object _hintOwner;
        private string _hint = string.Empty;

        /// <summary>One teaching line at the bottom of the screen. Only the spot that set it can clear it.</summary>
        public void SetHint(object owner, string text)
        {
            text ??= string.Empty;
            if (text.Length == 0 && _hintOwner != owner) return;
            if (_hint == text) return;
            _hintOwner = owner;
            _hint = text;
            OnHintChanged?.Invoke(text);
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

            // [R] in the valley: back to the last Spirit Well. A new game starts only from the title screen.
            HandlePlayerDeath();
        }
    }
}
