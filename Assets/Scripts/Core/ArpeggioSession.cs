using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// Cross-scene persistent session state carrying unlocked Ori abilities, Sacred Notes stored
    /// in Kuro-Neko's woven backpack sack, discovered map zones, and player vitals smoothly
    /// between 00_MainMenu -> 01_MountainSanctuary -> 02_BossSanctum.
    /// </summary>
    public static class ArpeggioSession
    {
        public static bool HasActiveSession { get; private set; }
        public static readonly bool[] NotesInSack = new bool[4];
        public static readonly bool[] DiscoveredZones = new bool[6];

        public static bool WindDashUnlocked { get; private set; }
        public static bool SpiritArcUnlocked { get; private set; }
        public static bool ChordSmashUnlocked { get; private set; }

        public static bool HasSavedVitals { get; private set; }
        public static int SavedLifeCells { get; private set; } = 5;
        public static int SavedEnergyCells { get; private set; } = 2;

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
        }

        public static void EnsureAllNotesInSack()
        {
            for (int i = 0; i < NotesInSack.Length; i++) NotesInSack[i] = true;
        }

        public static void ResetVitalsForBossRetry()
        {
            HasSavedVitals = true;
            SavedLifeCells = 5;
            SavedEnergyCells = Mathf.Max(2, SavedEnergyCells);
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
