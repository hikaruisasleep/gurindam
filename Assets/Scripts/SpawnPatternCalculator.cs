using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Pure-C# spawn offset and anti-overlap geometry helper for <see cref="EnemySpawner"/>.
/// </summary>
public static class SpawnPatternCalculator
{
    public static Vector3 CalculateOffset(
        SpawnPattern pattern,
        int index,
        int totalCount,
        Vector3 playerForward,
        float circleRadius,
        float arcAngle,
        float crossDistance,
        float minSpawnRadius,
        int randomSeed = 0)
    {
        int safeCount = Mathf.Max(1, totalCount);
        float effectiveRadius = Mathf.Max(circleRadius, minSpawnRadius);

        Vector3 forward = playerForward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.0001f)
        {
            forward = Vector3.forward;
        }
        else
        {
            forward.Normalize();
        }

        switch (pattern)
        {
            case SpawnPattern.Circle:
            {
                float angleStep = 360f / safeCount;
                float angleRad = (index * angleStep) * Mathf.Deg2Rad;
                return new Vector3(Mathf.Cos(angleRad), 0f, Mathf.Sin(angleRad)) * effectiveRadius;
            }

            case SpawnPattern.Arc:
            {
                float baseAngle = Mathf.Atan2(forward.z, forward.x) * Mathf.Rad2Deg;
                float startAngle = baseAngle - (arcAngle * 0.5f);
                float stepArc = safeCount > 1 ? arcAngle / (safeCount - 1) : 0f;
                float angleRad = (startAngle + index * stepArc) * Mathf.Deg2Rad;
                return new Vector3(Mathf.Cos(angleRad), 0f, Mathf.Sin(angleRad)) * effectiveRadius;
            }

            case SpawnPattern.Cross:
            {
                int axisIndex = index % 4;
                float multiplier = (index / 4) + 1;
                float dist = Mathf.Max(minSpawnRadius, multiplier * crossDistance);
                const float rootHalf = 0.70710678f;

                if (axisIndex == 0) return new Vector3(rootHalf, 0f, rootHalf) * dist;
                if (axisIndex == 1) return new Vector3(-rootHalf, 0f, rootHalf) * dist;
                if (axisIndex == 2) return new Vector3(rootHalf, 0f, -rootHalf) * dist;
                return new Vector3(-rootHalf, 0f, -rootHalf) * dist;
            }

            case SpawnPattern.Perimeter:
            {
                float perimeterRadius = Mathf.Max(circleRadius * 1.35f, minSpawnRadius);
                float angleStep = 360f / safeCount;
                float angleRad = (index * angleStep) * Mathf.Deg2Rad;
                return new Vector3(Mathf.Cos(angleRad), 0f, Mathf.Sin(angleRad)) * perimeterRadius;
            }

            case SpawnPattern.Pincer:
            {
                Vector3 right = new Vector3(forward.z, 0f, -forward.x).normalized;
                int side = (index % 2 == 0) ? 1 : -1;
                int tier = index / 2;
                float lateralSpread = (tier - (safeCount / 4f)) * 1.5f;
                Vector3 raw = right * (side * effectiveRadius) + forward * lateralSpread;
                if (raw.magnitude < minSpawnRadius)
                {
                    raw = raw.normalized * minSpawnRadius;
                }
                return raw;
            }

            case SpawnPattern.RandomRing:
            {
                float maxRadius = Mathf.Max(effectiveRadius, minSpawnRadius + 2f);
                int seed = randomSeed != 0 ? randomSeed + index * 7919 : (index + 1) * 48611;
                var rng = new System.Random(seed);
                float angleRad = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                float dist = Mathf.Lerp(minSpawnRadius, maxRadius, (float)rng.NextDouble());
                return new Vector3(Mathf.Cos(angleRad), 0f, Mathf.Sin(angleRad)) * dist;
            }

            case SpawnPattern.Line:
            {
                Vector3 right = new Vector3(forward.z, 0f, -forward.x).normalized;
                float spacing = 2.2f;
                float centerOffset = (safeCount - 1) * 0.5f;
                float lateral = (index - centerOffset) * spacing;
                Vector3 raw = forward * effectiveRadius + right * lateral;
                if (raw.magnitude < minSpawnRadius)
                {
                    raw = raw.normalized * minSpawnRadius;
                }
                return raw;
            }

            default:
                return forward * effectiveRadius;
        }
    }

    public static Vector3 ResolveOverlap(
        Vector3 candidate,
        IReadOnlyList<Vector3> existingPositions,
        float minSpacing,
        Vector3 anchorCenter,
        float minAnchorRadius)
    {
        if (existingPositions == null || existingPositions.Count == 0 || minSpacing <= 0f)
        {
            return candidate;
        }

        Vector3 adjusted = candidate;
        float minSpacingSqr = minSpacing * minSpacing;

        for (int pass = 0; pass < 3; pass++)
        {
            bool moved = false;
            for (int i = 0; i < existingPositions.Count; i++)
            {
                Vector3 diff = adjusted - existingPositions[i];
                diff.y = 0f;
                float sqr = diff.sqrMagnitude;
                if (sqr < minSpacingSqr)
                {
                    Vector3 pushDir;
                    if (sqr > 0.0001f)
                    {
                        pushDir = diff.normalized;
                    }
                    else
                    {
                        float fallbackAngle = (i + 1) * 1.04719755f; // 60 deg steps
                        pushDir = new Vector3(Mathf.Cos(fallbackAngle), 0f, Mathf.Sin(fallbackAngle));
                    }

                    adjusted = existingPositions[i] + pushDir * minSpacing;
                    adjusted.y = candidate.y;
                    moved = true;
                }
            }

            Vector3 fromAnchor = adjusted - anchorCenter;
            fromAnchor.y = 0f;
            if (fromAnchor.magnitude < minAnchorRadius)
            {
                Vector3 radial = fromAnchor.sqrMagnitude > 0.0001f ? fromAnchor.normalized : Vector3.forward;
                adjusted = anchorCenter + radial * minAnchorRadius;
                adjusted.y = candidate.y;
            }

            if (!moved)
            {
                break;
            }
        }

        return adjusted;
    }
}
