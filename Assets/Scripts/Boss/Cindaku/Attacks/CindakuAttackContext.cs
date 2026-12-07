using System;
using UnityEngine;

namespace Gurindam.Boss.Cindaku
{
    /// <summary>
    /// Shared runtime context passed to ICindakuAttack modules.
    /// Supports optional deterministic RNG delegates for EditMode testing.
    /// </summary>
    public sealed class CindakuAttackContext
    {
        public Transform BossTransform { get; }
        public GameObject BossObject { get; }
        public CindakuArenaContext Arena { get; }
        public TelegraphHitboxSpawner TelegraphSpawner { get; }
        public CindakuHitboxPrefabs HitboxPrefabs { get; }
        public Action OnParried { get; }
        public Action OnPhantomCounterTriggered { get; }
        public Func<int, int, int> RandomIntRange { get; }
        public Func<float, float, float> RandomFloatRange { get; }

        public CindakuAttackContext(
            Transform bossTransform,
            GameObject bossObject,
            CindakuArenaContext arena,
            TelegraphHitboxSpawner telegraphSpawner,
            CindakuHitboxPrefabs hitboxPrefabs,
            Action onParried,
            Action onPhantomCounterTriggered = null,
            Func<int, int, int> randomIntRange = null,
            Func<float, float, float> randomFloatRange = null)
        {
            BossTransform = bossTransform;
            BossObject = bossObject;
            Arena = arena;
            TelegraphSpawner = telegraphSpawner;
            HitboxPrefabs = hitboxPrefabs;
            OnParried = onParried;
            OnPhantomCounterTriggered = onPhantomCounterTriggered;
            RandomIntRange = randomIntRange ?? UnityEngine.Random.Range;
            RandomFloatRange = randomFloatRange ?? UnityEngine.Random.Range;
        }
    }
}
