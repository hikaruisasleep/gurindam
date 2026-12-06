using System;
using UnityEngine;

namespace Gurindam.Boons
{
    /// <summary>
    /// Lightweight event hub for combat events consumed by boon runtime systems.
    /// </summary>
    public static class BoonCombatEvents
    {
        public static event Action<GameObject, GameObject> OnEnemyKilled;

        public static void RaiseEnemyKilled(GameObject victim, GameObject killer)
        {
            OnEnemyKilled?.Invoke(victim, killer);
        }
    }
}
