using Gurindam.Dialogue;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Gurindam.EditorTools
{
    /// <summary>
    /// Configures Sprite import settings on dialogue portrait PNGs, assigns them to all
    /// Speaker_*.asset files, and verifies DialogueCanvas.prefab portraitImage settings.
    /// </summary>
    public static class DialoguePortraitUtility
    {
        public const string PortraitsFolder = "Assets/Art/UI/Portraits";
        public const string SpeakersFolder = "Assets/ScriptableObjects/Dialogue/Speakers";
        public const string DialogueCanvasPrefabPath = "Assets/Prefabs/UI/DialogueCanvas.prefab";

        public static readonly string[] SpeakerKeys =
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

        [MenuItem("Gurindam/Dialogue/Configure & Wire Speaker Portraits")]
        public static void ConfigureAndWireAll()
        {
            AssetDatabase.Refresh();

            int configuredTextures = 0;
            int wiredSpeakers = 0;

            for (int i = 0; i < SpeakerKeys.Length; i++)
            {
                string key = SpeakerKeys[i];
                string portraitPath = $"{PortraitsFolder}/Portrait_{key}.png";
                string speakerPath = $"{SpeakersFolder}/Speaker_{key}.asset";

                if (ConfigurePortraitImporter(portraitPath))
                {
                    configuredTextures++;
                }

                if (WireSpeakerPortrait(speakerPath, portraitPath))
                {
                    wiredSpeakers++;
                }
            }

            bool prefabValid = ConfigureDialogueCanvasPrefab();

            AssetDatabase.SaveAssets();
            Debug.Log(
                $"[DialoguePortraitUtility] Configured {configuredTextures}/{SpeakerKeys.Length} portrait textures, " +
                $"wired {wiredSpeakers}/{SpeakerKeys.Length} speaker assets, DialogueCanvas prefab valid={prefabValid}.");
        }

        private static bool ConfigurePortraitImporter(string portraitPath)
        {
            TextureImporter importer = AssetImporter.GetAtPath(portraitPath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError($"[DialoguePortraitUtility] Missing portrait texture at '{portraitPath}'.");
                return false;
            }

            bool needsReimport =
                importer.textureType != TextureImporterType.Sprite ||
                importer.spriteImportMode != SpriteImportMode.Single ||
                !Mathf.Approximately(importer.spritePixelsPerUnit, 100f) ||
                !importer.sRGBTexture ||
                importer.alphaSource != TextureImporterAlphaSource.FromInput ||
                !importer.alphaIsTransparency ||
                importer.mipmapEnabled ||
                importer.filterMode != FilterMode.Bilinear ||
                importer.wrapMode != TextureWrapMode.Clamp ||
                importer.npotScale != TextureImporterNPOTScale.None ||
                importer.maxTextureSize != 1024 ||
                importer.textureCompression != TextureImporterCompression.CompressedHQ ||
                importer.isReadable;

            if (needsReimport)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100f;
                importer.sRGBTexture = true;
                importer.alphaSource = TextureImporterAlphaSource.FromInput;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.maxTextureSize = 1024;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.isReadable = false;
                importer.SaveAndReimport();
            }
            else if (AssetDatabase.LoadAssetAtPath<Sprite>(portraitPath) == null)
            {
                importer.SaveAndReimport();
            }

            return true;
        }

        private static bool WireSpeakerPortrait(string speakerPath, string portraitPath)
        {
            DialogueSpeaker speaker = AssetDatabase.LoadAssetAtPath<DialogueSpeaker>(speakerPath);
            if (speaker == null)
            {
                Debug.LogError($"[DialoguePortraitUtility] Missing DialogueSpeaker asset at '{speakerPath}'.");
                return false;
            }

            Sprite portraitSprite = AssetDatabase.LoadAssetAtPath<Sprite>(portraitPath);
            if (portraitSprite == null)
            {
                Debug.LogError($"[DialoguePortraitUtility] Failed to load Sprite from '{portraitPath}'.");
                return false;
            }

            Undo.RecordObject(speaker, "Assign Speaker Default Portrait");
            SerializedObject so = new SerializedObject(speaker);
            SerializedProperty defaultPortraitProp = so.FindProperty("defaultPortrait");
            if (defaultPortraitProp == null)
            {
                Debug.LogError($"[DialoguePortraitUtility] Serialized property 'defaultPortrait' not found on '{speakerPath}'.");
                return false;
            }

            defaultPortraitProp.objectReferenceValue = portraitSprite;
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(speaker);
            return true;
        }

        private static bool ConfigureDialogueCanvasPrefab()
        {
            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(DialogueCanvasPrefabPath);
            if (prefabRoot == null)
            {
                Debug.LogError($"[DialoguePortraitUtility] Missing prefab at '{DialogueCanvasPrefabPath}'.");
                return false;
            }

            try
            {
                DialogueUI dialogueUi = prefabRoot.GetComponentInChildren<DialogueUI>(true);
                if (dialogueUi == null)
                {
                    Debug.LogError($"[DialoguePortraitUtility] DialogueUI component not found in '{DialogueCanvasPrefabPath}'.");
                    return false;
                }

                SerializedObject uiSo = new SerializedObject(dialogueUi);
                SerializedProperty portraitProp = uiSo.FindProperty("portraitImage");
                Image portraitImage = portraitProp != null ? portraitProp.objectReferenceValue as Image : null;
                if (portraitImage == null)
                {
                    Debug.LogError($"[DialoguePortraitUtility] portraitImage reference is null in '{DialogueCanvasPrefabPath}'.");
                    return false;
                }

                Undo.RecordObject(portraitImage, "Configure DialogueCanvas Portrait Image");
                portraitImage.preserveAspect = true;
                portraitImage.raycastTarget = false;
                portraitImage.color = Color.white;
                portraitImage.type = Image.Type.Simple;
                EditorUtility.SetDirty(portraitImage);

                PrefabUtility.SaveAsPrefabAsset(prefabRoot, DialogueCanvasPrefabPath);
                return true;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabRoot);
            }
        }
    }
}
