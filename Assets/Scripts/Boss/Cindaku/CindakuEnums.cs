namespace Gurindam.Boss.Cindaku
{
    public enum CindakuState
    {
        Neutral,
        NeutralAttack,
        Staggered,
        PhaseTransition,
        Dead
    }

    public enum CindakuPhase
    {
        Inactive,
        Phase1,
        Phase2,
        Phase3,
        FinalStandoff,
        Defeated
    }

    public enum TelegraphShape
    {
        Line,
        Cone,
        Crescent,
        Circle
    }
}
