using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// Cross-scene persistent session state + JSON disk save for Ori-style Spirit Well checkpoints.
    /// Carries unlocked Ori abilities, Sacred Notes stored in Kuro-Neko's woven backpack sack,
    /// discovered map zones, player vitals, and last Kindled Spirit Well respawn point.
    /// </summary>
    public static class ArpeggioSession
    {
        [Serializable]
        private class SavePayload
        {
            public string sceneName;
            public string wellId;
            public string wellName;
            public float posX;
            public float posY;
            public bool[] notes = new bool[4];
            public bool[] zones = new bool[ZoneCount];
            public List<string> flags = new List<string>();
            public string explored = "", seen = "";
            public int echoes;
            public List<string> counterNames = new List<string>();
            public List<int> counterValues = new List<int>();
            public float minutes;
            public bool windDash;
            public bool spiritArc;
            public bool chordSmash;
            public int lifeCells = 5;
            public int energyCells = 5;
            public long savedAt; // UTC ticks
        }

        public const int ZoneCount = 12;

        // v2: the valley was rebuilt, so positions in older saves no longer exist. Old files are left alone.
        // The first place keeps the name from the time when there was only one.
        public const int SlotCount = 4;
        /// <summary>The journey being played.</summary>
        public static int Slot { get; private set; }
        /// <summary>True once a journey was opened from the title screen. Without it nothing is saved by itself.</summary>
        public static bool Playing { get; private set; }
        private static string _folder;
        /// <summary>Started with "-journeys name", the game keeps its saves in a folder of their own: testers never touch real ones.</summary>
        private static string Folder
        {
            get
            {
                if (_folder != null) return _folder; _folder = Application.persistentDataPath; var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-journeys");
                if (i >= 0 && i + 1 < a.Length) { string n = Path.GetFileName(a[i + 1]); if (!string.IsNullOrEmpty(n)) { _folder = Path.Combine(_folder, n); Directory.CreateDirectory(_folder); } } return _folder;
            }
        }
        private static string PathOf(int slot) => Path.Combine(Folder, slot == 0 ? "arpeggio_save_v2.json" : $"arpeggio_save_v2_{slot + 1}.json");
        public static string PictureOf(int slot) => Path.Combine(Folder, $"arpeggio_picture_{slot + 1}.jpg");

        /// <summary>What a save card shows.</summary>
        public class SlotInfo { public int slot, voices, echoes; public string wellId, wellName; public float minutes; public DateTime when; public bool finished; public bool[] notes; }

        /// <summary>A run that belongs to no place: the short demo.</summary>
        public static void PlayNowhere() => Playing = false;
        public static void PlayIn(int slot) { Slot = Mathf.Clamp(slot, 0, SlotCount - 1); Playing = true; }
        /// <summary>A place counts as taken only if its journey can really be opened.</summary>
        public static bool HasSlot(int slot) => Read(slot) != null;

        /// <summary>Reads a file, and its safety copy if the file is damaged.</summary>
        private static SavePayload Read(int slot)
        {
            foreach (string path in new[] { PathOf(slot), PathOf(slot) + ".bak" })
            {
                try { if (File.Exists(path)) { var p = JsonUtility.FromJson<SavePayload>(File.ReadAllText(path)); if (p != null && !string.IsNullOrEmpty(p.wellId)) return p; } }
                catch (Exception ex) { Debug.LogWarning($"[ArpeggioSession] Could not read {Path.GetFileName(path)}: {ex.Message}"); }
            }
            return null;
        }

        /// <summary>Null if this place is empty.</summary>
        public static SlotInfo Look(int slot)
        {
            var p = Read(slot); if (p == null) return null; int v = 1; foreach (bool n in p.notes) if (n) v++; DateTime when;
            try { when = p.savedAt > 0 ? new DateTime(p.savedAt, DateTimeKind.Utc).ToLocalTime() : File.GetLastWriteTime(PathOf(slot)); } catch { when = DateTime.MinValue; }
            return new SlotInfo { slot = slot, voices = v, echoes = p.echoes, wellId = p.wellId, wellName = p.wellName, minutes = p.minutes, when = when, notes = p.notes, finished = p.flags != null && p.flags.Contains(FinishedFlag) };
        }

        /// <summary>The journey that was played last, or -1.</summary>
        public static int LastPlayed() { int best = -1; var t = DateTime.MinValue; for (int i = 0; i < SlotCount; i++) { var s = Look(i); if (s != null && (best < 0 || s.when > t)) { best = i; t = s.when; } } return best; }
        public static int FirstFree() { for (int i = 0; i < SlotCount; i++) if (!HasSlot(i)) return i; return -1; }

        /// <summary>Empties a place. The file is only renamed, so a mistake can still be undone by hand.</summary>
        public static void Clear(int slot)
        {
            try { string f = PathOf(slot), gone = f + ".deleted"; if (File.Exists(f)) { if (File.Exists(gone)) File.Delete(gone); File.Move(f, gone); } if (File.Exists(f + ".bak")) File.Delete(f + ".bak"); if (File.Exists(PictureOf(slot))) File.Delete(PictureOf(slot)); }
            catch (Exception ex) { Debug.LogWarning($"[ArpeggioSession] Could not clear a save: {ex.Message}"); }
        }

        public const string FinishedFlag = "song_whole";

        public static bool HasActiveSession { get; private set; }
        public static readonly bool[] NotesInSack = new bool[4];
        public static readonly bool[] DiscoveredZones = new bool[ZoneCount];

        // Things that stay changed in the world: raised bridge, rung bells, woken kittens.
        // Quest progress, learned techniques.
        private static readonly Dictionary<string, int> Counters = new Dictionary<string, int>();
        public static int Count(string id) => Counters.TryGetValue(id, out int v) ? v : 0;
        public static void Add(string id, int n) => Counters[id] = Count(id) + n;
        public static int Echoes { get; private set; }
        public static void AddEchoes(int n) => Echoes += n;
        public static bool SpendEchoes(int n) { if (Echoes < n) return false; Echoes -= n; return true; }
        public static float Minutes { get; set; }

        private static void ClearJourney() { WorldFlags.Clear(); Counters.Clear(); Echoes = 0; Minutes = 0f; Array.Clear(MapCells, 0, MapCells.Length); }

        // World map: one cell per 10 m of road.
        private const float MapStart = -20f, MapCell = 10f, MapFloor = -60f;
        private const int MapCols = 97, MapRows = 18;
        private static readonly bool[] MapCells = new bool[MapCols * MapRows];

        public static void Explore(float fromX, float toX, float fromY = -10f, float toY = 60f)
        {
            int a = Mathf.Max(0, Mathf.FloorToInt((fromX - MapStart) / MapCell)), b = Mathf.Min(MapCols - 1, Mathf.FloorToInt((toX - MapStart) / MapCell));
            int c = Mathf.Max(0, Mathf.FloorToInt((fromY - MapFloor) / MapCell)), d = Mathf.Min(MapRows - 1, Mathf.FloorToInt((toY - MapFloor) / MapCell));
            for (int r = c; r <= d; r++) for (int i = a; i <= b; i++) MapCells[r * MapCols + i] = true;
        }

        /// <summary>0 = never seen, 1 = explored, with a soft border in between.</summary>
        public static float Explored(float x, float y)
        {
            float f = (x - MapStart) / MapCell - 0.5f, g = (y - MapFloor) / MapCell - 0.5f; int i = Mathf.FloorToInt(f), r = Mathf.FloorToInt(g);
            float C(int a, int b) => MapCells[Mathf.Clamp(b, 0, MapRows - 1) * MapCols + Mathf.Clamp(a, 0, MapCols - 1)] ? 1f : 0f;
            return Mathf.Lerp(Mathf.Lerp(C(i, r), C(i + 1, r), f - i), Mathf.Lerp(C(i, r + 1), C(i + 1, r + 1), f - i), g - r);
        }

        private static readonly HashSet<string> WorldFlags = new HashSet<string>();
        public static bool HasFlag(string flag) => WorldFlags.Contains(flag);
        public static void SetFlag(string flag) => WorldFlags.Add(flag);

        public static bool WindDashUnlocked { get; private set; }
        public static bool SpiritArcUnlocked { get; private set; }
        public static bool ChordSmashUnlocked { get; private set; }

        public static bool HasSavedVitals { get; private set; }
        public static int SavedLifeCells { get; private set; } = 5;
        public static int SavedEnergyCells { get; private set; } = 2;

        // Ori-Style Spirit Well Checkpoint State
        public static bool HasCheckpoint { get; private set; }
        public static string CheckpointSceneName { get; private set; } = GameManager.SceneMountainSanctuary;
        public const string SummitId = "BossSummitWell", SummitName = "Moonlit Summit"; // the arena has no spring, only a place in the save
        public static string CheckpointWellId { get; private set; } = "CourtyardWell";
        public static string CheckpointWellName { get; private set; } = "Courtyard Spirit Spring";
        public static Vector3 CheckpointPos { get; private set; } = new Vector3(-3.0f, 0.8f, 0f);
        public static bool SpawnAtCheckpointOnNextLoad { get; set; }

        // Pre-Boss Bamboo Flute Rhythm Phase (Harmony Bar) State
        public static bool GoldHarmonyAchieved { get => HasFlag("song_gold"); set { if (value) SetFlag("song_gold"); else WorldFlags.Remove("song_gold"); } }
        /// <summary>How far the duel got before a defeat. A second try starts in the second movement if the cat has heard it.</summary>
        public static bool ReachedSecondMovement { get; set; }
        public static int LastHarmonyHits { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticStateOnPlay()
        {
            Slot = 0; Playing = false;
            HasActiveSession = false;
            ClearJourney();
            for (int i = 0; i < NotesInSack.Length; i++) NotesInSack[i] = false;
            for (int i = 0; i < DiscoveredZones.Length; i++) DiscoveredZones[i] = false;
            WindDashUnlocked = false;
            SpiritArcUnlocked = false;
            ChordSmashUnlocked = false;
            HasSavedVitals = false;
            SavedLifeCells = 5;
            SavedEnergyCells = 2;
            HasCheckpoint = false;
            CheckpointSceneName = GameManager.SceneMountainSanctuary;
            CheckpointWellId = "CourtyardWell";
            CheckpointWellName = "Courtyard Spirit Spring";
            CheckpointPos = new Vector3(-3.0f, 0.8f, 0f);
            SpawnAtCheckpointOnNextLoad = false;
            GoldHarmonyAchieved = false; ReachedSecondMovement = false;
            LastHarmonyHits = 0;
        }

        public static void ResetNewRun()
        {
            HasActiveSession = true;
            ClearJourney();
            for (int i = 0; i < NotesInSack.Length; i++) NotesInSack[i] = false;
            for (int i = 0; i < DiscoveredZones.Length; i++) DiscoveredZones[i] = false;
            DiscoveredZones[(int)SanctuaryZone.Courtyard] = true;

            WindDashUnlocked = false;
            SpiritArcUnlocked = false;
            ChordSmashUnlocked = false;

            HasSavedVitals = false;
            SavedLifeCells = 5;
            SavedEnergyCells = 2;

            HasCheckpoint = false;
            CheckpointSceneName = GameManager.SceneMountainSanctuary;
            CheckpointWellId = "CourtyardWell";
            CheckpointWellName = "Courtyard Spirit Spring";
            CheckpointPos = new Vector3(-3.0f, 0.8f, 0f);
            SpawnAtCheckpointOnNextLoad = false;
            GoldHarmonyAchieved = false; ReachedSecondMovement = false;
            LastHarmonyHits = 0;
        }

        public static void SetInitialCheckpoint(string sceneName, string wellId, string wellName, Vector3 pos)
        {
            HasCheckpoint = true;
            CheckpointSceneName = sceneName;
            CheckpointWellId = wellId;
            CheckpointWellName = wellName;
            CheckpointPos = new Vector3(pos.x, pos.y, 0f);
        }

        public static void SaveCheckpointToDisk(string sceneName, string wellId, string wellName, Vector3 pos, int life, int energy)
        {
            HasActiveSession = true;
            HasCheckpoint = true;
            CheckpointSceneName = sceneName;
            CheckpointWellId = wellId;
            CheckpointWellName = wellName;
            CheckpointPos = new Vector3(pos.x, pos.y, 0f);

            HasSavedVitals = true;
            SavedLifeCells = Mathf.Max(1, life);
            SavedEnergyCells = Mathf.Max(0, energy);

            Write(Slot);
        }

        /// <summary>Quests, voices and echoes are kept as soon as they are won. Waking up still happens at the last spring.</summary>
        public static void AutoSave() { if (Playing && HasCheckpoint) Write(Slot); }

        /// <summary>Puts a copy of the running journey into another place.</summary>
        public static bool CopyTo(int slot)
        {
            if (!HasCheckpoint || !Write(slot)) return false; if (slot == Slot) return true;
            try { if (File.Exists(PictureOf(Slot))) File.Copy(PictureOf(Slot), PictureOf(slot), true); else if (File.Exists(PictureOf(slot))) File.Delete(PictureOf(slot)); } catch { } return true;
        }

        private static bool Write(int slot)
        {
            if (DemoTour.On) return false; // the short demo leaves no trace
            try
            {
                var payload = new SavePayload
                {
                    savedAt = DateTime.UtcNow.Ticks,
                    sceneName = CheckpointSceneName,
                    wellId = CheckpointWellId,
                    wellName = CheckpointWellName,
                    posX = CheckpointPos.x,
                    posY = CheckpointPos.y,
                    windDash = WindDashUnlocked,
                    spiritArc = SpiritArcUnlocked,
                    chordSmash = ChordSmashUnlocked,
                    lifeCells = SavedLifeCells,
                    energyCells = SavedEnergyCells
                };
                for (int i = 0; i < 4; i++) payload.notes[i] = NotesInSack[i];
                for (int i = 0; i < ZoneCount; i++) payload.zones[i] = DiscoveredZones[i];
                payload.flags.AddRange(WorldFlags);
                payload.echoes = Echoes; payload.minutes = Minutes;
                foreach (var c in Counters) { payload.counterNames.Add(c.Key); payload.counterValues.Add(c.Value); }
                var seen = new System.Text.StringBuilder();
                foreach (bool c in MapCells) seen.Append(c ? '1' : '0');
                payload.seen = seen.ToString();

                string json = JsonUtility.ToJson(payload, true);
                // Never half a file: write beside it, then swap, and keep the one before as a safety copy.
                string path = PathOf(slot), fresh = path + ".new"; File.WriteAllText(fresh, json);
                if (File.Exists(path)) File.Replace(fresh, path, path + ".bak"); else File.Move(fresh, path); return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[ArpeggioSession] Could not write save file: {ex.Message}"); return false;
            }
        }

        public static bool HasDiskSave() => LastPlayed() >= 0;

        /// <summary>Opens a journey. -1 = the one that was played last.</summary>
        public static bool TryLoadFromDisk(out string targetScene, int slot = -1)
        {
            targetScene = GameManager.SceneMountainSanctuary; if (slot < 0) slot = LastPlayed(); if (slot < 0) return false;

            try
            {
                var payload = Read(slot);
                if (payload == null) return false;
                PlayIn(slot); ReachedSecondMovement = false; LastHarmonyHits = 0;

                HasActiveSession = true;
                for (int i = 0; i < 4; i++) NotesInSack[i] = payload.notes != null && i < payload.notes.Length && payload.notes[i];
                for (int i = 0; i < MapCells.Length; i++) MapCells[i] = payload.seen != null && i < payload.seen.Length && payload.seen[i] == '1';
                if (string.IsNullOrEmpty(payload.seen) && payload.explored != null) for (int i = 0; i < payload.explored.Length; i++) if (payload.explored[i] == '1') Explore(MapStart + i * MapCell + 1f, MapStart + i * MapCell + 9f); // saves from the flat valley
                if (string.IsNullOrEmpty(payload.explored) && string.IsNullOrEmpty(payload.seen)) Explore(MapStart, payload.posX); // save from before the map existed
                Counters.Clear(); Echoes = payload.echoes; Minutes = payload.minutes;
                if (payload.counterNames != null) for (int i = 0; i < payload.counterNames.Count && i < payload.counterValues.Count; i++) Counters[payload.counterNames[i]] = payload.counterValues[i];
                WorldFlags.Clear();
                if (payload.flags != null) foreach (var f in payload.flags) WorldFlags.Add(f);
                for (int i = 0; i < ZoneCount; i++) DiscoveredZones[i] = payload.zones != null && i < payload.zones.Length && payload.zones[i];
                DiscoveredZones[(int)SanctuaryZone.Courtyard] = true;

                WindDashUnlocked = payload.windDash;
                SpiritArcUnlocked = payload.spiritArc;
                ChordSmashUnlocked = payload.chordSmash;

                HasSavedVitals = true;
                SavedLifeCells = Mathf.Clamp(payload.lifeCells, 1, 10);
                SavedEnergyCells = Mathf.Clamp(payload.energyCells, 0, 10);

                HasCheckpoint = true;
                CheckpointSceneName = string.IsNullOrEmpty(payload.sceneName) ? GameManager.SceneMountainSanctuary : payload.sceneName;
                CheckpointWellId = string.IsNullOrEmpty(payload.wellId) ? "CourtyardWell" : payload.wellId;
                CheckpointWellName = CheckpointWellId == SummitId ? SummitName : string.IsNullOrEmpty(payload.wellName) ? "Courtyard Spirit Spring" : payload.wellName;
                CheckpointPos = new Vector3(payload.posX, payload.posY, 0f);
                SpawnAtCheckpointOnNextLoad = true;

                targetScene = CheckpointSceneName;
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[ArpeggioSession] Could not read save file: {ex.Message}");
                return false;
            }
        }

        public static void GrantBossStandaloneLoadout()
        {
            HasActiveSession = true;
            for (int i = 0; i < NotesInSack.Length; i++) NotesInSack[i] = true;
            for (int i = 0; i < DiscoveredZones.Length; i++) DiscoveredZones[i] = true;

            WindDashUnlocked = true;
            SpiritArcUnlocked = true;
            ChordSmashUnlocked = true;

            HasSavedVitals = true;
            SavedLifeCells = 5;
            SavedEnergyCells = 3;

            HasCheckpoint = true;
            CheckpointSceneName = GameManager.SceneBossSanctum;
            CheckpointWellId = SummitId;
            CheckpointWellName = SummitName;
            CheckpointPos = new Vector3(3.5f, 4.6f, 0f);
        }

        public static void EnsureAllNotesInSack()
        {
            for (int i = 0; i < NotesInSack.Length; i++) NotesInSack[i] = true;
        }

        public static void ResetVitalsForBossRetry()
        {
            HasSavedVitals = true;
            SavedLifeCells = 5 + Count("up_life");
            SavedEnergyCells = 5 + Count("up_energy");
        }

        public static void SavePlayerVitals(SamuraiCatController cat)
        {
            if (cat == null) return;
            HasSavedVitals = true;
            SavedLifeCells = Mathf.Max(1, cat.LifeCells);
            SavedEnergyCells = Mathf.Clamp(cat.EnergyCells, 0, cat.MaxEnergyCells);
        }

        public static void SetNoteCollected(NoteId note)
        {
            HasActiveSession = true;
            int idx = (int)note;
            if (idx >= 0 && idx < NotesInSack.Length)
                NotesInSack[idx] = true;
        }

        public static void UnlockAbility(AbilityType ability)
        {
            HasActiveSession = true;
            switch (ability)
            {
                case AbilityType.WindDash: WindDashUnlocked = true; break;
                case AbilityType.SpiritArc: SpiritArcUnlocked = true; break;
                case AbilityType.ChordSmash: ChordSmashUnlocked = true; break;
            }
        }

        public static void DiscoverZone(SanctuaryZone zone)
        {
            HasActiveSession = true;
            int idx = (int)zone;
            if (idx >= 0 && idx < DiscoveredZones.Length)
                DiscoveredZones[idx] = true;
        }
    }
}
