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
        KoiLanterns = 1,
        WaterfallTemple = 2,
        BambooPass = 3,
        PillowTown = 4,
        BossSanctum = 5,
        SummitPath = 6,
        ElderSakura = 7,
        LanternPagoda = 8,
        EchoCaves = 9,
        BambooCrown = 10,
        MoonWall = 11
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
        Victory = 2,
        HeHearsIt = 3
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
