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

        public static float GetRarityMultiplier(BoonRarity rarity)
        {
            switch (rarity)
            {
                case BoonRarity.Rare: return 1.25f;
                case BoonRarity.Epic: return 1.5f;
                case BoonRarity.Heroic: return 2.0f;
                default: return 1.0f;
            }
        }

        // Mayang Sari
        public static float GetMaxHealthBonus() => Stacks(BoonId.Mayang_MaxHealth) * 25f;
        public static float GetHealOnKillAmount() => Stacks(BoonId.Mayang_HealOnKill) * 10f;
        public static float GetDamageTakenMultiplier() => Mathf.Max(0.25f, 1f - Stacks(BoonId.Mayang_DamageReduction) * 0.10f);

        // Melur Sari
        public static float GetMeleeDamageMultiplier() => 1f + Stacks(BoonId.Melur_MeleeDamage) * 0.15f;
        public static float GetAttackSpeedMultiplier() => 1f + Stacks(BoonId.Melur_AttackSpeed) * 0.12f;
        public static bool HasComboFinisherAoE() => Stacks(BoonId.Melur_ComboFinisherAoE) > 0;
        public static float GetComboFinisherAoERadius() => 2.5f + Stacks(BoonId.Melur_ComboFinisherAoE) * 0.75f;
        public static float GetComboFinisherAoEDamageMultiplier() => 0.5f + Stacks(BoonId.Melur_ComboFinisherAoE) * 0.25f;
        public static float GetComboScalingPerHit() => Stacks(BoonId.Melur_ComboScaling) * 0.04f;

        // Kenanga Wangi
        public static float GetRangedDamageMultiplier() => 1f + Stacks(BoonId.Kenanga_RangedDamage) * 0.15f;
        public static float GetProjectileSpeedMultiplier() => 1f + Stacks(BoonId.Kenanga_ProjectileSpeed) * 0.20f;
        public static int GetRangedPierceCount() => Stacks(BoonId.Kenanga_RangedPierce);
        public static float GetMultiHitCooldownRefundSeconds() => Stacks(BoonId.Kenanga_MultiHitCooldownRefund) * 0.4f;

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
        public static bool HasDashTrample() => Stacks(BoonId.Cempaka_DashTrample) > 0;
        public static float GetDashTrampleDamage() => Stacks(BoonId.Cempaka_DashTrample) * 12f;

        // Kemuning Emas
        public static float GetCritChanceBonus() => Mathf.Min(0.75f, Stacks(BoonId.Kemuning_CritChance) * 0.10f);
        public static float GetCritDamageMultiplier() => 1.5f + Stacks(BoonId.Kemuning_CritDamage) * 0.25f;
        public static float GetStaggeredCritChanceBonus() => Stacks(BoonId.Kemuning_StaggeredCritBonus) * 0.25f;
        public static float GetStaggeredCritDamageBonus() => Stacks(BoonId.Kemuning_StaggeredCritBonus) * 0.30f;

        // Tanjung Embun
        public static bool HasOneHitShield() => Stacks(BoonId.Tanjung_OneHitShield) > 0;
        public static float GetShieldRefreshSeconds() =>
            Mathf.Max(8f, 30f - Stacks(BoonId.Tanjung_ShieldRefreshReduction) * 5f);
        public static float GetMeleeStunDuration()
        {
            int s = Stacks(BoonId.Tanjung_MeleeStun);
            return s > 0 ? 0.4f + (s - 1) * 0.2f : 0f;
        }
        public static float GetRangedSlowDuration()
        {
            int s = Stacks(BoonId.Tanjung_RangedSlow);
            return s > 0 ? 2.0f + (s - 1) * 0.5f : 0f;
        }
        public static float GetRangedSlowMultiplier() => Mathf.Max(0.35f, 1f - Stacks(BoonId.Tanjung_RangedSlow) * 0.20f);

        // Bunga Purnama
        public static float GetBackstabDamageMultiplier() => 1f + Stacks(BoonId.Bunga_BackstabDamage) * 0.25f;
        public static float GetKillDamageBoostBonus() => Stacks(BoonId.Bunga_KillDamageBoost) * 0.15f;
        public static float GetKillDamageBoostDuration() => 4.0f;
        public static float GetPostDashDamageBoostBonus() => Stacks(BoonId.Bunga_PostDashDamageBoost) * 0.20f;
        public static float GetPostDashDamageBoostDuration() => 2.0f;
    }
}
