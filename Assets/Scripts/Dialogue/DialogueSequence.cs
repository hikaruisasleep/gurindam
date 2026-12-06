using System.Collections.Generic;
using UnityEngine;

namespace Gurindam.Dialogue
{
    /// <summary>
    /// Ordered sequence of dialogue lines for an encounter, NPC interaction, or boon intro.
    /// </summary>
    [CreateAssetMenu(fileName = "NewDialogueSequence", menuName = "Gurindam/Dialogue/Sequence")]
    public class DialogueSequence : ScriptableObject
    {
        [Header("Sequence")]
        [SerializeField] private string sequenceId;
        [SerializeField] private bool pauseGameplay = true;
        [SerializeField] private List<DialogueLine> lines = new List<DialogueLine>();

        [Header("Route Conditions")]
        [SerializeField] private int minRouteCount = 0;
        [SerializeField] private bool playOnce = false;

        public string SequenceId => sequenceId;
        public bool PauseGameplay => pauseGameplay;
        public IReadOnlyList<DialogueLine> Lines => lines;
        public int MinRouteCount => minRouteCount;
        public bool PlayOnce => playOnce;
    }
}
