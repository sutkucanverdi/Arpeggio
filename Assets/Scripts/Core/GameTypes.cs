using UnityEngine;

namespace Arpeggio
{
    public enum NoteId
    {
        // Keep existing serialized pickup slots. Do is intrinsic.
        Re = 0,
        Mi = 1,
        Sol = 2,
        La = 3,
        Do = 4
    }

    public enum AbilityType
    {
        SpiritSlash = 0,
        WindDash = 1,
        SpiritArc = 2,
        ChordSmash = 3
    }

    public enum SanctuaryZone
    {
        Courtyard = 0,
        SpringGarden = 1,
        ChimeGorge = 2,
        LanternTerrace = 3,
        SilentBridge = 4,
        BossSanctum = 5
    }

    public enum EnemyArchetype
    {
        LynxRonin = 0,
        WolfArcher = 1,
        BoarBrute = 2,
        FerretNinja = 3
    }

    public enum CutsceneId
    {
        Intro = 0,
        PreBoss = 1,
        Victory = 2
    }

    public enum ArpeggioSceneRole
    {
        MainMenu = 0,
        MountainSanctuary = 1,
        BossSanctum = 2
    }

    public interface IInteractable
    {
        void Interact(SamuraiCatController player);
    }
}
