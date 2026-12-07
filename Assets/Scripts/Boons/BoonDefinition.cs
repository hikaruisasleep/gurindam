using Gurindam.Dialogue;
using UnityEngine;

namespace Gurindam.Boons
{
    /// <summary>
    /// ScriptableObject defining a Puteri Tujuh boon, its UI presentation, and scaling values.
    /// </summary>
    [CreateAssetMenu(fileName = "NewBoonDefinition", menuName = "Gurindam/Boons/Boon Definition")]
    public class BoonDefinition : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private BoonPrincess princess;
        [SerializeField] private BoonId boonId;
        [SerializeField] private string displayName;
        [SerializeField] private string title;
        [TextArea(2, 5)]
        [SerializeField] private string description;

        [Header("Presentation")]
        [SerializeField] private DialogueSpeaker speaker;
        [SerializeField] private Sprite icon;

        [Header("Scaling")]
        [SerializeField] private float baseValue = 1f;
        [SerializeField] private float perStackValue = 0.5f;

        [Header("Route Progression")]
        [SerializeField] private int requiredRouteTier = 0;

        public BoonPrincess Princess => princess;
        public BoonId BoonId => boonId;
        public string DisplayName => displayName;
        public string Title => title;
        public string Description => description;
        public DialogueSpeaker Speaker => speaker;
        public Sprite Icon => icon;
        public float BaseValue => baseValue;
        public float PerStackValue => perStackValue;
        public int RequiredRouteTier => requiredRouteTier;

        public float GetValueForStacks(int stacks)
        {
            if (stacks <= 0)
            {
                return 0f;
            }

            return baseValue + perStackValue * (stacks - 1);
        }

        public float GetScaledValue(int stacks, BoonRarity rarity)
        {
            return GetValueForStacks(stacks) * BoonStatModifiers.GetRarityMultiplier(rarity);
        }
    }
}
