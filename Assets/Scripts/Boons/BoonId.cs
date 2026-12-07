namespace Gurindam.Boons
{
    /// <summary>
    /// The seven Puteri Tujuh princesses whose boon routes can be stacked or mixed.
    /// </summary>
    public enum BoonPrincess
    {
        MayangSari = 0,
        MelurSari = 1,
        KenangaWangi = 2,
        CempakaIndah = 3,
        KemuningEmas = 4,
        TanjungEmbun = 5,
        BungaPurnama = 6
    }

    /// <summary>
    /// Granular mid-run boon identifiers. Multiple boons belong to each princess's route.
    /// </summary>
    public enum BoonId
    {
        // Mayang Sari — Tank / Sustain
        Mayang_MaxHealth = 0,
        Mayang_HealOnKill = 1,
        Mayang_DamageReduction = 2,

        // Melur Sari — Aggro Melee / Combo
        Melur_MeleeDamage = 10,
        Melur_ComboFinisherAoE = 11,
        Melur_ComboScaling = 12,
        Melur_AttackSpeed = 13,

        // Kenanga Wangi — Ranged / Line-Clear
        Kenanga_RangedDamage = 20,
        Kenanga_RangedPierce = 21,
        Kenanga_MultiHitCooldownRefund = 22,
        Kenanga_RangedChargeSpeed = 23,
        Kenanga_ProjectileSpeed = 24,

        // Cempaka Indah — Mobility / Dash
        Cempaka_ExtraDashCharge = 30,
        Cempaka_DashCooldown = 31,
        Cempaka_DashTrample = 32,
        Cempaka_MoveSpeed = 33,

        // Kemuning Emas — Crit / Precision
        Kemuning_CritChance = 40,
        Kemuning_CritDamage = 41,
        Kemuning_StaggeredCritBonus = 42,

        // Tanjung Embun — Control / Defense
        Tanjung_MeleeStun = 50,
        Tanjung_RangedSlow = 51,
        Tanjung_OneHitShield = 52,
        Tanjung_RangedChargeSpeed = 53,
        Tanjung_ShieldRefreshReduction = 54,

        // Bunga Purnama — Ambush / Flank
        Bunga_BackstabDamage = 60,
        Bunga_KillDamageBoost = 61,
        Bunga_PostDashDamageBoost = 62
    }

    public enum BoonRarity
    {
        Common = 0,
        Rare = 1,
        Epic = 2,
        Heroic = 3
    }
}
