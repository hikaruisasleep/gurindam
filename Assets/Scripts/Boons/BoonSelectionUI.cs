using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Gurindam.Boons
{
    /// <summary>
    /// Displays 2 randomly-selected boons for a chosen Puteri, weighted by rarity.
    /// </summary>
    public class BoonSelectionUI : MonoBehaviour
    {
        [Serializable]
        private struct BoonCardRefs
        {
            public Button button;
            public Image iconImage;
            public TMP_Text nameText;
            public TMP_Text rarityText;
            public TMP_Text descriptionText;
        }

        [Header("Root")]
        [SerializeField] private GameObject root;
        [SerializeField] private TMP_Text headerText;

        [Header("Cards (2)")]
        [SerializeField] private BoonCardRefs[] cards = new BoonCardRefs[2];

        [Header("Boon Pool")]
        [SerializeField] private List<BoonDefinition> allBoons = new List<BoonDefinition>();

        private Action onSelectionComplete;
        private bool holdsTimePause;

        private void Awake()
        {
            if (root != null)
            {
                root.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (holdsTimePause)
            {
                holdsTimePause = false;
                GameplayTimeController.ReleasePause(this);
            }
        }

        public void OpenForPrincess(BoonPrincess princess, Action onComplete = null)
        {
            onSelectionComplete = onComplete;

            int routeTier = BoonManager.Instance != null ? BoonManager.Instance.GetPrincessRouteTier(princess) : 0;

            List<BoonDefinition> allPrincessBoons = new List<BoonDefinition>();
            List<BoonDefinition> unlockedPool = new List<BoonDefinition>();
            foreach (var b in allBoons)
            {
                if (b != null && b.Princess == princess)
                {
                    allPrincessBoons.Add(b);
                    if (b.RequiredRouteTier <= routeTier)
                    {
                        unlockedPool.Add(b);
                    }
                }
            }

            List<BoonDefinition> pool = unlockedPool.Count > 0 ? unlockedPool : allPrincessBoons;

            if (pool.Count == 0)
            {
                Debug.LogWarning($"[BoonSelectionUI] No boons found in pool for {princess}.");
                Close();
                return;
            }

            if (headerText != null)
            {
                headerText.text = routeTier > 0 ? $"{princess} (Tier {routeTier})" : princess.ToString();
            }

            // Pick up to 2 distinct boons from this princess's pool
            List<BoonDefinition> choices = PickRandomBoons(pool, 2);
            Button firstActiveButton = null;

            for (int i = 0; i < cards.Length; i++)
            {
                if (i >= choices.Count)
                {
                    if (cards[i].button != null) cards[i].button.gameObject.SetActive(false);
                    continue;
                }

                BoonDefinition boon = choices[i];
                BoonRarity rarity = RollRarity(routeTier);

                if (cards[i].button != null)
                {
                    cards[i].button.gameObject.SetActive(true);
                    cards[i].button.interactable = true;
                    cards[i].button.onClick.RemoveAllListeners();
                    cards[i].button.onClick.AddListener(() => SelectBoon(boon, rarity));
                    if (firstActiveButton == null)
                    {
                        firstActiveButton = cards[i].button;
                    }
                }

                if (cards[i].iconImage != null)
                {
                    cards[i].iconImage.sprite = boon.Icon;
                    cards[i].iconImage.enabled = boon.Icon != null;
                }

                if (cards[i].nameText != null) cards[i].nameText.text = boon.DisplayName;
                if (cards[i].rarityText != null) cards[i].rarityText.text = rarity.ToString().ToUpperInvariant();
                if (cards[i].descriptionText != null) cards[i].descriptionText.text = boon.Description;
            }

            EnsureEventSystemExists();
            GameplayTimeController.AcquirePause(this, 0f);
            holdsTimePause = true;
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;

            if (root != null)
            {
                root.SetActive(true);
            }

            if (firstActiveButton != null && EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(firstActiveButton.gameObject);
            }
        }

        private static void EnsureEventSystemExists()
        {
            if (EventSystem.current != null)
            {
                return;
            }

            EventSystem existing = FindFirstObjectByType<EventSystem>(FindObjectsInactive.Exclude);
            if (existing != null)
            {
                return;
            }

            GameObject esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();
        }

        private void SelectBoon(BoonDefinition boon, BoonRarity rarity)
        {
            BoonManager.Instance?.GrantBoon(boon, rarity);
            Close();
        }

        public void Close()
        {
            if (root != null)
            {
                root.SetActive(false);
            }

            if (holdsTimePause)
            {
                holdsTimePause = false;
                GameplayTimeController.ReleasePause(this);
            }
            else
            {
                GameplayTimeController.EnsureUnpausedIfIdle();
            }

            onSelectionComplete?.Invoke();
            onSelectionComplete = null;
        }

        private static List<BoonDefinition> PickRandomBoons(List<BoonDefinition> pool, int count)
        {
            List<BoonDefinition> copy = new List<BoonDefinition>(pool);
            List<BoonDefinition> result = new List<BoonDefinition>(count);

            for (int i = 0; i < count && copy.Count > 0; i++)
            {
                int idx = UnityEngine.Random.Range(0, copy.Count);
                result.Add(copy[idx]);
                copy.RemoveAt(idx);
            }

            return result;
        }

        private static BoonRarity RollRarity(int routeTier = 0)
        {
            int tier = Mathf.Max(0, routeTier);
            float heroicThreshold = 0.03f + 0.03f * tier;
            float epicThreshold = 0.15f + 0.05f * tier;
            float rareThreshold = 0.40f + 0.08f * tier;

            float roll = UnityEngine.Random.value;
            if (roll < heroicThreshold) return BoonRarity.Heroic;
            if (roll < epicThreshold) return BoonRarity.Epic;
            if (roll < rareThreshold) return BoonRarity.Rare;
            return BoonRarity.Common;
        }
    }
}
