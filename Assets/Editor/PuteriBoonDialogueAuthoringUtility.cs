using System;
using System.Collections.Generic;
using Gurindam.Boons;
using Gurindam.Dialogue;
using UnityEditor;
using UnityEngine;

namespace Gurindam.EditorTools
{
    /// <summary>
    /// Idempotently creates and updates the 21 Lean English-only Puteri Tujuh boon DialogueSequence assets
    /// (3 per Puteri: Intro [min=0, repeat], Route1 [min=1, once], Route2 [min=3, once]).
    /// Preserves existing asset GUIDs and unique sequence IDs.
    /// </summary>
    public static class PuteriBoonDialogueAuthoringUtility
    {
        public const string SequencesFolder = "Assets/ScriptableObjects/Dialogue/Sequences";
        public const string SpeakersFolder = "Assets/ScriptableObjects/Dialogue/Speakers";

        private readonly struct SequenceSpec
        {
            public readonly BoonPrincess Princess;
            public readonly string TierSuffix;
            public readonly string DefaultSequenceId;
            public readonly int MinRouteCount;
            public readonly bool PlayOnce;
            public readonly string[] Lines;

            public SequenceSpec(
                BoonPrincess princess,
                string tierSuffix,
                string defaultSequenceId,
                int minRouteCount,
                bool playOnce,
                params string[] lines)
            {
                Princess = princess;
                TierSuffix = tierSuffix;
                DefaultSequenceId = defaultSequenceId;
                MinRouteCount = minRouteCount;
                PlayOnce = playOnce;
                Lines = lines;
            }

            public string AssetPath => $"{SequencesFolder}/Seq_{Princess}_{TierSuffix}.asset";
            public string SpeakerPath => $"{SpeakersFolder}/Speaker_{Princess}.asset";
        }

