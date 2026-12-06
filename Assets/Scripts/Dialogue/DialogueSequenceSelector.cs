using System;
using System.Collections.Generic;

namespace Gurindam.Dialogue
{
    /// <summary>
    /// Selects the most appropriate <see cref="DialogueSequence"/> given route progression and seen history.
    /// </summary>
    public static class DialogueSequenceSelector
    {
        public static DialogueSequence SelectBestSequence(
            IReadOnlyList<DialogueSequence> candidates,
            int routeCount,
            Func<string, bool> hasSeenPredicate)
        {
            if (candidates == null || candidates.Count == 0)
            {
                return null;
            }

            DialogueSequence best = null;
            bool bestIsUnseen = false;
            int bestMinRoute = int.MinValue;

            for (int i = 0; i < candidates.Count; i++)
            {
                DialogueSequence seq = candidates[i];
                if (seq == null || seq.Lines == null || seq.Lines.Count == 0)
                {
                    continue;
                }

                if (seq.MinRouteCount > routeCount)
                {
                    continue;
                }

                bool hasSeen = hasSeenPredicate != null
                    && !string.IsNullOrEmpty(seq.SequenceId)
                    && hasSeenPredicate(seq.SequenceId);

                if (seq.PlayOnce && hasSeen)
                {
                    continue;
                }

                bool isUnseen = !hasSeen;
                if (best == null ||
                    (isUnseen && !bestIsUnseen) ||
                    (isUnseen == bestIsUnseen && seq.MinRouteCount > bestMinRoute))
                {
                    best = seq;
                    bestIsUnseen = isUnseen;
                    bestMinRoute = seq.MinRouteCount;
                }
            }

            return best;
        }
    }
}
