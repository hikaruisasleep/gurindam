using System.Collections;
using UnityEngine;

namespace Gurindam.Boss.Cindaku
{
    /// <summary>
    /// Spawns (or activates) CindakuBoss and starts the encounter after a configurable delay on scene load.
    /// </summary>
    public class CindakuSpawner : MonoBehaviour
    {
        [Header("Spawn Settings")]
        [SerializeField] private CindakuBoss cindakuPrefabOrInstance;
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private float spawnDelay = 5.0f;

        public CindakuBoss SpawnedBoss { get; private set; }

        private IEnumerator Start()
        {
            yield return new WaitForSeconds(spawnDelay);

            if (cindakuPrefabOrInstance == null)
            {
                yield break;
            }

            CindakuBoss instance = cindakuPrefabOrInstance;
            if (!cindakuPrefabOrInstance.gameObject.scene.IsValid())
            {
                Vector3 pos = spawnPoint != null ? spawnPoint.position : transform.position;
                Quaternion rot = spawnPoint != null ? spawnPoint.rotation : Quaternion.identity;
                instance = Instantiate(cindakuPrefabOrInstance, pos, rot);
            }
            else
            {
                instance.gameObject.SetActive(true);
            }

            SpawnedBoss = instance;
            instance.StartEncounter();
        }
    }
}
