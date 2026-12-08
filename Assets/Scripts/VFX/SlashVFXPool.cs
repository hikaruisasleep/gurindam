using System;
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

        private const int SlashTypeCount = 3;

        [SerializeField] private PoolEntry[] poolEntries;

        private readonly SlashRibbonController[][] poolsByType = new SlashRibbonController[SlashTypeCount][];
        private readonly int[] roundRobinCursors = new int[SlashTypeCount];
        private bool initialized;

        private void Awake()
        {
            InitializePool();
        }

        private void OnDestroy()
        {
            CleanupDetachedInstances();
        }

        /// <summary>
        /// Destroys any pooled instances currently detached from this pool (e.g. world-space slashes)
        /// so destroying the pool never leaves orphaned scene-root objects.
        /// </summary>
        public void CleanupDetachedInstances()
        {
            for (int t = 0; t < poolsByType.Length; t++)
            {
                SlashRibbonController[] instances = poolsByType[t];
                if (instances == null)
                {
                    continue;
                }

                for (int i = 0; i < instances.Length; i++)
                {
                    SlashRibbonController inst = instances[i];
                    if (inst != null && inst.transform.parent != transform)
                    {
                        if (Application.isPlaying)
                        {
                            Destroy(inst.gameObject);
                        }
                        else
                        {
                            DestroyImmediate(inst.gameObject);
                        }
                    }

                    instances[i] = null;
                }

                poolsByType[t] = null;
            }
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
            for (int t = 0; t < SlashTypeCount; t++)
            {
                poolsByType[t] = null;
                roundRobinCursors[t] = 0;
            }

            if (poolEntries == null)
            {
                return;
            }

            for (int i = 0; i < poolEntries.Length; i++)
            {
                PoolEntry entry = poolEntries[i];
                int typeIndex = (int)entry.type;
                if (entry.prefab == null || typeIndex < 0 || typeIndex >= SlashTypeCount)
                {
                    continue;
                }

                int count = Mathf.Max(1, entry.prewarmCount);
                SlashRibbonController[] instances = new SlashRibbonController[count];
                for (int j = 0; j < count; j++)
                {
                    SlashRibbonController instance = Instantiate(entry.prefab, transform);
                    instance.name = $"{entry.prefab.name}_Pooled_{j}";
                    instance.SetHomeParent(transform);
                    instance.gameObject.SetActive(false);
                    instances[j] = instance;
                }

                poolsByType[typeIndex] = instances;
                roundRobinCursors[typeIndex] = 0;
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
            float hdrMultiplier = 1f,
            float playbackSpeed = 1f)
        {
            return SpawnSlash(type, anchor, Vector3.zero, Vector3.zero, detachToWorld, scale, hdrMultiplier, playbackSpeed);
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
            float hdrMultiplier = 1f,
            float playbackSpeed = 1f)
        {
            if (!initialized)
            {
                InitializePool();
            }

            int typeIndex = (int)type;
            if (typeIndex < 0 || typeIndex >= SlashTypeCount)
            {
                return null;
            }

            SlashRibbonController[] instances = poolsByType[typeIndex];
            if (instances == null || instances.Length == 0)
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
                int cursor = roundRobinCursors[typeIndex];
                selected = instances[cursor];
                roundRobinCursors[typeIndex] = (cursor + 1) % instances.Length;
            }

            if (selected == null)
            {
                return null;
            }

            Vector3 worldPos = anchor != null ? anchor.TransformPoint(localOffset) : localOffset;
            Quaternion localRot = Quaternion.Euler(localEulerOffset);
            Quaternion worldRot = anchor != null ? anchor.rotation * localRot : localRot;
            Transform followParent = detachToWorld ? null : anchor;

            selected.Trigger(worldPos, worldRot, scale, hdrMultiplier, followParent, playbackSpeed);
            return selected;
        }

        /// <summary>
        /// Immediately stops and deactivates all active pooled slash instances.
        /// </summary>
        public void StopAllActive()
        {
            for (int t = 0; t < poolsByType.Length; t++)
            {
                SlashRibbonController[] instances = poolsByType[t];
                if (instances == null)
                {
                    continue;
                }

                for (int i = 0; i < instances.Length; i++)
                {
                    if (instances[i] != null && (instances[i].gameObject.activeSelf || instances[i].transform.parent != transform))
                    {
                        instances[i].StopImmediate();
                    }
                }
            }
        }
    }
}
