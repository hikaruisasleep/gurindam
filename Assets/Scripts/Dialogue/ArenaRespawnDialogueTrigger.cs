using System.Collections.Generic;
using Gurindam.SaveSystem;
using UnityEngine;

namespace Gurindam.Dialogue
{
    /// <summary>
    /// Plays a respawn dialogue sequence when entering the Arena after a player death.
    /// </summary>
    public class ArenaRespawnDialogueTrigger : MonoBehaviour
    {
        [Header("Respawn Sequences")]
        [SerializeField] private List<DialogueSequence> respawnSequences = new List<DialogueSequence>();

        private void Start()
        {
            TryTriggerRespawnDialogue();
        }

        /// <summary>
        /// Consumes the pending respawn dialogue flag and starts the best matching sequence if set.
        /// </summary>
        public bool TryTriggerRespawnDialogue()
        {
            if (!RunStateManager.ConsumePendingArenaRespawnDialogue())
            {
                return false;
            }

            if (respawnSequences == null || respawnSequences.Count == 0)
            {
                return false;
            }

            SaveProfileData profile = SaveManager.Instance != null ? SaveManager.Instance.ActiveProfile : null;
            int deathCount = profile != null ? profile.totalDeaths : 0;

            DialogueSequence selected = DialogueSequenceSelector.SelectBestSequence(
                respawnSequences,
                deathCount,
                sequenceId => profile != null && profile.HasSeenDialogue(sequenceId));

            if (selected == null)
            {
                return false;
            }

            if (DialogueManager.Instance == null)
            {
                Debug.LogWarning("[ArenaRespawnDialogueTrigger] DialogueManager.Instance is null; cannot start respawn dialogue.", this);
                return false;
            }

            DialogueManager.Instance.StartDialogue(selected);
            return true;
        }
    }
}
