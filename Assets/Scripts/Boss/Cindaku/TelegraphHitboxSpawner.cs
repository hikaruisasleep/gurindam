using System;
using System.Collections;
using UnityEngine;

namespace Gurindam.Boss.Cindaku
{
    public enum TelegraphShape
    {
        Line,
        Cone,
        Crescent,
        Circle
    }

    /// <summary>
    /// Reusable ground-telegraph controller for greybox spatial zoning (US-M4).
    /// Syncs BossAttackHitbox activation strictly to the end of the anticipation timer.
    /// </summary>
    public class TelegraphHitboxSpawner : MonoBehaviour
    {
        [Header("Greybox Telegraph Visuals")]
        [SerializeField] private Color unparryableColor = new Color(0.85f, 0.15f, 0.15f, 0.45f);
        [SerializeField] private Color parryableColor = new Color(1f, 0.75f, 0.1f, 0.55f);

        private bool hasMinFloorY;
        private float minFloorY;

        private void Awake()
        {
            GameObject spawner = GameObject.Find("Spawner");
            if (spawner != null)
            {
                hasMinFloorY = true;
                minFloorY = spawner.transform.position.y;
            }
        }

        public Coroutine SpawnTelegraph(
            TelegraphShape shape,
            Vector3 position,
            Quaternion rotation,
            Vector3 scale,
            float anticipationDuration,
            BossAttackHitbox hitboxPrefab,
            BossHitboxData hitboxData,
            GameObject attacker,
            Action onParried = null)
        {
            if (hasMinFloorY && position.y < minFloorY)
            {
                position.y = minFloorY;
            }

            return StartCoroutine(TelegraphRoutine(
                shape, position, rotation, scale,
                Mathf.Clamp(anticipationDuration, 0.1f, 5f),
                hitboxPrefab, hitboxData, attacker, onParried));
        }

        private IEnumerator TelegraphRoutine(
            TelegraphShape shape,
            Vector3 position,
            Quaternion rotation,
            Vector3 scale,
            float anticipationDuration,
            BossAttackHitbox hitboxPrefab,
            BossHitboxData hitboxData,
            GameObject attacker,
            Action onParried)
        {
            GameObject telegraphObj = CreateGreyboxTelegraph(shape, position, rotation, scale, hitboxData.isParryable);

            if (hitboxData.isParryable)
            {
                CindakuStateMachine sm = attacker != null ? attacker.GetComponent<CindakuStateMachine>() : null;
                if (sm != null) sm.IsParryableWindowActive = true;

                // Keep the yellow parryable telegraph active during the parryable hitbox window.
                if (hitboxPrefab != null)
                {
                    BossAttackHitbox hitbox = Instantiate(hitboxPrefab, position, rotation);
                    hitbox.Initialize(attacker, rotation * Vector3.forward, hitboxData, () =>
                    {
                        if (sm != null) sm.IsParryableWindowActive = false;
                        if (telegraphObj != null) Destroy(telegraphObj);
                        onParried?.Invoke();
                    });
                }

                yield return new WaitForSeconds(hitboxData.activeDuration);

                if (sm != null) sm.IsParryableWindowActive = false;
                if (telegraphObj != null)
                {
                    Destroy(telegraphObj);
                }
                yield break;
            }

            yield return new WaitForSeconds(anticipationDuration);

            if (telegraphObj != null)
            {
                Destroy(telegraphObj);
            }

            if (hitboxPrefab != null)
            {
                BossAttackHitbox hitbox = Instantiate(hitboxPrefab, position, rotation);
                hitbox.Initialize(attacker, rotation * Vector3.forward, hitboxData, onParried);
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

            // Remove collider so the telegraph itself never blocks movement or triggers hits.
            Collider col = obj.GetComponent<Collider>();
            if (col != null)
            {
                Destroy(col);
            }

            obj.transform.SetPositionAndRotation(position + Vector3.up * 0.02f, rotation);
            obj.transform.localScale = new Vector3(scale.x, 0.02f, scale.z);

            Renderer rend = obj.GetComponent<Renderer>();
            if (rend != null)
            {
                rend.material.color = isParryable ? parryableColor : unparryableColor;
            }

            return obj;
        }
    }
}
