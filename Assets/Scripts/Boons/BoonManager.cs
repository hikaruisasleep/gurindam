using System;
using System.Collections.Generic;
using Gurindam.SaveSystem;
using UnityEngine;

namespace Gurindam.Boons
{
    /// <summary>
    /// Tracks active mid-run Puteri Tujuh boons, stack counts, and Puteri route progression.
    /// </summary>
    public class BoonManager : MonoBehaviour
    {
        public static BoonManager Instance { get; private set; }

        private readonly Dictionary<BoonId, int> activeStacks = new Dictionary<BoonId, int>();
        private readonly Dictionary<BoonId, BoonDefinition> definitions = new Dictionary<BoonId, BoonDefinition>();
        private readonly Dictionary<BoonId, BoonRarity> activeRarities = new Dictionary<BoonId, BoonRarity>();
        private readonly Dictionary<BoonPrincess, int> runPrincessCounts = new Dictionary<BoonPrincess, int>();

        public event Action<BoonDefinition, int> OnBoonGranted;
        public event Action<BoonPrincess, int> OnRouteAdvanced;
        public event Action OnBoonsCleared;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            if (Application.isPlaying)
            {
                if (transform.parent != null)
                {
                    transform.SetParent(null);
                }
                DontDestroyOnLoad(gameObject);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void GrantBoon(BoonDefinition boon, BoonRarity rarity = BoonRarity.Common)
        {
            if (boon == null)
            {
                return;
            }

            definitions[boon.BoonId] = boon;
            activeRarities[boon.BoonId] = rarity;
            int newCount = GetStacks(boon.BoonId) + 1;
            activeStacks[boon.BoonId] = newCount;

            runPrincessCounts.TryGetValue(boon.Princess, out int currentRunCount);
            runPrincessCounts[boon.Princess] = currentRunCount + 1;

            int totalRouteCount = runPrincessCounts[boon.Princess];
            if (SaveManager.Instance != null && SaveManager.Instance.ActiveProfile != null)
            {
                totalRouteCount = SaveManager.Instance.ActiveProfile.IncrementPrincessRoute(boon.Princess.ToString());
                SaveManager.Instance.SaveActiveProfile();
            }

            OnBoonGranted?.Invoke(boon, newCount);
            OnRouteAdvanced?.Invoke(boon.Princess, totalRouteCount);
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

        public BoonRarity GetRarity(BoonId id)
        {
            return activeRarities.TryGetValue(id, out BoonRarity rarity) ? rarity : BoonRarity.Common;
        }

        public int GetPrincessRunCount(BoonPrincess princess)
        {
            return runPrincessCounts.TryGetValue(princess, out int count) ? count : 0;
        }

        public int GetPrincessTotalRouteCount(BoonPrincess princess)
        {
            if (SaveManager.Instance != null && SaveManager.Instance.ActiveProfile != null)
            {
                return SaveManager.Instance.ActiveProfile.GetPrincessRouteCount(princess.ToString());
            }

            return GetPrincessRunCount(princess);
        }

        public int GetPrincessRouteTier(BoonPrincess princess)
        {
            return ComputeRouteTier(GetPrincessTotalRouteCount(princess));
        }

        public static int ComputeRouteTier(int totalSelections)
        {
            if (totalSelections >= 5) return 3;
            if (totalSelections >= 3) return 2;
            if (totalSelections >= 1) return 1;
            return 0;
        }

        public void ClearRunBoons()
        {
            activeStacks.Clear();
            definitions.Clear();
            activeRarities.Clear();
            runPrincessCounts.Clear();
            OnBoonsCleared?.Invoke();
        }
    }
}
