using System;
using UnityEngine;

namespace Gurindam.Dialogue
{
    /// <summary>
    /// A single line of dialogue within a <see cref="DialogueSequence"/>.
    /// </summary>
    [Serializable]
    public class DialogueLine
    {
        [SerializeField] private DialogueSpeaker speaker;
        [SerializeField] private Sprite portraitOverride;

        [TextArea(3, 6)]
        [SerializeField] private string text;

        public DialogueSpeaker Speaker => speaker;
        public Sprite PortraitOverride => portraitOverride;
        public string Text => text;

        /// <summary>
        /// Returns the portrait override if set, otherwise falls back to the speaker's default portrait.
        /// </summary>
        public Sprite ResolvePortrait()
        {
            if (portraitOverride != null)
            {
                return portraitOverride;
            }

            return speaker != null ? speaker.DefaultPortrait : null;
        }
    }
}
