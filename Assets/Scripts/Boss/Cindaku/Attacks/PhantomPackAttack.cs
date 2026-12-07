using System.Collections.Generic;
using UnityEngine;

namespace Gurindam.Boss.Cindaku
{
    /// <summary>
    /// Phase 2: Spawns 3 orbiting phantoms (2 fake, 1 real).
    /// Ranged hits destroy fakes; hitting the real phantom despawns all fakes and triggers a parryable counter-lunge (US-M7).
    /// </summary>
    public sealed class PhantomPackAttack : ICindakuAttack
    {
        private enum SubState
        {
            Orbiting,
            CounterAnticipation,
            CounterLunging
        }

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private readonly PhantomPackConfig config;
        private readonly List<CindakuPhantom> activePhantoms = new List<CindakuPhantom>();
        private MaterialPropertyBlock propertyBlock;
        private CindakuAttackContext activeContext;
        private SubState subState;
        private float elapsed;
        private float timer;
        private Vector3 lungeStartPos;
        private Vector3 lungeEndPos;

        public string AttackName => "PhantomPack";
        public IReadOnlyList<CindakuPhantom> ActivePhantoms => activePhantoms;
        public bool IsCounterLungeActive => subState != SubState.Orbiting;

        public PhantomPackAttack(PhantomPackConfig config)
        {
            this.config = config;
        }

        public void Enter(CindakuAttackContext context)
        {
            CleanupPhantoms();
            activeContext = context;
            subState = SubState.Orbiting;
            elapsed = 0f;
            timer = Mathf.Max(0.1f, config.orbitDuration);

            int count = Mathf.Max(1, config.phantomCount);
            int realIndex = context.RandomIntRange(0, count);
            int bossLayer = context.BossObject != null ? context.BossObject.layer : 0;

            for (int i = 0; i < count; i++)
            {
                bool isReal = i == realIndex;
                CindakuPhantom phantom = SpawnPhantomEntity(i, isReal, bossLayer);
                phantom.Initialize(isReal, config.requireRangedHit, HandlePhantomHit);
                activePhantoms.Add(phantom);
            }

            UpdatePhantomOrbitPositions(context);
        }

        public bool Tick(float dt, CindakuAttackContext context)
        {
            if (dt <= 0f)
            {
                return false;
            }

            if (subState == SubState.Orbiting)
            {
                elapsed += dt;
                timer -= dt;
                UpdatePhantomOrbitPositions(context);

                if (timer <= 0f)
                {
                    CleanupPhantoms();
                    return true;
                }
                return false;
            }

            timer -= dt;

            if (subState == SubState.CounterAnticipation)
            {
                if (timer <= 0f)
                {
                    subState = SubState.CounterLunging;
                    timer = Mathf.Max(0.05f, config.counterLungeData.activeDuration);
                }
                return false;
            }

            float activeDur = Mathf.Max(0.05f, config.counterLungeData.activeDuration);
            float t = Mathf.Clamp01((activeDur - Mathf.Max(0f, timer)) / activeDur);
            if (context.BossTransform != null)
            {
                context.BossTransform.position = Vector3.Lerp(lungeStartPos, lungeEndPos, t);
            }

            return timer <= 0f;
        }

        public void Cancel(CindakuAttackContext context)
        {
            CleanupPhantoms();
            activeContext = null;
        }

        private void HandlePhantomHit(CindakuPhantom hitPhantom)
        {
            if (subState != SubState.Orbiting || hitPhantom == null)
            {
                return;
            }

            if (!hitPhantom.IsReal)
            {
                activePhantoms.Remove(hitPhantom);
                CindakuObjectUtility.SafeDestroy(hitPhantom.gameObject);
                return;
            }

            Vector3 originGroundPos = activeContext != null
                ? activeContext.Arena.GetGroundPosition(hitPhantom.transform.position)
                : hitPhantom.transform.position;

            CleanupPhantoms();

            if (activeContext == null)
            {
                return;
            }

            BeginCounterLunge(activeContext, originGroundPos);
        }

