using UnityEngine;

namespace Gurindam.Boss.Cindaku
{
    /// <summary>
    /// Single source of truth for Cindaku's arena center, floor height, phase bounds, and player target.
    /// </summary>
    public class CindakuArenaContext : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField] private Transform arenaCenter;
        [SerializeField] private Transform playerTransform;
        [SerializeField] private Transform floorReference;

        [Header("Arena Bounds")]
        [SerializeField] private float baseArenaRadius = 15f;
        [SerializeField, Range(0.2f, 1f)] private float phase2ShrinkFactor = 0.85f;
        [SerializeField] private float finalStandoffRadius = 6f;
        [SerializeField] private float defaultFloorY = 0f;

        public Vector3 ArenaCenter => arenaCenter != null
            ? arenaCenter.position
            : new Vector3(0f, FloorY, 0f);

        public float FloorY => floorReference != null
            ? floorReference.position.y
            : (arenaCenter != null ? arenaCenter.position.y : defaultFloorY);

        public float CurrentArenaRadius { get; private set; }
        public float BaseArenaRadius => baseArenaRadius;
        public float FinalStandoffRadius => finalStandoffRadius;
        public Transform PlayerTransform => playerTransform;
        public bool HasPlayer => playerTransform != null;
        public Vector3 PlayerPosition => playerTransform != null ? playerTransform.position : ArenaCenter;

        public void Initialize(Transform bossTransform)
        {
            if (floorReference == null && arenaCenter == null && bossTransform != null)
            {
                defaultFloorY = bossTransform.position.y;
            }

            if (playerTransform == null)
            {
                Player player = FindFirstObjectByType<Player>();
                if (player != null)
                {
                    playerTransform = player.transform;
                }
            }

            CurrentArenaRadius = baseArenaRadius;
        }

        public void SetPlayerTransform(Transform player)
        {
            playerTransform = player;
        }

        public void SetArenaCenter(Transform center)
        {
            arenaCenter = center;
        }

        public void SetFloorReference(Transform floor)
        {
            floorReference = floor;
        }

        public void SetFloorY(float y)
        {
            defaultFloorY = y;
        }

        public void ApplyPhaseBounds(CindakuPhase phase)
        {
            switch (phase)
            {
                case CindakuPhase.Phase2:
                case CindakuPhase.Phase3:
                    CurrentArenaRadius = baseArenaRadius * phase2ShrinkFactor;
                    break;
                case CindakuPhase.FinalStandoff:
                    CurrentArenaRadius = finalStandoffRadius;
                    break;
                default:
                    CurrentArenaRadius = baseArenaRadius;
                    break;
            }
        }

        public Vector3 ClampToFloor(Vector3 position)
        {
            float floorY = FloorY;
            if (position.y < floorY)
            {
                position.y = floorY;
            }
            return position;
        }

        public Vector3 GetGroundPosition(Vector3 position)
        {
            position.y = FloorY;
            return position;
        }

        public Quaternion GetFacingToPlayer(Vector3 fromPosition, Quaternion fallbackRotation)
        {
            if (playerTransform == null)
            {
                return fallbackRotation;
            }

            Vector3 dir = playerTransform.position - fromPosition;
            dir.y = 0f;
            return dir.sqrMagnitude > 0.001f ? Quaternion.LookRotation(dir.normalized) : fallbackRotation;
        }

        public Vector3 GetDirectionToPlayer(Vector3 fromPosition, Vector3 fallbackDirection)
        {
            if (playerTransform == null)
            {
                fallbackDirection.y = 0f;
                return fallbackDirection.sqrMagnitude > 0.0001f ? fallbackDirection.normalized : Vector3.forward;
            }

            Vector3 dir = playerTransform.position - fromPosition;
            dir.y = 0f;
            return dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.forward;
        }
    }
}
