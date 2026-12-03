using System.Collections;
using UnityEngine;

namespace Gurindam.Boss.Cindaku
{
    /// <summary>
    /// Spawns (or activates) Cindaku and starts Phase 1 after a configurable delay on scene load.
    /// </summary>
    public class CindakuSpawner : MonoBehaviour
    {
        [Header("Spawn Settings")]
        [SerializeField] private CindakuPhase1Sequencer cindakuPrefabOrInstance;
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private float spawnDelay = 5.0f;

        private IEnumerator Start()
        {
            yield return new WaitForSeconds(spawnDelay);

            if (cindakuPrefabOrInstance == null)
            {
                yield break;
            }

            CindakuPhase1Sequencer instance = cindakuPrefabOrInstance;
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

            instance.StartPhase1Loop();
        }
    }
}
