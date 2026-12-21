using System;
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
            public bool[] zones = new bool[6];
            public bool windDash;
            public bool spiritArc;
            public bool chordSmash;
            public int lifeCells = 5;
            public int energyCells = 5;
        }

        private static string SaveFilePath => Path.Combine(Application.persistentDataPath, "arpeggio_city_spirits_v1.json");

        public static bool HasActiveSession { get; private set; }
        public static readonly bool[] NotesInSack = new bool[4];
        public static readonly bool[] DiscoveredZones = new bool[6];

        public static bool WindDashUnlocked { get; private set; }
        public static bool SpiritArcUnlocked { get; private set; }
        public static bool ChordSmashUnlocked { get; private set; }

        public static bool HasSavedVitals { get; private set; }
        public static int SavedLifeCells { get; private set; } = 5;
        public static int SavedEnergyCells { get; private set; } = 2;

        // Ori-Style Spirit Well Checkpoint State
        public static bool HasCheckpoint { get; private set; }
        public static string CheckpointSceneName { get; private set; } = GameManager.SceneMountainSanctuary;
        public static string CheckpointWellId { get; private set; } = "CourtyardWell";
        public static string CheckpointWellName { get; private set; } = "Courtyard Spirit Well";
        public static Vector3 CheckpointPos { get; private set; } = new Vector3(-3.0f, 0.8f, 0f);
        public static bool SpawnAtCheckpointOnNextLoad { get; set; }

        // Pre-Boss Bamboo Flute Rhythm Phase (Harmony Bar) State
        public static bool GoldHarmonyAchieved { get; set; }
        public static int LastHarmonyHits { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticStateOnPlay()
        {
            HasActiveSession = false;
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
            CheckpointWellName = "Courtyard Spirit Well";
            CheckpointPos = new Vector3(-3.0f, 0.8f, 0f);
            SpawnAtCheckpointOnNextLoad = false;
            GoldHarmonyAchieved = false;
            LastHarmonyHits = 0;
        }

        public static void ResetNewRun()
        {
            HasActiveSession = true;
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
            CheckpointWellName = "Courtyard Spirit Well";
            CheckpointPos = new Vector3(-3.0f, 0.8f, 0f);
            SpawnAtCheckpointOnNextLoad = false;
            GoldHarmonyAchieved = false;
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

            try
            {
                var payload = new SavePayload
                {
                    sceneName = sceneName,
                    wellId = wellId,
                    wellName = wellName,
                    posX = CheckpointPos.x,
                    posY = CheckpointPos.y,
                    windDash = WindDashUnlocked,
                    spiritArc = SpiritArcUnlocked,
                    chordSmash = ChordSmashUnlocked,
                    lifeCells = SavedLifeCells,
                    energyCells = SavedEnergyCells
                };
                for (int i = 0; i < 4; i++) payload.notes[i] = NotesInSack[i];
                for (int i = 0; i < 6; i++) payload.zones[i] = DiscoveredZones[i];

                string json = JsonUtility.ToJson(payload, true);
                File.WriteAllText(SaveFilePath, json);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[ArpeggioSession] Could not write save file: {ex.Message}");
            }
        }

        public static bool HasDiskSave()
        {
            try { return File.Exists(SaveFilePath); }
            catch { return false; }
        }

        public static bool TryLoadFromDisk(out string targetScene)
        {
            targetScene = GameManager.SceneMountainSanctuary;
            if (!HasDiskSave()) return false;

            try
            {
                string json = File.ReadAllText(SaveFilePath);
                var payload = JsonUtility.FromJson<SavePayload>(json);
                if (payload == null) return false;

                HasActiveSession = true;
                for (int i = 0; i < 4; i++) NotesInSack[i] = payload.notes != null && i < payload.notes.Length && payload.notes[i];
                for (int i = 0; i < 6; i++) DiscoveredZones[i] = payload.zones != null && i < payload.zones.Length && payload.zones[i];
                DiscoveredZones[(int)SanctuaryZone.Courtyard] = true;

                WindDashUnlocked = payload.windDash;
                SpiritArcUnlocked = payload.spiritArc;
                ChordSmashUnlocked = payload.chordSmash;

                HasSavedVitals = true;
                SavedLifeCells = Mathf.Clamp(payload.lifeCells, 1, 5);
                SavedEnergyCells = Mathf.Clamp(payload.energyCells, 0, 5);

                HasCheckpoint = true;
                CheckpointSceneName = string.IsNullOrEmpty(payload.sceneName) ? GameManager.SceneMountainSanctuary : payload.sceneName;
                CheckpointWellId = string.IsNullOrEmpty(payload.wellId) ? "CourtyardWell" : payload.wellId;
                CheckpointWellName = string.IsNullOrEmpty(payload.wellName) ? "Courtyard Spirit Well" : payload.wellName;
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
            CheckpointWellId = "BossSummitWell";
            CheckpointWellName = "Moonlit Summit Spirit Well";
            CheckpointPos = new Vector3(-2.5f, 0.8f, 0f);
        }

        public static void EnsureAllNotesInSack()
        {
            for (int i = 0; i < NotesInSack.Length; i++) NotesInSack[i] = true;
        }

        public static void ResetVitalsForBossRetry()
        {
            HasSavedVitals = true;
            SavedLifeCells = 5;
            SavedEnergyCells = Mathf.Max(3, SavedEnergyCells);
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
