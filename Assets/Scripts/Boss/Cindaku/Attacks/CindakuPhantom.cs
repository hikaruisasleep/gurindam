using System;
using UnityEngine;

namespace Gurindam.Boss.Cindaku
{
    /// <summary>
    /// Orbiting phantom entity for Phase 2 Phantom Pack (US-M7).
    /// Implements IDamageable and filters hits by DamageInfo.isRanged when required.
    /// </summary>
    public class CindakuPhantom : MonoBehaviour, IDamageable
    {
        private bool isReal;
        private bool requireRangedHit;
        private bool hasBeenHit;
        private Action<CindakuPhantom> onHitCallback;

        public bool IsReal => isReal;
        public bool HasBeenHit => hasBeenHit;

        public void Initialize(bool isReal, bool requireRangedHit, Action<CindakuPhantom> onHit)
        {
            this.isReal = isReal;
            this.requireRangedHit = requireRangedHit;
            this.hasBeenHit = false;
            this.onHitCallback = onHit;
        }

        public void TakeDamage(DamageInfo damageInfo)
        {
            if (hasBeenHit || damageInfo.damage <= 0f)
            {
                return;
            }

            if (requireRangedHit && !damageInfo.isRanged)
            {
                return;
            }

            hasBeenHit = true;
            onHitCallback?.Invoke(this);
        }
    }
}
