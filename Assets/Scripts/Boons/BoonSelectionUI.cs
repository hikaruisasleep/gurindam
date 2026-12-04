using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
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

        private void Awake()
        {
            if (root != null)
            {
                root.SetActive(false);
            }
        }

        public void OpenForPrincess(BoonPrincess princess, Action onComplete = null)
        {
            onSelectionComplete = onComplete;

            List<BoonDefinition> pool = new List<BoonDefinition>();
            foreach (var b in allBoons)
            {
                if (b != null && b.Princess == princess)
                {
                    pool.Add(b);
                }
            }

            if (pool.Count == 0)
            {
                Debug.LogWarning($"[BoonSelectionUI] No boons found in pool for {princess}.");
                Close();
                return;
            }

            if (headerText != null)
            {
                headerText.text = princess.ToString();
            }

            // Pick up to 2 distinct boons from this princess's pool
            List<BoonDefinition> choices = PickRandomBoons(pool, 2);

            for (int i = 0; i < cards.Length; i++)
            {
                if (i >= choices.Count)
                {
                    if (cards[i].button != null) cards[i].button.gameObject.SetActive(false);
                    continue;
                }

                BoonDefinition boon = choices[i];
                BoonRarity rarity = RollRarity();

                if (cards[i].button != null)
                {
                    cards[i].button.gameObject.SetActive(true);
                    cards[i].button.onClick.RemoveAllListeners();
                    cards[i].button.onClick.AddListener(() => SelectBoon(boon));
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

            Time.timeScale = 0f;
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;

            if (root != null)
            {
                root.SetActive(true);
            }
        }

        private void SelectBoon(BoonDefinition boon)
        {
            BoonManager.Instance?.GrantBoon(boon);
            Close();
        }

        public void Close()
        {
            if (root != null)
            {
                root.SetActive(false);
            }

            Time.timeScale = 1f;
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

        private static BoonRarity RollRarity()
        {
            float roll = UnityEngine.Random.value;
            if (roll < 0.03f) return BoonRarity.Heroic;
            if (roll < 0.15f) return BoonRarity.Epic;
            if (roll < 0.40f) return BoonRarity.Rare;
            return BoonRarity.Common;
        }
    }
}
