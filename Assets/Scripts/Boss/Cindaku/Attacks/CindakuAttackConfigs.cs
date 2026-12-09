using System;
using UnityEngine;

namespace Gurindam.Boss.Cindaku
{
    [Serializable]
    public struct CindakuHitboxPrefabs
    {
        public BossAttackHitbox meleeHitboxPrefab;
        public BossAttackHitbox ancestralThrustPrefab;
        public BossAttackHitbox projectileHitboxPrefab;
        public BossAttackHitbox dashHitboxPrefab;
        public BossAttackHitbox howlPulseOuterRingPrefab;
        public BossAttackHitbox circleHazardPrefab;
        public BossAttackHitbox linearDashPrefab;
        public BossAttackHitbox finalSlamPrefab;
        public BossAttackHitbox ancestralRepulsePrefab;
        [Tooltip("Optional custom prefab for Phantom Pack clones (defaults to greybox capsule).")]
        public CindakuPhantom phantomPrefab;
    }

    [Serializable]
    public struct SilekHarimauConfig
    {
        public int comboCount;
        public float anticipation;
        public float stepForwardSpeed;
        public float recoveryBetweenHits;
        public BossHitboxData hitboxData;

        public static SilekHarimauConfig Default => new SilekHarimauConfig
        {
            comboCount = 3,
            anticipation = 0.65f,
            stepForwardSpeed = 6f,
            recoveryBetweenHits = 0.25f,
            hitboxData = new BossHitboxData
            {
                isParryable = false,
                damage = 15f,
                knockbackForce = 6f,
                activeDuration = 0.25f,
                speed = 0f
            }
        };
    }

    [Serializable]
    public struct TalismanFanConfig
    {
        public int count;
        public float trackDuration;
        public float spreadAngle;
        public float postFireRecovery;
        public BossHitboxData hitboxData;

        public static TalismanFanConfig Default => new TalismanFanConfig
        {
            count = 5,
            trackDuration = 1.5f,
            spreadAngle = 60f,
            postFireRecovery = 0.4f,
            hitboxData = new BossHitboxData
            {
                isParryable = false,
                damage = 10f,
                knockbackForce = 4f,
                activeDuration = 2.5f,
                speed = 12f
            }
        };
    }

    [Serializable]
    public struct AncestralThrustConfig
    {
        public float anticipation;
        public float lungeDistance;
        public BossHitboxData hitboxData;

        public static AncestralThrustConfig Default => new AncestralThrustConfig
        {
            anticipation = 0.8f,
            lungeDistance = 6f,
            hitboxData = new BossHitboxData
            {
                isParryable = true,
                damage = 25f,
                knockbackForce = 10f,
                activeDuration = 0.45f,
                speed = 16f
            }
        };
    }

    [Serializable]
    public struct MistStalkConfig
    {
        public int dashes;
        public float feintInterval;
        public float dashAnticipation;
        public float howlAnticipation;
        public BossHitboxData dashData;
        public BossHitboxData howlOuterData;

        public static MistStalkConfig Default => new MistStalkConfig
        {
            dashes = 3,
            feintInterval = 0.45f,
            dashAnticipation = 0.6f,
            howlAnticipation = 0.8f,
            dashData = new BossHitboxData
            {
                isParryable = false,
                damage = 20f,
                knockbackForce = 8f,
                activeDuration = 0.6f,
                speed = 24f
            },
            howlOuterData = new BossHitboxData
            {
                isParryable = true,
                damage = 18f,
                knockbackForce = 10f,
                activeDuration = 0.5f,
                speed = 0f
            }
        };
    }

    [Serializable]
    public struct PhantomPackConfig
    {
        public int phantomCount;
        public float orbitRadius;
        public float orbitSpeed;
        public float orbitDuration;
        public float phantomHeightOffset;
        public bool requireRangedHit;
        public float counterLungeAnticipation;
        public BossHitboxData counterLungeData;

        public static PhantomPackConfig Default => new PhantomPackConfig
        {
            phantomCount = 3,
            orbitRadius = 6f,
            orbitSpeed = 90f,
            orbitDuration = 3.5f,
            phantomHeightOffset = 1f,
            requireRangedHit = true,
            counterLungeAnticipation = 0.65f,
            counterLungeData = new BossHitboxData
            {
                isParryable = true,
                damage = 22f,
                knockbackForce = 10f,
                activeDuration = 0.5f,
                speed = 18f
            }
        };
    }

    [Serializable]
    public struct DualityComboConfig
    {
        public const float DefaultMinDashDistance = 10f;

        public float dashDelay;
        public float circleAnticipation;
        public float dashAnticipation;
        public int bodyDashEveryNth;
        public float minDashDistance;
        public BossHitboxData circleHazardData;
        public BossHitboxData linearDashData;

        public static DualityComboConfig Default => new DualityComboConfig
        {
            dashDelay = 0.3f,
            circleAnticipation = 0.8f,
            dashAnticipation = 0.7f,
            bodyDashEveryNth = 3,
            minDashDistance = DefaultMinDashDistance,
            circleHazardData = new BossHitboxData
            {
                isParryable = false,
                damage = 15f,
                knockbackForce = 6f,
                activeDuration = 0.3f,
                speed = 0f
            },
            linearDashData = new BossHitboxData
            {
                isParryable = false,
                damage = 20f,
                knockbackForce = 8f,
                activeDuration = 0.4f,
                speed = 26f
            }
        };
    }

    [Serializable]
    public struct FinalStandoffConfig
    {
        public const float DefaultEntryKnockbackForce = 35f;
        public const float DefaultEntryPushDistance = 5.5f;

        public float slamWindup;
        public float parryLeadIn;
        public float postSlamRecovery;
        public float uncappedStaggerDuration;
        public float entryKnockbackForce;
        public float entryPushDistance;
        public BossHitboxData finalSlamData;

        public static FinalStandoffConfig Default => new FinalStandoffConfig
        {
            slamWindup = 2.0f,
            parryLeadIn = 0.6f,
            postSlamRecovery = 0.75f,
            uncappedStaggerDuration = 8.0f,
            entryKnockbackForce = DefaultEntryKnockbackForce,
            entryPushDistance = DefaultEntryPushDistance,
            finalSlamData = new BossHitboxData
            {
                isParryable = true,
                damage = 40f,
                knockbackForce = 14f,
                activeDuration = 0.5f,
                speed = 0f
            }
        };
    }
}
