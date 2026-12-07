using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gurindam.Boss.Cindaku
{
    /// <summary>
    /// Deterministic, cancellable ground-telegraph spawner for greybox spatial zoning (US-M4).
    /// Manages anticipation timers, ref-counted parryable windows, and active BossAttackHitbox cleanup.
    /// </summary>
    public class TelegraphHitboxSpawner : MonoBehaviour
    {
        private class ActiveTelegraph
        {
            public TelegraphShape shape;
            public Vector3 position;
            public Quaternion rotation;
            public Vector3 scale;
            public float anticipationDuration;
            public float parryLeadIn;
            public float elapsed;
            public BossAttackHitbox hitboxPrefab;
            public BossHitboxData hitboxData;
            public GameObject attacker;
            public Action onParried;
            public Action<BossAttackHitbox> onHitboxSpawned;
            public GameObject visualObj;
            public bool hitboxSpawned;
            public bool parryWindowOpened;
            public bool parryWindowClosed;
        }

        [Header("Greybox Telegraph Visuals")]
        [SerializeField] private Color unparryableColor = new Color(0.85f, 0.15f, 0.15f, 0.45f);
        [SerializeField] private Color parryableColor = new Color(1f, 0.75f, 0.1f, 0.55f);

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private readonly List<ActiveTelegraph> activeTelegraphs = new List<ActiveTelegraph>();
        private readonly List<BossAttackHitbox> activeHitboxes = new List<BossAttackHitbox>();
        private MaterialPropertyBlock propertyBlock;
        private Action<bool> onParryWindowChanged;
        private Func<float> floorYProvider;
        private int activeParryWindowCount;

        public int ActiveTelegraphCount => activeTelegraphs.Count;
        public int ActiveHitboxCount
        {
            get
            {
                PruneInactiveHitboxes();
                return activeHitboxes.Count;
            }
        }
        public bool HasActiveParryWindow => activeParryWindowCount > 0;

        public void Initialize(Action<bool> parryWindowChangedCallback = null, Func<float> floorYProvider = null)
        {
            onParryWindowChanged = parryWindowChangedCallback;
            this.floorYProvider = floorYProvider;
            if (propertyBlock == null)
            {
                propertyBlock = new MaterialPropertyBlock();
            }
        }

        public void SpawnTelegraph(
            TelegraphShape shape,
            Vector3 position,
            Quaternion rotation,
            Vector3 scale,
            float anticipationDuration,
            BossAttackHitbox hitboxPrefab,
            BossHitboxData hitboxData,
            GameObject attacker,
            Action onParried = null,
            float parryLeadIn = 0f,
            Action<BossAttackHitbox> onHitboxSpawned = null)
        {
            if (floorYProvider != null)
            {
                float minY = floorYProvider();
                if (position.y < minY)
                {
                    position.y = minY;
                }
            }

            float clampedAnticipation = Mathf.Clamp(anticipationDuration, 0.05f, 5f);
            float clampedLeadIn = Mathf.Clamp(parryLeadIn, 0f, clampedAnticipation);

            ActiveTelegraph entry = new ActiveTelegraph
            {
                shape = shape,
                position = position,
                rotation = rotation,
                scale = scale,
                anticipationDuration = clampedAnticipation,
                parryLeadIn = clampedLeadIn,
                elapsed = 0f,
                hitboxPrefab = hitboxPrefab,
                hitboxData = hitboxData,
                attacker = attacker,
                onParried = onParried,
                onHitboxSpawned = onHitboxSpawned,
                visualObj = CreateGreyboxTelegraph(shape, position, rotation, scale, hitboxData.isParryable)
            };

            // If parryLeadIn covers the entire anticipation, open the parry window immediately.
            if (hitboxData.isParryable && clampedLeadIn >= clampedAnticipation)
            {
                OpenParryWindow(entry);
            }

            activeTelegraphs.Add(entry);
        }

        public void Tick(float dt)
        {
            PruneInactiveHitboxes();

            if (dt <= 0f || activeTelegraphs.Count == 0)
            {
                return;
            }

            for (int i = activeTelegraphs.Count - 1; i >= 0; i--)
            {
                ActiveTelegraph entry = activeTelegraphs[i];
                entry.elapsed += dt;

                if (!entry.hitboxData.isParryable)
                {
                    if (entry.elapsed >= entry.anticipationDuration)
                    {
                        CindakuObjectUtility.SafeDestroy(entry.visualObj);
                        entry.visualObj = null;
                        SpawnHitboxForEntry(entry, entry.onParried);
                        activeTelegraphs.RemoveAt(i);
                    }
                    continue;
                }

                // Parryable telegraph lifecycle:
                // 1. Open parry window at anticipation - parryLeadIn
                float parryStart = Mathf.Max(0f, entry.anticipationDuration - entry.parryLeadIn);
                if (!entry.parryWindowOpened && entry.elapsed >= parryStart)
                {
                    OpenParryWindow(entry);
                }

                // 2. Spawn parryable hitbox at anticipationDuration while keeping yellow telegraph visible
                if (!entry.hitboxSpawned && entry.elapsed >= entry.anticipationDuration)
                {
                    entry.hitboxSpawned = true;
                    SpawnHitboxForEntry(entry, () =>
                    {
                        CloseParryWindow(entry);
                        CindakuObjectUtility.SafeDestroy(entry.visualObj);
                        entry.visualObj = null;
                        entry.onParried?.Invoke();
                    });
                }

                // 3. End parryable active window at anticipation + activeDuration
                float endTime = entry.anticipationDuration + Mathf.Max(0.01f, entry.hitboxData.activeDuration);
                if (entry.elapsed >= endTime)
                {
                    CloseParryWindow(entry);
                    CindakuObjectUtility.SafeDestroy(entry.visualObj);
                    entry.visualObj = null;
                    activeTelegraphs.RemoveAt(i);
                }
            }
        }

        public void CancelAll()
        {
            for (int i = 0; i < activeTelegraphs.Count; i++)
            {
                ActiveTelegraph entry = activeTelegraphs[i];
                CindakuObjectUtility.SafeDestroy(entry.visualObj);
            }
            activeTelegraphs.Clear();

            for (int i = 0; i < activeHitboxes.Count; i++)
            {
                if (activeHitboxes[i] != null)
                {
                    activeHitboxes[i].Cancel();
                }
            }
            activeHitboxes.Clear();

            if (activeParryWindowCount > 0)
            {
                activeParryWindowCount = 0;
                onParryWindowChanged?.Invoke(false);
            }
        }

        private void OnDestroy()
        {
            CancelAll();
        }

        private void SpawnHitboxForEntry(ActiveTelegraph entry, Action parriedCallback)
        {
            if (entry.hitboxPrefab == null)
            {
                return;
            }

            float? floorY = floorYProvider != null ? floorYProvider() : (float?)null;
            BossAttackHitbox hitbox = Instantiate(entry.hitboxPrefab, entry.position, entry.rotation);
            hitbox.Initialize(entry.attacker, entry.rotation * Vector3.forward, entry.hitboxData, parriedCallback, floorY);
            activeHitboxes.Add(hitbox);
            entry.onHitboxSpawned?.Invoke(hitbox);
        }

        private void OpenParryWindow(ActiveTelegraph entry)
        {
            if (entry.parryWindowOpened)
            {
                return;
            }

            entry.parryWindowOpened = true;
            activeParryWindowCount++;
            if (activeParryWindowCount == 1)
            {
                onParryWindowChanged?.Invoke(true);
            }
        }

        private void CloseParryWindow(ActiveTelegraph entry)
        {
            if (!entry.parryWindowOpened || entry.parryWindowClosed)
            {
                return;
            }

            entry.parryWindowClosed = true;
            if (activeParryWindowCount > 0)
            {
                activeParryWindowCount--;
                if (activeParryWindowCount == 0)
                {
                    onParryWindowChanged?.Invoke(false);
                }
            }
        }

        private void PruneInactiveHitboxes()
        {
            for (int i = activeHitboxes.Count - 1; i >= 0; i--)
            {
                if (activeHitboxes[i] == null || !activeHitboxes[i].IsActive)
                {
                    activeHitboxes.RemoveAt(i);
                }
            }
        }

        private GameObject CreateGreyboxTelegraph(
            TelegraphShape shape,
            Vector3 position,
            Quaternion rotation,
            Vector3 scale,
            bool isParryable)
        {
            PrimitiveType primitive = shape == TelegraphShape.Circle ? PrimitiveType.Cylinder : PrimitiveType.Cube;
            GameObject obj = GameObject.CreatePrimitive(primitive);
            obj.name = $"Telegraph_{shape}";

            Collider col = obj.GetComponent<Collider>();
            if (col != null)
            {
                CindakuObjectUtility.SafeDestroy(col);
            }

            obj.transform.SetPositionAndRotation(position + Vector3.up * 0.02f, rotation);
            obj.transform.localScale = new Vector3(scale.x, 0.02f, scale.z);

            Renderer rend = obj.GetComponent<Renderer>();
            if (rend != null)
            {
                if (propertyBlock == null)
                {
                    propertyBlock = new MaterialPropertyBlock();
                }

                Color targetColor = isParryable ? parryableColor : unparryableColor;
                rend.GetPropertyBlock(propertyBlock);
                propertyBlock.SetColor(BaseColorId, targetColor);
                propertyBlock.SetColor(ColorId, targetColor);
                rend.SetPropertyBlock(propertyBlock);
            }

            return obj;
        }
    }
}