        private static readonly SequenceSpec[] LeanBoonSpecs =
        {
            // Mayang Sari — Tank / Sustain (Max Health, Heal on Kill, Damage Reduction)
            new SequenceSpec(
                BoonPrincess.MayangSari,
                "Intro",
                "boon_mayangsari_intro",
                0,
                false,
                "Stand firm, Scholar. The fog seeks to hollow out both body and memory before your work is done.",
                "I am Mayang Sari, eldest of the seven. Take my shelter, and let your resolve outlast every blow."
            ),
            new SequenceSpec(
                BoonPrincess.MayangSari,
                "Route1",
                "boon_mayangsari_route1",
                1,
                true,
                "You return to my ward with steadier footing. Endurance is not flight from danger, but the strength to hold what matters.",
                "Every enemy felled in these halls returns a spark of vitality. Keep breathing, and the verses will endure with you."
            ),
            new SequenceSpec(
                BoonPrincess.MayangSari,
                "Route2",
                "boon_mayangsari_route2",
                3,
                true,
                "Few endure this fog without losing themselves, yet you carry our lineage without faltering.",
                "Even Cindaku's fury cannot break a vessel tempered by patience. Receive my deeper blessing and stand unbroken."
            ),

            // Melur Sari — Aggro Melee / Combo (Melee Damage, Attack Speed, Combo Finisher AoE, Combo Scaling)
            new SequenceSpec(
                BoonPrincess.MelurSari,
                "Intro",
                "boon_melursari_intro",
                0,
                false,
                "Hesitation invites defeat, Scholar! Your brush should strike with the rhythm of an unbroken verse.",
                "I am Melur Sari. Take my edge, press the attack, and let every swing flow into the next."
            ),
            new SequenceSpec(
                BoonPrincess.MelurSari,
                "Route1",
                "boon_melursari_route1",
                1,
                true,
                "Good—your strokes are sharper now, and the creatures of the fog already recoil from your pace.",
                "Do not stop at the first strike. Chain your blows until the final sweep clears the ground around you."
            ),
            new SequenceSpec(
                BoonPrincess.MelurSari,
                "Route2",
                "boon_melursari_route2",
                3,
                true,
                "Now that is true conviction! Each unbroken sequence turns your brush from a scholar's tool into a warrior's banner.",
                "Carry my fiercest tempo into the deeper chambers. When Cindaku lunges, meet force with disciplined storm."
            ),

            // Kenanga Wangi — Ranged / Line-Clear (Ranged Damage, Pierce, Cooldown Refund, Charge & Projectile Speed)
            new SequenceSpec(
                BoonPrincess.KenangaWangi,
                "Intro",
                "boon_kenangawangi_intro",
                0,
                false,
                "A single written line can travel farther than any blade, Scholar, if its meaning is clear.",
                "I am Kenanga Wangi. Let my blessing carry your inscribed verses swift and true across the hall."
            ),
            new SequenceSpec(
                BoonPrincess.KenangaWangi,
                "Route1",
                "boon_kenangawangi_route1",
                1,
                true,
                "Your ink carries cleanly through the mist now. Words that hold their measure do not stop at the first obstacle.",
                "Line up your foes before you release the charge; one piercing verse can answer an entire rank."
            ),
            new SequenceSpec(
                BoonPrincess.KenangaWangi,
                "Route2",
                "boon_kenangawangi_route2",
                3,
                true,
                "The lost pages of the Gurindam were never meant to fade in silence—they were meant to resound.",
                "Accept this fuller clarity, Scholar. Cast your verses swiftly, and scatter the fog before it closes in."
            ),

            // Bunga Purnama — Ambush / Flank (Backstab Damage, Kill Damage Boost, Post-Dash Damage Boost)
            new SequenceSpec(
                BoonPrincess.BungaPurnama,
                "Intro",
                "boon_bungapurnama_intro",
                0,
                false,
                "Why trade blows face to face when every foe leaves a blind side in the dark?",
                "I am Bunga Purnama. Step past their guard, strike from the flank, and watch how swiftly they fall."
            ),
            new SequenceSpec(
                BoonPrincess.BungaPurnama,
                "Route1",
                "boon_bungapurnama_route1",
                1,
                true,
                "You are learning to read openings rather than waiting for permission. I like that in a scholar.",
                "Dash behind a committed enemy and strike before they turn—momentum rewards the one who moves unseen."
            ),
            new SequenceSpec(
                BoonPrincess.BungaPurnama,
                "Route2",
                "boon_bungapurnama_route2",
                3,
                true,
                "Under a full moon, even the sharpest shadow betrays where a predator will leap.",
                "Take my highest favor. When you outmaneuver Cindaku's charge, punish every opening with merciless clarity."
            ),

            // Cempaka Indah — Mobility / Dash (Extra Dash Charge, Dash Cooldown, Dash Trample, Move Speed)
            new SequenceSpec(
                BoonPrincess.CempakaIndah,
                "Intro",
                "boon_cempakaindah_intro",
                0,
                false,
                "Standing still in this fog is the fastest way to be forgotten, Scholar! Keep your feet light.",
                "I am Cempaka Indah. Take the speed of a passing breeze and weave right through their ranks."
            ),
            new SequenceSpec(
                BoonPrincess.CempakaIndah,
                "Route1",
                "boon_cempakaindah_route1",
                1,
                true,
                "Much better! You glide across the flagstones as though the ink itself carries your steps.",
                "Use each dash not only to escape danger, but to close distance and break their formation before they regroup."
            ),
            new SequenceSpec(
                BoonPrincess.CempakaIndah,
                "Route2",
                "boon_cempakaindah_route2",
                3,
                true,
                "Nothing in these ruins can pin down a spirit that refuses to stall.",
                "With my full swiftness at your heels, outpace the storm, slip past Cindaku's claws, and keep our stories moving forward."
            ),

            // Tanjung Embun — Control / Defense (One-Hit Shield, Shield Refresh, Melee Stun, Ranged Slow, Charge Speed)
            new SequenceSpec(
                BoonPrincess.TanjungEmbun,
                "Intro",
                "boon_tanjungembun_intro",
                0,
                false,
                "Breathe deeply, Scholar. Panic clouds judgment far faster than any enemy blade.",
                "I am Tanjung Embun. Let my calm ward turn aside harm and hold restless foes in stillness."
            ),
            new SequenceSpec(
                BoonPrincess.TanjungEmbun,
                "Route1",
                "boon_tanjungembun_route1",
                1,
                true,
                "You have begun to master the pause between strikes. Control the pace of battle, and chaos loses its hold.",
                "Slow those who rush you, stun those who press too close, and let your protective ward mend in the quiet moments."
            ),
            new SequenceSpec(
                BoonPrincess.TanjungEmbun,
                "Route2",
                "boon_tanjungembun_route2",
                3,
                true,
                "Morning dew settles without noise, yet it cools even scorched ground.",
                "Receive my deepest composure. Against Cindaku's wrath, a steady hand and an unshaken ward will see you through."
            ),

            // Kemuning Emas — Crit / Precision (Crit Chance, Crit Damage, Staggered Crit Bonus)
            new SequenceSpec(
                BoonPrincess.KemuningEmas,
                "Intro",
                "boon_kemuningemas_intro",
                0,
                false,
                "Ten careless strokes are worth less than one placed at the exact seam, Scholar.",
                "I am Kemuning Emas. Sharpen your eye, and let my craft turn true aim into decisive ruin."
            ),
            new SequenceSpec(
                BoonPrincess.KemuningEmas,
                "Route1",
                "boon_kemuningemas_route1",
                1,
                true,
                "There is discipline in your timing now. Watch for the instant a foe staggers—that is when the grain splits cleanly.",
                "Do not waste that opening. Deliver one exacting strike where their guard has fractured."
            ),
            new SequenceSpec(
                BoonPrincess.KemuningEmas,
                "Route2",
                "boon_kemuningemas_route2",
                3,
                true,
                "A fine hilt and a true verse share one law: nothing superfluous remains.",
                "Take my highest refinement, Scholar. When you break Cindaku's stance, make every decisive blow count."
            )
        };

