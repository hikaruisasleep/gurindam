using System.Collections.Generic;
using System.Reflection;
using Gurindam.Dialogue;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Gurindam.Tests.EditMode
{
    public class DialoguePortraitAssetTests
    {
        private const string PortraitsFolder = "Assets/Art/UI/Portraits";
        private const string SpeakersFolder = "Assets/ScriptableObjects/Dialogue/Speakers";
        private const string SequencesFolder = "Assets/ScriptableObjects/Dialogue/Sequences";
        private const string DialogueCanvasPrefabPath = "Assets/Prefabs/UI/DialogueCanvas.prefab";

        private static readonly string[] ExpectedSpeakerKeys =
        {
            "MayangSari",
            "MelurSari",
            "KenangaWangi",
            "BungaPurnama",
            "CempakaIndah",
            "TanjungEmbun",
            "KemuningEmas",
            "Cindaku",
            "Placeholder"
        };

        private readonly List<Object> createdObjects = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null)
                {
                    Object.DestroyImmediate(createdObjects[i]);
                }
            }

            createdObjects.Clear();
        }

        [Test]
        public void AllSpeakerAssets_HaveDefaultPortrait_WithValidSpriteImportSettings()
        {
            for (int i = 0; i < ExpectedSpeakerKeys.Length; i++)
            {
                string key = ExpectedSpeakerKeys[i];
                string speakerPath = $"{SpeakersFolder}/Speaker_{key}.asset";
                string expectedPortraitPath = $"{PortraitsFolder}/Portrait_{key}.png";

                DialogueSpeaker speaker = AssetDatabase.LoadAssetAtPath<DialogueSpeaker>(speakerPath);
                Assert.IsNotNull(speaker, $"Expected DialogueSpeaker asset at '{speakerPath}'.");
                Assert.IsNotNull(speaker.DefaultPortrait, $"Speaker '{speakerPath}' has null DefaultPortrait.");

                string actualPortraitPath = AssetDatabase.GetAssetPath(speaker.DefaultPortrait);
                Assert.AreEqual(expectedPortraitPath, actualPortraitPath,
                    $"Speaker '{speakerPath}' should reference '{expectedPortraitPath}'.");

                TextureImporter importer = AssetImporter.GetAtPath(actualPortraitPath) as TextureImporter;
                Assert.IsNotNull(importer, $"Expected TextureImporter at '{actualPortraitPath}'.");
                Assert.AreEqual(TextureImporterType.Sprite, importer.textureType,
                    $"Portrait '{actualPortraitPath}' must use Sprite import mode.");
                Assert.IsFalse(importer.mipmapEnabled,
                    $"Portrait '{actualPortraitPath}' must disable mipmaps.");
                Assert.IsTrue(importer.alphaIsTransparency,
                    $"Portrait '{actualPortraitPath}' must enable alphaIsTransparency.");
            }
        }

        [Test]
        public void DialogueCanvasPrefab_PortraitImage_IsWiredWithPreserveAspectAndSafeDefaults()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(DialogueCanvasPrefabPath);
            Assert.IsNotNull(prefab, $"Expected DialogueCanvas prefab at '{DialogueCanvasPrefabPath}'.");

            DialogueUI dialogueUi = prefab.GetComponentInChildren<DialogueUI>(true);
            Assert.IsNotNull(dialogueUi, $"Expected DialogueUI component inside '{DialogueCanvasPrefabPath}'.");

            SerializedObject uiSo = new SerializedObject(dialogueUi);
            SerializedProperty portraitProp = uiSo.FindProperty("portraitImage");
            Assert.IsNotNull(portraitProp, "Serialized field 'portraitImage' not found on DialogueUI.");

            Image portraitImage = portraitProp.objectReferenceValue as Image;
            Assert.IsNotNull(portraitImage, $"portraitImage reference is null on '{DialogueCanvasPrefabPath}'.");
            Assert.IsTrue(portraitImage.preserveAspect, "DialogueCanvas portraitImage must enable preserveAspect.");
            Assert.IsFalse(portraitImage.raycastTarget, "DialogueCanvas portraitImage must disable raycastTarget.");
            Assert.AreEqual(Color.white, portraitImage.color, "DialogueCanvas portraitImage color must be Color.white.");
            Assert.AreEqual(Image.Type.Simple, portraitImage.type, "DialogueCanvas portraitImage type must be Image.Type.Simple.");
        }

        [Test]
        public void AllDialogueSequences_ResolveNonNullPortraitForEveryLine()
        {
            string[] sequenceGuids = AssetDatabase.FindAssets("t:DialogueSequence", new[] { SequencesFolder });
            Assert.Greater(sequenceGuids.Length, 0, $"Expected DialogueSequence assets under '{SequencesFolder}'.");

            for (int i = 0; i < sequenceGuids.Length; i++)
            {
                string seqPath = AssetDatabase.GUIDToAssetPath(sequenceGuids[i]);
                DialogueSequence sequence = AssetDatabase.LoadAssetAtPath<DialogueSequence>(seqPath);
                Assert.IsNotNull(sequence, $"Failed to load DialogueSequence at '{seqPath}'.");
                Assert.IsNotNull(sequence.Lines, $"Sequence '{seqPath}' has null Lines list.");

                for (int lineIdx = 0; lineIdx < sequence.Lines.Count; lineIdx++)
                {
                    DialogueLine line = sequence.Lines[lineIdx];
                    Assert.IsNotNull(line, $"Sequence '{seqPath}' has null line at index {lineIdx}.");
                    Assert.IsNotNull(line.ResolvePortrait(),
                        $"Sequence '{seqPath}' line {lineIdx} resolved a null portrait (speaker='{line.Speaker?.name ?? "null"}').");
                }
            }
        }

        [Test]
        public void DialogueUI_Awake_EnforcesPreserveAspectOnPortraitImage()
        {
            GameObject uiGo = new GameObject("DialogueUI_Test");
            createdObjects.Add(uiGo);

            GameObject rootGo = new GameObject("Root");
            rootGo.transform.SetParent(uiGo.transform);
            createdObjects.Add(rootGo);

            GameObject portraitGo = new GameObject("Portrait");
            portraitGo.transform.SetParent(rootGo.transform);
            createdObjects.Add(portraitGo);
            Image portrait = portraitGo.AddComponent<Image>();
            portrait.preserveAspect = false;

            GameObject bodyGo = new GameObject("Body");
            bodyGo.transform.SetParent(rootGo.transform);
            createdObjects.Add(bodyGo);
            TMP_Text bodyText = bodyGo.AddComponent<TextMeshProUGUI>();

            DialogueUI ui = uiGo.AddComponent<DialogueUI>();
            SerializedObject so = new SerializedObject(ui);
            so.FindProperty("root").objectReferenceValue = rootGo;
            so.FindProperty("portraitImage").objectReferenceValue = portrait;
            so.FindProperty("dialogueText").objectReferenceValue = bodyText;
            so.ApplyModifiedPropertiesWithoutUndo();

            MethodInfo awake = typeof(DialogueUI).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(awake);
            awake.Invoke(ui, null);

            Assert.IsTrue(portrait.preserveAspect);
        }
    }
}
