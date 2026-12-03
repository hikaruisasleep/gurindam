using UnityEngine;

/// <summary>
/// Selects the best damageable target in range using aim cone, line-of-sight, distance tolerance, and Enemy HP.
/// </summary>
public class PlayerAutoTargeting : MonoBehaviour
{
    [Header("Auto-Targeting")]
    public float targetDetectionRadius = 25f;
    public LayerMask enemyLayer;
    [Range(0f, 1f)]
    public float targetConeThreshold = 0f;
    public float targetDistanceTolerance = 2.0f;

    public Transform GetAutoTarget(Vector3 moveInput, Vector3 mouseWorldPos)
    {
        Collider[] hitColliders = Physics.OverlapSphere(transform.position, targetDetectionRadius, enemyLayer);

        Transform bestTarget = null;
        float bestDistance = Mathf.Infinity;

        Vector3 searchDirection = mouseWorldPos - transform.position;
        searchDirection.y = 0f;
        searchDirection.Normalize();
        if (searchDirection == Vector3.zero)
        {
            searchDirection = transform.forward;
        }

        foreach (Collider col in hitColliders)
        {
            IDamageable damageable = col.GetComponentInParent<IDamageable>();
            if (damageable == null) continue;

            Component damageableComp = damageable as Component;
            if (damageableComp == null) continue;

            Transform enemyTransform = damageableComp.transform;

            Vector3 toEnemy = enemyTransform.position - transform.position;
            toEnemy.y = 0f;
            float distance = toEnemy.magnitude;

            Vector3 start = transform.position + Vector3.up * 1f;
            Vector3 end = enemyTransform.position + Vector3.up * 1f;
            if (Physics.Linecast(start, end, LayerMask.GetMask("Obstacles"))) continue;

            float alignment = Vector3.Dot(searchDirection, toEnemy.normalized);
            bool inCone = alignment >= targetConeThreshold;

            if (bestTarget == null)
            {
                bestTarget = enemyTransform;
                bestDistance = distance;
                continue;
            }

            Enemy bestEnemy = bestTarget.GetComponent<Enemy>();
            Vector3 toBest = bestTarget.position - transform.position;
            toBest.y = 0f;
            float bestAlignment = Vector3.Dot(searchDirection, toBest.normalized);
            bool bestInCone = bestAlignment >= targetConeThreshold;

            // 1. Aim direction cone (highest priority)
            if (inCone != bestInCone)
            {
                if (inCone)
                {
                    bestTarget = enemyTransform;
                    bestDistance = distance;
                }
                continue;
            }

            // 2. Distance check with tolerance for health prioritization
            float distanceDifference = distance - bestDistance;
            if (Mathf.Abs(distanceDifference) < targetDistanceTolerance)
            {
                // 3. Enemy health (lowest priority)
                Enemy enemy = col.GetComponentInParent<Enemy>();
                if (enemy != null && bestEnemy != null && enemy.CurrentHealth < bestEnemy.CurrentHealth)
                {
                    bestTarget = enemyTransform;
                    bestDistance = distance;
                }
            }
            else
            {
                if (distance < bestDistance)
                {
                    bestTarget = enemyTransform;
                    bestDistance = distance;
                }
            }
        }

        return bestTarget;
    }
}