        [MenuItem("Gurindam/Dialogue/Author Lean Puteri Boon Sequences")]
        public static void AuthorAllLeanBoonSequences()
        {
            EnsureFolderExists(SequencesFolder);

            var managedPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < LeanBoonSpecs.Length; i++)
            {
                managedPaths.Add(LeanBoonSpecs[i].AssetPath);
            }

            // Collect sequenceIds owned by non-boon sequences (e.g. Cindaku boss intro, Hub sequences) to guarantee global uniqueness.
            var usedSequenceIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string[] existingGuids = AssetDatabase.FindAssets("t:DialogueSequence", new[] { SequencesFolder });
            for (int i = 0; i < existingGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(existingGuids[i]);
                if (managedPaths.Contains(path))
                {
                    continue;
                }

                DialogueSequence otherSeq = AssetDatabase.LoadAssetAtPath<DialogueSequence>(path);
                if (otherSeq != null && !string.IsNullOrWhiteSpace(otherSeq.SequenceId))
                {
                    usedSequenceIds.Add(otherSeq.SequenceId);
                }
            }

            int createdCount = 0;
            int updatedCount = 0;

            for (int i = 0; i < LeanBoonSpecs.Length; i++)
            {
                SequenceSpec spec = LeanBoonSpecs[i];
                DialogueSpeaker speaker = AssetDatabase.LoadAssetAtPath<DialogueSpeaker>(spec.SpeakerPath);
                if (speaker == null)
                {
                    Debug.LogError($"[PuteriBoonDialogueAuthoringUtility] Missing speaker asset at '{spec.SpeakerPath}'.");
                    continue;
                }

                DialogueSequence seq = AssetDatabase.LoadAssetAtPath<DialogueSequence>(spec.AssetPath);
                bool isNew = seq == null;
                if (isNew)
                {
                    seq = ScriptableObject.CreateInstance<DialogueSequence>();
                    AssetDatabase.CreateAsset(seq, spec.AssetPath);
                    createdCount++;
                }
                else
                {
                    Undo.RecordObject(seq, $"Update {spec.AssetPath}");
                    updatedCount++;
                }

                string chosenId = ChooseUniqueSequenceId(seq.SequenceId, spec.DefaultSequenceId, usedSequenceIds);
                usedSequenceIds.Add(chosenId);

                SerializedObject so = new SerializedObject(seq);
                so.FindProperty("sequenceId").stringValue = chosenId;
                so.FindProperty("pauseGameplay").boolValue = true;
                so.FindProperty("minRouteCount").intValue = spec.MinRouteCount;
                so.FindProperty("playOnce").boolValue = spec.PlayOnce;

                SerializedProperty linesProp = so.FindProperty("lines");
                linesProp.arraySize = spec.Lines.Length;
                for (int lineIdx = 0; lineIdx < spec.Lines.Length; lineIdx++)
                {
                    SerializedProperty lineElem = linesProp.GetArrayElementAtIndex(lineIdx);
                    lineElem.FindPropertyRelative("speaker").objectReferenceValue = speaker;
                    lineElem.FindPropertyRelative("portraitOverride").objectReferenceValue = null;
                    lineElem.FindPropertyRelative("text").stringValue = spec.Lines[lineIdx];
                }

                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(seq);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[PuteriBoonDialogueAuthoringUtility] Authored Lean Puteri Boon sequences: {createdCount} created, {updatedCount} updated (21 total).");
        }

        private static string ChooseUniqueSequenceId(string existingId, string defaultId, HashSet<string> usedIds)
        {
            if (!string.IsNullOrWhiteSpace(existingId) &&
                !existingId.StartsWith("hub_", StringComparison.OrdinalIgnoreCase) &&
                !usedIds.Contains(existingId))
            {
                return existingId;
            }

            if (!usedIds.Contains(defaultId))
            {
                return defaultId;
            }

            int suffix = 2;
            while (usedIds.Contains($"{defaultId}_{suffix}"))
            {
                suffix++;
            }

            return $"{defaultId}_{suffix}";
        }

        private static void EnsureFolderExists(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath))
            {
                return;
            }

            string[] parts = folderPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }
    }
}
