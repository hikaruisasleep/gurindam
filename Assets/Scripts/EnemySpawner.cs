using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

public enum SpawnPattern
{
    Circle = 0,
    Arc = 1,
    Cross = 2,
    Perimeter = 3,
    Pincer = 4,
    RandomRing = 5,
    Line = 6
}

[System.Serializable]
public class WaveSpawnEntry
{
    public GameObject enemyPrefab;
    public int count = 1;
    public bool overridePattern = false;
    public SpawnPattern pattern = SpawnPattern.Circle;
    public float spawnDelaySeconds = -1f;
}

[System.Serializable]
public class Wave
{
    public string waveName = "New Wave";
    public GameObject enemyPrefab;
    public GameObject durjanaPrefab;
    public int enemyCount = 5;
    public float spawnDelaySeconds = 0f;

    public SpawnPattern pattern = SpawnPattern.Circle;
    public float circleRadius = 8f;
    public float arcAngle = 120f;
    public float crossDistance = 4f;

    [Header("Mixed Composition (Optional)")]
    public List<WaveSpawnEntry> entries = new List<WaveSpawnEntry>();

    public List<WaveSpawnEntry> GetEffectiveEntries()
    {
        if (entries != null && entries.Count > 0)
        {
            return entries;
        }

        return new List<WaveSpawnEntry>
        {
            new WaveSpawnEntry
            {
                enemyPrefab = enemyPrefab,
                count = enemyCount,
                overridePattern = false,
                pattern = pattern,
                spawnDelaySeconds = spawnDelaySeconds
            }
        };
    }

    public int GetTotalEnemyCount()
    {
        List<WaveSpawnEntry> effective = GetEffectiveEntries();
        int total = 0;
        for (int i = 0; i < effective.Count; i++)
        {
            if (effective[i] != null && effective[i].count > 0)
            {
                total += effective[i].count;
            }
        }
        return total;
    }
}

public class EnemySpawner : MonoBehaviour
{
    public enum SpawnerState
    {
        Waiting, Spawning, Active, Finished
    }

    [Header("Events")]
    public UnityEvent onAllWavesCompleted;

    [Header("Target & References")]
    [SerializeField] private Transform playerXf;
    [SerializeField] private List<Wave> waves = new List<Wave>();

    [Header("Validation & Safe Margin")]
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private LayerMask obstacleLayer;
    [SerializeField] private float minSpawnRadius = 4f; // Enforces minimum distance from player
    [SerializeField] private float enemySpawnRadius = 0.5f;
    [SerializeField] private float minSpawnSpacing = 1.4f;
    [SerializeField] private float maxGroundRayDistance = 15f;
    [SerializeField] private bool useNavMeshValidation = false;

    [Header("Wave Timing")]
    [SerializeField] private float minSecondsBetweenWaves = 3f;

    private int currentWaveIndex = 0;
    private SpawnerState state = SpawnerState.Waiting;
    private readonly List<GameObject> enemies = new List<GameObject>();
    private readonly List<Vector3> waveSpawnPositions = new List<Vector3>();
    private float countdown;

    public int CurrentWaveIndex => currentWaveIndex;
    public int TotalWaveCount => waves != null ? waves.Count : 0;
    public int AliveEnemyCount => enemies.Count;
    public SpawnerState CurrentState => state;

    void Start()
    {
        countdown = minSecondsBetweenWaves;

        if (playerXf == null)
        {
            Player player = FindFirstObjectByType<Player>();
            if (player != null)
            {
                playerXf = player.transform;
            }
            else
            {
                Debug.LogWarning("EnemySpawner: Player not found in scene.");
            }
        }
    }

    void Update()
    {
        switch (state)
        {
            case SpawnerState.Active:
                for (int i = enemies.Count - 1; i >= 0; i--)
                {
                    if (enemies[i] == null)
                    {
                        enemies.RemoveAt(i);
                    }
                }

                if (enemies.Count == 0)
                {
                    OnWaveComplete();
                }
                return;

            case SpawnerState.Waiting:
                countdown -= Time.deltaTime;
                if (countdown <= 0f)
                {
                    if (currentWaveIndex < waves.Count)
                    {
                        StartCoroutine(SpawnWave(waves[currentWaveIndex]));
                    }
                    else
                    {
                        state = SpawnerState.Finished;
                    }
                }
                return;

            default:
                return;
        }
    }

    void OnWaveComplete()
    {
        Debug.Log($"Wave {currentWaveIndex + 1}: {waves[currentWaveIndex].waveName} completed");
        currentWaveIndex++;

        if (currentWaveIndex < waves.Count)
        {
            state = SpawnerState.Waiting;
            countdown = minSecondsBetweenWaves;
        }
        else
        {
            state = SpawnerState.Finished;
            onAllWavesCompleted?.Invoke();
        }
    }

    private IEnumerator SpawnWave(Wave wave)
    {
        state = SpawnerState.Spawning;

        if (playerXf == null)
        {
            Debug.LogError("Unable to spawn wave: Player reference is missing.");
            countdown = Mathf.Max(0.5f, minSecondsBetweenWaves);
            state = SpawnerState.Waiting;
            yield break;
        }

        waveSpawnPositions.Clear();
        List<WaveSpawnEntry> effectiveEntries = wave.GetEffectiveEntries();
        int totalWaveCount = Mathf.Max(1, wave.GetTotalEnemyCount());
        int globalIdx = 0;

        for (int e = 0; e < effectiveEntries.Count; e++)
        {
            WaveSpawnEntry entry = effectiveEntries[e];
            if (entry == null || entry.enemyPrefab == null || entry.count <= 0)
            {
                continue;
            }

            SpawnPattern entryPattern = entry.overridePattern ? entry.pattern : wave.pattern;
            float delay = entry.spawnDelaySeconds >= 0f ? entry.spawnDelaySeconds : wave.spawnDelaySeconds;

            for (int i = 0; i < entry.count; i++)
            {
                SpawnEnemy(wave, entry.enemyPrefab, entryPattern, globalIdx, totalWaveCount);
                globalIdx++;

                if (delay > 0f && globalIdx < totalWaveCount)
                {
                    yield return new WaitForSeconds(delay);
                }
            }
        }

        state = SpawnerState.Active;
    }

