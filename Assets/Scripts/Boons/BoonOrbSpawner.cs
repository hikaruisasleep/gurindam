using System;
using System.Collections.Generic;
using Gurindam.Dialogue;
using Gurindam.SaveSystem;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gurindam.Boons
{
    /// <summary>
    /// Spawns 4 orbs for 4 randomly-selected Puteri when all EnemySpawner waves are completed.
    /// Automatically resolves scene references (EnemySpawner, BoonSelectionUI) across scene loads.
    /// </summary>
    public class BoonOrbSpawner : MonoBehaviour
    {
        [Serializable]
        public struct PrincessDialoguePool
        {
            public BoonPrincess princess;
            public List<DialogueSequence> sequences;
        }

        [Header("References")]
        [SerializeField] private EnemySpawner enemySpawner;
        [SerializeField] private BoonOrb orbPrefab;
        [SerializeField] private BoonSelectionUI selectionUI;

        [Header("Dialogue Integration")]
        [SerializeField] private List<PrincessDialoguePool> princessDialogues = new List<PrincessDialoguePool>();

        [Header("Layout")]
        [SerializeField] private float spawnRadius = 3.5f;
        [SerializeField] private float spawnHeightOffset = 1f;

        private readonly List<BoonOrb> activeOrbs = new List<BoonOrb>();

        private void Awake()
        {
            ResolveSceneReferences();
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            BindSpawner();
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            UnbindSpawner();
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            UnbindSpawner();
            enemySpawner = null;
            selectionUI = null;
            ResolveSceneReferences();
            BindSpawner();
        }

        private void ResolveSceneReferences()
        {
            if (enemySpawner == null)
            {
                enemySpawner = FindFirstObjectByType<EnemySpawner>();
            }

            if (selectionUI == null)
            {
                selectionUI = FindFirstObjectByType<BoonSelectionUI>(FindObjectsInactive.Include);
            }
        }

        private void BindSpawner()
        {
            if (enemySpawner != null)
            {
                enemySpawner.onAllWavesCompleted.RemoveListener(SpawnBoonOrbs);
                enemySpawner.onAllWavesCompleted.AddListener(SpawnBoonOrbs);
            }
        }

        private void UnbindSpawner()
        {
            if (enemySpawner != null)
            {
                enemySpawner.onAllWavesCompleted.RemoveListener(SpawnBoonOrbs);
            }
        }

        public void SpawnBoonOrbs()
        {
            ClearActiveOrbs();
            ResolveSceneReferences();

            if (orbPrefab == null)
            {
                Debug.LogWarning("[BoonOrbSpawner] orbPrefab is not assigned.");
                return;
            }

            GameObject spawnerGo = GameObject.Find("Spawner");
            Transform centerTransform = spawnerGo != null
                ? spawnerGo.transform
                : (enemySpawner != null ? enemySpawner.transform : transform);

            Vector3 center = centerTransform.position;
            Vector3 forward = centerTransform.forward;
            List<BoonPrincess> chosen = PickRandomPrincesses(4);

            int count = chosen.Count;
            for (int i = 0; i < count; i++)
            {
                float t = count > 1 ? i / (float)(count - 1) : 0.5f;
                float angleDeg = Mathf.Lerp(-90f, 90f, t);
                Vector3 dir = Quaternion.Euler(0f, angleDeg, 0f) * forward;
                Vector3 pos = center + dir * spawnRadius + Vector3.up * spawnHeightOffset;

                BoonOrb orb = Instantiate(orbPrefab, pos, Quaternion.identity);
                orb.Initialize(chosen[i], HandleOrbInteracted);
                activeOrbs.Add(orb);
            }
        }

        private void HandleOrbInteracted(BoonOrb orb)
        {
            BoonPrincess princess = orb.Princess;
            DialogueSequence sequence = FindBestDialogueForPrincess(princess);

            if (sequence != null && DialogueManager.Instance != null)
            {
                DialogueManager.Instance.StartDialogue(sequence, () => OpenSelectionForPrincess(princess));
                return;
            }

            OpenSelectionForPrincess(princess);
        }

        private void OpenSelectionForPrincess(BoonPrincess princess)
        {
            if (selectionUI == null)
            {
                selectionUI = FindFirstObjectByType<BoonSelectionUI>(FindObjectsInactive.Include);
            }

            if (selectionUI != null)
            {
                selectionUI.OpenForPrincess(princess, ClearActiveOrbs);
            }
            else
            {
                ClearActiveOrbs();
            }
        }

        private DialogueSequence FindBestDialogueForPrincess(BoonPrincess princess)
        {
            for (int i = 0; i < princessDialogues.Count; i++)
            {
                if (princessDialogues[i].princess != princess)
                {
                    continue;
                }

                int routeCount = BoonManager.Instance != null
                    ? BoonManager.Instance.GetPrincessTotalRouteCount(princess)
                    : 0;

                Func<string, bool> hasSeen = id =>
                    SaveManager.Instance != null &&
                    SaveManager.Instance.ActiveProfile != null &&
                    SaveManager.Instance.ActiveProfile.HasSeenDialogue(id);

                return DialogueSequenceSelector.SelectBestSequence(princessDialogues[i].sequences, routeCount, hasSeen);
            }

            return null;
        }

        private void ClearActiveOrbs()
        {
            foreach (var orb in activeOrbs)
            {
                if (orb != null)
                {
                    Destroy(orb.gameObject);
                }
            }
            activeOrbs.Clear();
        }

        private static List<BoonPrincess> PickRandomPrincesses(int count)
        {
            BoonPrincess[] all = (BoonPrincess[])Enum.GetValues(typeof(BoonPrincess));
            List<BoonPrincess> pool = new List<BoonPrincess>(all);
            List<BoonPrincess> result = new List<BoonPrincess>(count);

            for (int i = 0; i < count && pool.Count > 0; i++)
            {
                int idx = UnityEngine.Random.Range(0, pool.Count);
                result.Add(pool[idx]);
                pool.RemoveAt(idx);
            }

            return result;
        }
    }
}