        private void BeginCounterLunge(CindakuAttackContext context, Vector3 startPos)
        {
            subState = SubState.CounterAnticipation;
            float anticipation = Mathf.Max(0.05f, config.counterLungeAnticipation);
            timer = anticipation;

            Quaternion fallbackRot = context.BossTransform != null ? context.BossTransform.rotation : Quaternion.identity;
            Quaternion facing = context.Arena.GetFacingToPlayer(startPos, fallbackRot);
            Vector3 forward = facing * Vector3.forward;

            if (context.BossTransform != null)
            {
                context.BossTransform.SetPositionAndRotation(startPos, facing);
            }

            lungeStartPos = startPos;
            lungeEndPos = context.Arena.HasPlayer
                ? context.Arena.GetGroundPosition(context.Arena.PlayerPosition)
                : context.Arena.ClampToFloor(startPos + forward * 8f);

            float dashDistance = Mathf.Max(2f, Vector3.Distance(lungeStartPos, lungeEndPos));
            Vector3 midPos = (lungeStartPos + lungeEndPos) * 0.5f;

            context.OnPhantomCounterTriggered?.Invoke();

            context.TelegraphSpawner.SpawnTelegraph(
                TelegraphShape.Line,
                midPos,
                facing,
                new Vector3(2f, 1f, dashDistance),
                anticipation,
                context.HitboxPrefabs.dashHitboxPrefab ?? context.HitboxPrefabs.meleeHitboxPrefab,
                config.counterLungeData,
                context.BossObject,
                onParried: context.OnParried,
                parryLeadIn: anticipation);
        }

        private void UpdatePhantomOrbitPositions(CindakuAttackContext context)
        {
            int count = activePhantoms.Count;
            if (count == 0)
            {
                return;
            }

            Vector3 center = context.Arena.GetGroundPosition(context.Arena.ArenaCenter);
            center.y += config.phantomHeightOffset;
            float angleStep = 360f / count;

            for (int i = 0; i < count; i++)
            {
                CindakuPhantom phantom = activePhantoms[i];
                if (phantom == null) continue;

                float angle = (i * angleStep) + (elapsed * config.orbitSpeed);
                Vector3 pos = center + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * config.orbitRadius;
                phantom.transform.position = pos;
            }
        }

        private CindakuPhantom SpawnPhantomEntity(int index, bool isReal, int layer)
        {
            if (activeContext != null && activeContext.HitboxPrefabs.phantomPrefab != null)
            {
                CindakuPhantom instance = Object.Instantiate(activeContext.HitboxPrefabs.phantomPrefab);
                instance.name = isReal ? "Phantom_Real" : $"Phantom_Fake_{index}";
                instance.gameObject.layer = layer;
                return instance;
            }

            GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            obj.name = isReal ? "Phantom_Real" : $"Phantom_Fake_{index}";
            obj.layer = layer;

            Renderer rend = obj.GetComponent<Renderer>();
            if (rend != null)
            {
                if (propertyBlock == null)
                {
                    propertyBlock = new MaterialPropertyBlock();
                }

                // Subtle greybox readability cue for the real phantom (glowing amber vs muted blue-ash fakes).
                Color tint = isReal
                    ? new Color(1f, 0.78f, 0.25f, 1f)
                    : new Color(0.35f, 0.45f, 0.75f, 1f);
                rend.GetPropertyBlock(propertyBlock);
                propertyBlock.SetColor(BaseColorId, tint);
                propertyBlock.SetColor(ColorId, tint);
                rend.SetPropertyBlock(propertyBlock);
            }

            return obj.AddComponent<CindakuPhantom>();
        }

        private void CleanupPhantoms()
        {
            for (int i = 0; i < activePhantoms.Count; i++)
            {
                if (activePhantoms[i] != null)
                {
                    CindakuObjectUtility.SafeDestroy(activePhantoms[i].gameObject);
                }
            }
            activePhantoms.Clear();
        }
    }
}
