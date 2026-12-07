using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gurindam.VFX
{
    public enum SlashType
    {
        Horizontal = 0,
        Diagonal = 1,
        Finisher = 2
    }

    /// <summary>
    /// Pre-warms and manages pooled SlashRibbonController instances per SlashType
    /// to avoid runtime Instantiate/Destroy spikes and per-swing allocations.
    /// </summary>
    public class SlashVFXPool : MonoBehaviour
    {
        [Serializable]
        public struct PoolEntry
        {
            public SlashType type;
            public SlashRibbonController prefab;
            [Min(1)] public int prewarmCount;
        }

        [SerializeField] private PoolEntry[] poolEntries;

        private readonly Dictionary<SlashType, SlashRibbonController[]> pools = new Dictionary<SlashType, SlashRibbonController[]>();
        private readonly Dictionary<SlashType, int> roundRobinCursor = new Dictionary<SlashType, int>();
        private bool initialized;

        private void Awake()
        {
            InitializePool();
        }

        /// <summary>
        /// Assigns pool entries before initialization (used by Editor setup and unit tests).
        /// </summary>
        public void ConfigureEntries(PoolEntry[] entries)
        {
            poolEntries = entries;
        }

        /// <summary>
        /// Pre-instantiates all configured slash variants into inactive pool slots (idempotent).
        /// </summary>
        public void InitializePool()
        {
            if (initialized)
            {
                return;
            }

            initialized = true;
            pools.Clear();
            roundRobinCursor.Clear();

            if (poolEntries == null)
            {
                return;
            }

            for (int i = 0; i < poolEntries.Length; i++)
            {
                PoolEntry entry = poolEntries[i];
                if (entry.prefab == null)
                {
                    continue;
                }

                int count = Mathf.Max(1, entry.prewarmCount);
                SlashRibbonController[] instances = new SlashRibbonController[count];
                for (int j = 0; j < count; j++)
                {
                    SlashRibbonController instance = Instantiate(entry.prefab, transform);
                    instance.name = $"{entry.prefab.name}_Pooled_{j}";
                    instance.gameObject.SetActive(false);
                    instances[j] = instance;
                }

                pools[entry.type] = instances;
                roundRobinCursor[entry.type] = 0;
            }
        }

        /// <summary>
        /// Spawns a pooled slash ribbon at the anchor's transform.
        /// </summary>
        public SlashRibbonController SpawnSlash(
            SlashType type,
            Transform anchor,
            bool detachToWorld = true,
            float scale = 1f,
            float hdrMultiplier = 1f)
        {
            return SpawnSlash(type, anchor, Vector3.zero, Vector3.zero, detachToWorld, scale, hdrMultiplier);
        }

        /// <summary>
        /// Spawns a pooled slash ribbon with local position and rotation offsets relative to the anchor.
        /// </summary>
        public SlashRibbonController SpawnSlash(
            SlashType type,
            Transform anchor,
            Vector3 localOffset,
            Vector3 localEulerOffset,
            bool detachToWorld = true,
            float scale = 1f,
            float hdrMultiplier = 1f)
        {
            if (!initialized)
            {
                InitializePool();
            }

            if (!pools.TryGetValue(type, out SlashRibbonController[] instances) || instances == null || instances.Length == 0)
            {
                return null;
            }

            SlashRibbonController selected = null;
            for (int i = 0; i < instances.Length; i++)
            {
                SlashRibbonController candidate = instances[i];
                if (candidate != null && !candidate.gameObject.activeSelf)
                {
                    selected = candidate;
                    break;
                }
            }

            if (selected == null)
            {
                int cursor = roundRobinCursor[type];
                selected = instances[cursor];
                roundRobinCursor[type] = (cursor + 1) % instances.Length;
            }

            if (selected == null)
            {
                return null;
            }

            Vector3 worldPos = anchor != null ? anchor.TransformPoint(localOffset) : localOffset;
            Quaternion localRot = Quaternion.Euler(localEulerOffset);
            Quaternion worldRot = anchor != null ? anchor.rotation * localRot : localRot;
            Transform followParent = detachToWorld ? null : anchor;

            selected.Trigger(worldPos, worldRot, scale, hdrMultiplier, followParent);
            return selected;
        }

        /// <summary>
        /// Immediately stops and deactivates all active pooled slash instances.
        /// </summary>
        public void StopAllActive()
        {
            foreach (KeyValuePair<SlashType, SlashRibbonController[]> kvp in pools)
            {
                SlashRibbonController[] instances = kvp.Value;
                if (instances == null)
                {
                    continue;
                }

                for (int i = 0; i < instances.Length; i++)
                {
                    if (instances[i] != null && instances[i].gameObject.activeSelf)
                    {
                        instances[i].StopImmediate();
                    }
                }
            }
        }
    }
}
