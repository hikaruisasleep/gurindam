using UnityEngine;

namespace Gurindam.Boons
{
    /// <summary>
    /// Centralized stat/modifier queries derived from active <see cref="BoonManager"/> stacks.
    /// </summary>
    public static class BoonStatModifiers
    {
        private static int Stacks(BoonId id) =>
            BoonManager.Instance != null ? BoonManager.Instance.GetStacks(id) : 0;

        // Mayang Sari
        public static float GetMaxHealthBonus() => Stacks(BoonId.Mayang_MaxHealth) * 25f;
        public static float GetHealOnKillAmount() => Stacks(BoonId.Mayang_HealOnKill) * 10f;
        public static float GetDamageTakenMultiplier() => Mathf.Max(0.25f, 1f - Stacks(BoonId.Mayang_DamageReduction) * 0.10f);

        // Melur Sari
        public static float GetMeleeDamageMultiplier() => 1f + Stacks(BoonId.Melur_MeleeDamage) * 0.15f;
        public static float GetAttackSpeedMultiplier() => 1f + Stacks(BoonId.Melur_AttackSpeed) * 0.12f;

        // Kenanga Wangi
        public static float GetRangedDamageMultiplier() => 1f + Stacks(BoonId.Kenanga_RangedDamage) * 0.15f;
        public static float GetProjectileSpeedMultiplier() => 1f + Stacks(BoonId.Kenanga_ProjectileSpeed) * 0.20f;
        public static int GetRangedPierceCount() => Stacks(BoonId.Kenanga_RangedPierce);

        // Kenanga + Tanjung shared ranged charge speed
        public static float GetRangedChargeDurationMultiplier()
        {
            int totalStacks = Stacks(BoonId.Kenanga_RangedChargeSpeed) + Stacks(BoonId.Tanjung_RangedChargeSpeed);
            return Mathf.Max(0.35f, 1f - totalStacks * 0.12f);
        }

        // Cempaka Indah
        public static int GetExtraDashCharges() => Stacks(BoonId.Cempaka_ExtraDashCharge);
        public static float GetDashCooldownMultiplier() => Mathf.Max(0.35f, 1f - Stacks(BoonId.Cempaka_DashCooldown) * 0.15f);
        public static float GetMoveSpeedMultiplier() => 1f + Stacks(BoonId.Cempaka_MoveSpeed) * 0.10f;

        // Kemuning Emas
        public static float GetCritChanceBonus() => Mathf.Min(0.75f, Stacks(BoonId.Kemuning_CritChance) * 0.10f);
        public static float GetCritDamageMultiplier() => 1.5f + Stacks(BoonId.Kemuning_CritDamage) * 0.25f;

        // Tanjung Embun
        public static bool HasOneHitShield() => Stacks(BoonId.Tanjung_OneHitShield) > 0;
        public static float GetShieldRefreshSeconds() =>
            Mathf.Max(8f, 30f - Stacks(BoonId.Tanjung_ShieldRefreshReduction) * 5f);
    }
}
