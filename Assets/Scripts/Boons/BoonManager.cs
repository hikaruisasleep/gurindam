using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gurindam.Boons
{
    /// <summary>
    /// Tracks active mid-run Puteri Tujuh boons and their stack counts.
    /// </summary>
    public class BoonManager : MonoBehaviour
    {
        public static BoonManager Instance { get; private set; }

        private readonly Dictionary<BoonId, int> activeStacks = new Dictionary<BoonId, int>();
        private readonly Dictionary<BoonId, BoonDefinition> definitions = new Dictionary<BoonId, BoonDefinition>();

        public event Action<BoonDefinition, int> OnBoonGranted;
        public event Action OnBoonsCleared;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void GrantBoon(BoonDefinition boon)
        {
            if (boon == null)
            {
                return;
            }

            definitions[boon.BoonId] = boon;
            int newCount = GetStacks(boon.BoonId) + 1;
            activeStacks[boon.BoonId] = newCount;

            OnBoonGranted?.Invoke(boon, newCount);
        }

        public int GetStacks(BoonId id)
        {
            return activeStacks.TryGetValue(id, out int count) ? count : 0;
        }

        public bool HasBoon(BoonId id)
        {
            return GetStacks(id) > 0;
        }

        public BoonDefinition GetDefinition(BoonId id)
        {
            return definitions.TryGetValue(id, out BoonDefinition def) ? def : null;
        }

        public void ClearRunBoons()
        {
            activeStacks.Clear();
            definitions.Clear();
            OnBoonsCleared?.Invoke();
        }
    }
}