    void SpawnEnemy(Wave wave, GameObject prefab, SpawnPattern pattern, int idx, int totalCount)
    {
        Vector3 rawPos = CalculateRawSpawnPosition(wave, pattern, idx, totalCount);
        Vector3 validPos = ValidateSpawnPosition(rawPos, idx, totalCount);
        validPos = SpawnPatternCalculator.ResolveOverlap(
            validPos,
            waveSpawnPositions,
            minSpawnSpacing,
            playerXf.position,
            minSpawnRadius);
        waveSpawnPositions.Add(validPos);

        Vector3 direction = (playerXf.position - validPos).normalized;
        direction.y = 0;

        GameObject selectedPrefab = prefab != null ? prefab : wave.enemyPrefab;
        if ((wave.entries == null || wave.entries.Count == 0) && selectedPrefab == wave.enemyPrefab && wave.durjanaPrefab != null && Random.value > 0.5f)
        {
            selectedPrefab = wave.durjanaPrefab;
        }
        if (selectedPrefab == null)
        {
            Debug.LogError("[EnemySpawner] SpawnEnemy called with null prefab.");
            return;
        }

        GameObject enemyInst = Instantiate(selectedPrefab, validPos, Quaternion.identity);

        if (direction != Vector3.zero)
        {
            enemyInst.transform.rotation = Quaternion.LookRotation(direction);
        }
        enemies.Add(enemyInst);
    }

    private Vector3 CalculateRawSpawnPosition(Wave wave, SpawnPattern pattern, int idx, int totalCount)
    {
        int seed = (currentWaveIndex + 1) * 10007 + Time.frameCount;
        Vector3 offset = SpawnPatternCalculator.CalculateOffset(
            pattern,
            idx,
            totalCount,
            playerXf.forward,
            wave.circleRadius,
            wave.arcAngle,
            wave.crossDistance,
            minSpawnRadius,
            seed);

        return playerXf.position + offset;
    }

    private Vector3 ValidateSpawnPosition(Vector3 rawPos, int idx, int totalCount)
    {
        Vector3 playerPos = playerXf.position;

        // 1. Optional NavMesh Validation
        if (useNavMeshValidation && NavMesh.SamplePosition(rawPos, out NavMeshHit navHit, 5f, NavMesh.AllAreas))
        {
            if (Vector3.Distance(playerPos, navHit.position) >= minSpawnRadius)
            {
                return navHit.position;
            }
        }

        // 2. Enforce Minimum Distance & Direction Vector
        Vector3 dirFromPlayer = rawPos - playerPos;
        dirFromPlayer.y = 0;
        float distFromPlayer = dirFromPlayer.magnitude;

        if (distFromPlayer < minSpawnRadius)
        {
            if (distFromPlayer < 0.01f)
            {
                float fallbackAngle = (idx * 360f / Mathf.Max(1, totalCount)) * Mathf.Deg2Rad;
                dirFromPlayer = new Vector3(Mathf.Cos(fallbackAngle), 0f, Mathf.Sin(fallbackAngle));
            }
            else
            {
                dirFromPlayer.Normalize();
            }
            distFromPlayer = minSpawnRadius;
        }
        else
        {
            dirFromPlayer.Normalize();
        }

        Vector3 targetPos = playerPos + dirFromPlayer * distFromPlayer;

        // 3. Wall Collision Handling (Raycast Outward from Player)
        if (obstacleLayer.value != 0 && Physics.Raycast(playerPos, dirFromPlayer, out RaycastHit wallHit, distFromPlayer, obstacleLayer))
        {
            float safeWallDist = Mathf.Max(minSpawnRadius * 0.8f, wallHit.distance - (enemySpawnRadius + 0.3f));
            targetPos = playerPos + dirFromPlayer * safeWallDist;
        }

        // 4. Ground Snapping (Raycast Downward)
        Vector3 rayOrigin = targetPos + Vector3.up * 10f;
        if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit groundHit, maxGroundRayDistance, groundLayer))
        {
            targetPos.y = groundHit.point.y;
        }
        else
        {
            targetPos.y = playerPos.y;
        }

        return targetPos;
    }

    private void OnDrawGizmosSelected()
    {
        if (playerXf == null || waves == null || waves.Count == 0) return;

        Gizmos.color = Color.cyan;
        Wave currentWave = waves[Mathf.Clamp(currentWaveIndex, 0, waves.Count - 1)];
        List<WaveSpawnEntry> effective = currentWave.GetEffectiveEntries();
        int totalCount = Mathf.Max(1, currentWave.GetTotalEnemyCount());
        int globalIdx = 0;

        for (int e = 0; e < effective.Count; e++)
        {
            WaveSpawnEntry entry = effective[e];
            if (entry == null || entry.count <= 0) continue;

            SpawnPattern pat = entry.overridePattern ? entry.pattern : currentWave.pattern;
            for (int i = 0; i < entry.count; i++)
            {
                Vector3 raw = CalculateRawSpawnPosition(currentWave, pat, globalIdx, totalCount);
                Vector3 validated = Application.isPlaying ? ValidateSpawnPosition(raw, globalIdx, totalCount) : raw;
                Gizmos.DrawWireSphere(validated, enemySpawnRadius);
                globalIdx++;
            }
        }
    }
}
