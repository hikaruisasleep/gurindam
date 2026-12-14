using System.Collections.Generic;
using UnityEngine;

namespace Gurindam.Boss.Cindaku
{
    /// <summary>
    /// Phase 1: Spawns 5 fan markers that track player position, lock trajectory, and fire straight (US-M6).
    /// </summary>
    public sealed class TalismanFanAttack : ICindakuAttack
    {
        private enum SubState
        {
            Tracking,
            Recovery
        }

        private readonly TalismanFanConfig config;
        private readonly List<GameObject> markers = new List<GameObject>();
        private SubState subState;
        private float timer;

        public string AttackName => "TalismanFan";
        public int ActiveMarkerCount => markers.Count;

        public TalismanFanAttack(TalismanFanConfig config)
        {
            this.config = config;
        }

        public void Enter(CindakuAttackContext context)
        {
            CleanupMarkers();
            subState = SubState.Tracking;
            timer = Mathf.Max(0.05f, config.trackDuration);

            int count = Mathf.Max(1, config.count);
            for (int i = 0; i < count; i++)
            {
                GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
                marker.name = $"TalismanMarker_{i}";
                Collider col = marker.GetComponent<Collider>();
                if (col != null)
                {
                    CindakuObjectUtility.SafeDestroy(col);
                }
                marker.transform.localScale = Vector3.one * 0.35f;
                markers.Add(marker);
            }

            UpdateMarkerTransforms(context);
        }

        public bool Tick(float dt, CindakuAttackContext context)
        {
            if (dt <= 0f)
            {
                return false;
            }

            timer -= dt;

            if (subState == SubState.Tracking)
            {
                UpdateMarkerTransforms(context);
                if (timer <= 0f)
                {
                    FireProjectiles(context);
                    CleanupMarkers();
                    subState = SubState.Recovery;
                    timer = Mathf.Max(0.05f, config.postFireRecovery);
                }
                return false;
            }

            return timer <= 0f;
        }

        public void Cancel(CindakuAttackContext context)
        {
            CleanupMarkers();
        }

        private void UpdateMarkerTransforms(CindakuAttackContext context)
        {
            Vector3 bossPos = context.BossTransform != null ? context.BossTransform.position : Vector3.zero;
            Quaternion fallbackRot = context.BossTransform != null ? context.BossTransform.rotation : Quaternion.identity;
            Quaternion baseRot = context.Arena.GetFacingToPlayer(bossPos, fallbackRot);
            if (context.BossTransform != null)
            {
                context.BossTransform.rotation = baseRot;
            }

            int count = markers.Count;
            float startAngle = -config.spreadAngle * 0.5f;
            float step = count > 1 ? config.spreadAngle / (count - 1) : 0f;

            for (int i = 0; i < count; i++)
            {
                if (markers[i] == null) continue;
                Quaternion rot = baseRot * Quaternion.Euler(0f, startAngle + step * i, 0f);
                markers[i].transform.SetPositionAndRotation(
                    bossPos + Vector3.up * 1.2f + rot * Vector3.forward * 1.5f,
                    rot);
            }
        }

        private void FireProjectiles(CindakuAttackContext context)
        {
            BossAttackHitbox prefab = context.HitboxPrefabs.projectileHitboxPrefab;
            if (prefab == null)
            {
                return;
            }

            float floorY = context.Arena.FloorY;
            for (int i = 0; i < markers.Count; i++)
            {
                if (markers[i] == null) continue;
                BossAttackHitbox proj = Object.Instantiate(
                    prefab,
                    markers[i].transform.position,
                    markers[i].transform.rotation);
                proj.Initialize(
                    context.BossObject,
                    markers[i].transform.forward,
                    config.hitboxData,
                    minFloorY: floorY);
            }
        }

        private void CleanupMarkers()
        {
            for (int i = 0; i < markers.Count; i++)
            {
                CindakuObjectUtility.SafeDestroy(markers[i]);
            }
            markers.Clear();
        }
    }
}
