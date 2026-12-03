using System;
using UnityEngine;

namespace Gurindam.Boss.Cindaku
{
    /// <summary>
    /// Data payload configuring a single Cindaku attack hitbox.
    /// </summary>
    [Serializable]
    public struct BossHitboxData
    {
        [Tooltip("If true, overlapping the player's parry collider triggers a parry-break stagger.")]
        public bool isParryable;

        [Min(0f)]
        public float damage;

        [Min(0f)]
        public float knockbackForce;

        [Min(0.01f)]
        public float activeDuration;

        [Min(0f)]
        public float speed;
    }
}
