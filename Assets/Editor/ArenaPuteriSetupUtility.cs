using System;
using System.Collections.Generic;
using Gurindam.Boons;
using Gurindam.Dialogue;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Gurindam.EditorTools
{
    /// <summary>
    /// Idempotently creates the 7 English hub DialogueSequence assets, the 7 Puteri NPC prefabs,
    /// InteractionPromptCanvas.prefab, and wires them with DialogueCanvas into Arena.unity.
    /// </summary>
    public static class ArenaPuteriSetupUtility
    {
        private const string ArenaScenePath = "Assets/Scenes/Arena.unity";
        private const string DialogueCanvasPrefabPath = "Assets/Prefabs/UI/DialogueCanvas.prefab";
        private const string InteractionPromptCanvasPrefabPath = "Assets/Prefabs/UI/InteractionPromptCanvas.prefab";
        private const string HubSequenceFolder = "Assets/ScriptableObjects/Dialogue/Sequences/Hub";
        private const string NpcPrefabFolder = "Assets/Prefabs/NPCs";
        private const string SpeakersFolder = "Assets/ScriptableObjects/Dialogue/Speakers";
        private const string NpcArtRoot = "Assets/Art/Characters/NPC_7 PUTRI";

        private const float TargetNpcHeight = 1.75f;
        private const float MinAcceptableHeight = 1.2f;
        private const float MaxAcceptableHeight = 2.3f;
        private const float BodyColliderRadius = 0.45f;
        private const float BodyColliderHeight = 1.8f;
        private const float InteractionTriggerRadius = 2.5f;
        private const float MinTeleporterClearance = 4.5f;

        private struct PuteriHubSpec
        {
            public BoonPrincess Princess;
            public string Key;
            public string SequenceId;
            public string BlendAssetPath;
            public string[] Lines;

            public PuteriHubSpec(BoonPrincess princess, string key, string sequenceId, string blendAssetPath, params string[] lines)
            {
                Princess = princess;
                Key = key;
                SequenceId = sequenceId;
                BlendAssetPath = blendAssetPath;
                Lines = lines;
            }
        }

        private static readonly PuteriHubSpec[] PuteriSpecs =
        {
            new PuteriHubSpec(
                BoonPrincess.MayangSari,
                "MayangSari",
                "hub_mayangsari_intro",
                NpcArtRoot + "/PUTRI 1_MAYANG SARI/PUTRI 1_MAYANG SARI.blend",
                "Rest a moment beneath this sanctuary's roof, Scholar. Every march into the mist asks much of your spirit.",
                "My blessing endures beside you. Seek my mark in the halls ahead when you need strength to withstand the storm."
            ),
            new PuteriHubSpec(
                BoonPrincess.MelurSari,
                "MelurSari",
                "hub_melursari_intro",
                NpcArtRoot + "/PUTRI 2_MELUR SARI/PUTRI 2_MELUR SARI.blend",
                "Keep your brush poised and your footing steady, Scholar. Hesitation dulls even the sharpest stroke.",
                "When you step into the chambers beyond the gate, call on my power and strike without breaking your rhythm."
            ),
            new PuteriHubSpec(
                BoonPrincess.KenangaWangi,
                "KenangaWangi",
                "hub_kenangawangi_intro",
                NpcArtRoot + "/PUTRI 3_KENANGA WANGI/PUTRI 3_KENANGA WANGI.blend",
                "A well-aimed verse travels farther than any blade, Scholar. Read the whole chamber before you release a charge.",
                "Find my favor in the dungeons ahead, and your inscribed strokes will carry cleanly through every rank."
            ),
            new PuteriHubSpec(
                BoonPrincess.BungaPurnama,
                "BungaPurnama",
                "hub_bungapurnama_intro",
                NpcArtRoot + "/PUTRI 4_BUNGA PURNAMA/PUTRI 4_BUNGA PURNAMA.blend",
                "Do not meet every foe head-on when their flank stands open. The full moon rewards those who step past the guard.",
                "Claim my blessing in the halls ahead, and every strike from behind or after a dash will bite far deeper."
            ),
            new PuteriHubSpec(
                BoonPrincess.CempakaIndah,
                "CempakaIndah",
                "hub_cempakaindah_intro",
                NpcArtRoot + "/PUTRI 5_CEMPAKA INDAH/PUTRI 5_CEMPAKA INDAH.blend",
                "Stillness invites the fog to close around you, Scholar. Move like wind across the courtyard and no snare will hold you.",
                "Choose my grace on your next descent, and your steps and dashes will outpace everything stalking the ruins."
            ),
            new PuteriHubSpec(
                BoonPrincess.TanjungEmbun,
                "TanjungEmbun",
                "hub_tanjungembun_intro",
                NpcArtRoot + "/PUTRI 6_TANJUNG EMBUN/PUTRI 6_TANJUNG EMBUN.blend",
                "Calm defeats haste before a single blow lands. Slow your enemies, ward the first strike, and the field belongs to you.",
                "Seek my gift in the dungeons beyond, and cool resolve will turn aside even Cindaku's fury."
            ),
            new PuteriHubSpec(
                BoonPrincess.KemuningEmas,
                "KemuningEmas",
                "hub_kemuningemas_intro",
                NpcArtRoot + "/PUTRI 7_KEMUNING EMAS/PUTRI 7_KEMUNING EMAS.blend",
                "Precision is worth more than reckless force, Scholar. Wait for the staggered breath, then strike where the armor yields.",
                "Take my golden edge in the rooms ahead, and each true opening will decide the battle."
            )
        };

        [MenuItem("Gurindam/Arena/Setup Puteri NPCs & Hub Dialogue")]
        public static void SetupArenaPuteriAndHubDialogue()
        {
            Dictionary<BoonPrincess, DialogueSequence> hubSequences = AuthorHubDialogueSequences();
            Dictionary<BoonPrincess, GameObject> npcPrefabs = CreateOrUpdateNpcPrefabs(hubSequences);
            GameObject promptCanvasPrefab = CreateOrUpdateInteractionPromptCanvasPrefab();
            WireArenaScene(npcPrefabs, promptCanvasPrefab);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ArenaPuteriSetupUtility] Created 7 Hub DialogueSequence assets, 7 Puteri NPC prefabs, InteractionPromptCanvas.prefab, and wired Arena.unity.");
        }

        private static Dictionary<BoonPrincess, DialogueSequence> AuthorHubDialogueSequences()
        {
            EnsureFolderExists(HubSequenceFolder);
            var result = new Dictionary<BoonPrincess, DialogueSequence>(PuteriSpecs.Length);

            for (int i = 0; i < PuteriSpecs.Length; i++)
            {
                PuteriHubSpec spec = PuteriSpecs[i];
                string seqPath = $"{HubSequenceFolder}/Seq_{spec.Key}_Hub_Intro.asset";
                string speakerPath = $"{SpeakersFolder}/Speaker_{spec.Key}.asset";

                DialogueSpeaker speaker = AssetDatabase.LoadAssetAtPath<DialogueSpeaker>(speakerPath);
                if (speaker == null)
                {
                    Debug.LogWarning($"[ArenaPuteriSetupUtility] Missing speaker asset at '{speakerPath}'.");
                }

                DialogueSequence seq = AssetDatabase.LoadAssetAtPath<DialogueSequence>(seqPath);
                bool isNew = seq == null;
                if (isNew)
                {
                    seq = ScriptableObject.CreateInstance<DialogueSequence>();
                    AssetDatabase.CreateAsset(seq, seqPath);
                }
                else
                {
                    Undo.RecordObject(seq, $"Update {seq.name}");
                }

                SerializedObject so = new SerializedObject(seq);
                so.FindProperty("sequenceId").stringValue = spec.SequenceId;
                so.FindProperty("pauseGameplay").boolValue = true;
                so.FindProperty("minRouteCount").intValue = 0;
                so.FindProperty("playOnce").boolValue = false;

                SerializedProperty linesProp = so.FindProperty("lines");
                linesProp.arraySize = spec.Lines.Length;
                for (int lineIdx = 0; lineIdx < spec.Lines.Length; lineIdx++)
                {
                    SerializedProperty elem = linesProp.GetArrayElementAtIndex(lineIdx);
                    elem.FindPropertyRelative("speaker").objectReferenceValue = speaker;
                    elem.FindPropertyRelative("portraitOverride").objectReferenceValue = null;
                    elem.FindPropertyRelative("text").stringValue = spec.Lines[lineIdx];
                }

                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(seq);
                result[spec.Princess] = seq;
            }

            return result;
        }

        private static Dictionary<BoonPrincess, GameObject> CreateOrUpdateNpcPrefabs(
            Dictionary<BoonPrincess, DialogueSequence> hubSequences)
        {
            EnsureFolderExists(NpcPrefabFolder);
            var prefabs = new Dictionary<BoonPrincess, GameObject>(PuteriSpecs.Length);

            int ignoreRaycastLayer = LayerMask.NameToLayer("Ignore Raycast");
            if (ignoreRaycastLayer < 0)
            {
                ignoreRaycastLayer = 2;
            }

            BoonPrincess[] enumOrder = (BoonPrincess[])Enum.GetValues(typeof(BoonPrincess));

            for (int i = 0; i < PuteriSpecs.Length; i++)
            {
                PuteriHubSpec spec = PuteriSpecs[i];
                string prefabPath = $"{NpcPrefabFolder}/NPC_Puteri_{spec.Key}.prefab";
                string speakerPath = $"{SpeakersFolder}/Speaker_{spec.Key}.asset";

                DialogueSpeaker speaker = AssetDatabase.LoadAssetAtPath<DialogueSpeaker>(speakerPath);
                GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(spec.BlendAssetPath);
                hubSequences.TryGetValue(spec.Princess, out DialogueSequence hubSeq);

                if (modelAsset == null)
                {
                    Debug.LogWarning($"[ArenaPuteriSetupUtility] Missing .blend model asset at '{spec.BlendAssetPath}'.");
                }

                GameObject root = new GameObject($"NPC_Puteri_{spec.Key}");
                try
                {
                    root.layer = 0; // Default layer (never Enemy)

                    Rigidbody rb = root.AddComponent<Rigidbody>();
                    rb.isKinematic = true;
                    rb.useGravity = false;

                    CapsuleCollider bodyCollider = root.AddComponent<CapsuleCollider>();
                    bodyCollider.isTrigger = false;
                    bodyCollider.radius = BodyColliderRadius;
                    bodyCollider.height = BodyColliderHeight;
                    bodyCollider.center = new Vector3(0f, BodyColliderHeight * 0.5f, 0f);

                    GameObject visualRoot = new GameObject("VisualRoot");
                    visualRoot.transform.SetParent(root.transform, false);
                    visualRoot.transform.localPosition = Vector3.zero;
                    visualRoot.transform.localRotation = Quaternion.identity;
                    visualRoot.transform.localScale = Vector3.one;

                    if (modelAsset != null)
                    {
                        GameObject modelInstance = PrefabUtility.InstantiatePrefab(modelAsset, visualRoot.transform) as GameObject;
                        if (modelInstance != null)
                        {
                            modelInstance.transform.localPosition = Vector3.zero;
                            modelInstance.transform.localRotation = Quaternion.identity;
                            modelInstance.transform.localScale = Vector3.one;
                            NormalizeModelScaleAndGroundOffset(visualRoot.transform, modelInstance);
                        }
                    }

                    GameObject triggerGo = new GameObject("InteractionTrigger");
                    triggerGo.layer = ignoreRaycastLayer;
                    triggerGo.transform.SetParent(root.transform, false);
                    triggerGo.transform.localPosition = Vector3.zero;

                    SphereCollider triggerCollider = triggerGo.AddComponent<SphereCollider>();
                    triggerCollider.isTrigger = true;
                    triggerCollider.radius = InteractionTriggerRadius;
                    triggerCollider.center = new Vector3(0f, 1.0f, 0f);

                    PuteriNpcInteractable interactable = root.AddComponent<PuteriNpcInteractable>();
                    SerializedObject so = new SerializedObject(interactable);
                    so.FindProperty("princess").enumValueIndex = Array.IndexOf(enumOrder, spec.Princess);
                    so.FindProperty("speaker").objectReferenceValue = speaker;

                    SerializedProperty seqsProp = so.FindProperty("hubSequences");
                    seqsProp.ClearArray();
                    if (hubSeq != null)
                    {
                        seqsProp.InsertArrayElementAtIndex(0);
                        seqsProp.GetArrayElementAtIndex(0).objectReferenceValue = hubSeq;
                    }

                    so.FindProperty("fallbackSequence").objectReferenceValue = hubSeq;
                    so.FindProperty("interactionTrigger").objectReferenceValue = triggerCollider;
                    so.FindProperty("visualRoot").objectReferenceValue = visualRoot.transform;
                    so.FindProperty("facePlayerOnInteract").boolValue = true;
                    so.FindProperty("turnSpeed").floatValue = 8f;
                    so.FindProperty("focusIndicator").objectReferenceValue = null;
                    so.ApplyModifiedPropertiesWithoutUndo();

                    GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                    if (savedPrefab != null)
                    {
                        EditorUtility.SetDirty(savedPrefab);
                        prefabs[spec.Princess] = savedPrefab;
                    }
                    else
                    {
                        Debug.LogError($"[ArenaPuteriSetupUtility] Failed to save prefab at '{prefabPath}'.");
                    }
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(root);
                }
            }

            return prefabs;
        }

        private static GameObject CreateOrUpdateInteractionPromptCanvasPrefab()
        {
            EnsureFolderExists("Assets/Prefabs/UI");

            GameObject canvasGo = new GameObject("InteractionPromptCanvas", typeof(RectTransform));
            try
            {
                Canvas canvas = canvasGo.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 15;

                CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 0.5f;

                canvasGo.AddComponent<GraphicRaycaster>();

                GameObject promptRoot = new GameObject("PromptRoot", typeof(RectTransform));
                promptRoot.transform.SetParent(canvasGo.transform, false);
                RectTransform rootRect = promptRoot.GetComponent<RectTransform>();
                rootRect.anchorMin = new Vector2(0.5f, 0f);
                rootRect.anchorMax = new Vector2(0.5f, 0f);
                rootRect.pivot = new Vector2(0.5f, 0f);
                rootRect.anchoredPosition = new Vector2(0f, 140f);
                rootRect.sizeDelta = new Vector2(460f, 64f);

                CanvasGroup canvasGroup = promptRoot.AddComponent<CanvasGroup>();
                canvasGroup.alpha = 0f;
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;

                Image bg = promptRoot.AddComponent<Image>();
                bg.color = new Color(0.11f, 0.09f, 0.07f, 0.90f);
                bg.raycastTarget = false;

                Outline border = promptRoot.AddComponent<Outline>();
                border.effectColor = new Color(0.82f, 0.66f, 0.30f, 0.95f);
                border.effectDistance = new Vector2(2f, -2f);

                GameObject textGo = new GameObject("PromptText", typeof(RectTransform));
                textGo.transform.SetParent(promptRoot.transform, false);
                RectTransform textRect = textGo.GetComponent<RectTransform>();
                textRect.anchorMin = Vector2.zero;
                textRect.anchorMax = Vector2.one;
                textRect.offsetMin = new Vector2(20f, 8f);
                textRect.offsetMax = new Vector2(-20f, -8f);

                TextMeshProUGUI tmp = textGo.AddComponent<TextMeshProUGUI>();
                tmp.text = "[F] Speak with Puteri";
                tmp.fontSize = 26f;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = new Color(0.98f, 0.94f, 0.84f, 1f);
                tmp.raycastTarget = false;

                InteractionPromptUI promptUI = canvasGo.AddComponent<InteractionPromptUI>();
                SerializedObject uiSo = new SerializedObject(promptUI);
                uiSo.FindProperty("root").objectReferenceValue = promptRoot;
                uiSo.FindProperty("canvasGroup").objectReferenceValue = canvasGroup;
                uiSo.FindProperty("promptText").objectReferenceValue = tmp;
                uiSo.ApplyModifiedPropertiesWithoutUndo();

                HubInteractionController controller = canvasGo.AddComponent<HubInteractionController>();
                SerializedObject ctrlSo = new SerializedObject(controller);
                ctrlSo.FindProperty("promptUI").objectReferenceValue = promptUI;
                ctrlSo.FindProperty("promptFormat").stringValue = "[F] Speak with {0}";
                ctrlSo.FindProperty("postDialogueCooldown").floatValue = 0.25f;
                ctrlSo.ApplyModifiedPropertiesWithoutUndo();

                promptRoot.SetActive(false);

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(canvasGo, InteractionPromptCanvasPrefabPath);
                if (saved != null)
                {
                    EditorUtility.SetDirty(saved);
                }
                else
                {
                    Debug.LogError($"[ArenaPuteriSetupUtility] Failed to save prefab at '{InteractionPromptCanvasPrefabPath}'.");
                }

                return saved;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(canvasGo);
            }
        }

        private static void WireArenaScene(
            Dictionary<BoonPrincess, GameObject> npcPrefabs,
            GameObject promptCanvasPrefab)
        {
            string originalScenePath = SceneManager.GetActiveScene().path;
            try
            {
                Scene arenaScene = EditorSceneManager.OpenScene(ArenaScenePath, OpenSceneMode.Single);

                EnsureDialogueCanvasInScene();
                EnsureInteractionPromptCanvasInScene(promptCanvasPrefab);
                EnsureEventSystemInScene();

                Physics.SyncTransforms();

                Player player = UnityEngine.Object.FindFirstObjectByType<Player>(FindObjectsInactive.Include);
                SceneTeleporter teleporter = UnityEngine.Object.FindFirstObjectByType<SceneTeleporter>(FindObjectsInactive.Include);

                Vector3 center = player != null ? player.transform.position : Vector3.zero;
                Vector3 forward = player != null ? player.transform.forward : Vector3.forward;
                forward.y = 0f;
                if (forward.sqrMagnitude < 0.001f)
                {
                    forward = Vector3.forward;
                }
                forward.Normalize();

                bool hasTeleporter = teleporter != null;
                Vector3 teleporterPos = hasTeleporter ? teleporter.transform.position : Vector3.zero;
                if (hasTeleporter)
                {
                    Vector3 toTeleporter = teleporterPos - center;
                    toTeleporter.y = 0f;
                    if (toTeleporter.sqrMagnitude > 0.25f)
                    {
                        forward = toTeleporter.normalized;
                    }
                }

                GameObject npcsRoot = GameObject.Find("PuteriTujuh_NPCs");
                if (npcsRoot == null)
                {
                    npcsRoot = new GameObject("PuteriTujuh_NPCs");
                    Undo.RegisterCreatedObjectUndo(npcsRoot, "Create PuteriTujuh_NPCs Root");
                }
                else
                {
                    Undo.RegisterCompleteObjectUndo(npcsRoot, "Update PuteriTujuh_NPCs");
                }

                npcsRoot.transform.position = Vector3.zero;
                npcsRoot.transform.rotation = Quaternion.identity;
                npcsRoot.transform.localScale = Vector3.one;

                for (int c = npcsRoot.transform.childCount - 1; c >= 0; c--)
                {
                    Undo.DestroyObjectImmediate(npcsRoot.transform.GetChild(c).gameObject);
                }

                int groundMask = ~LayerMask.GetMask("Player", "Ignore Raycast");
                float[] candidateRadii = { 8.5f, 7.0f, 5.5f, 4.5f };
                var placedPositions = new List<Vector3>(PuteriSpecs.Length);

                for (int i = 0; i < PuteriSpecs.Length; i++)
                {
                    PuteriHubSpec spec = PuteriSpecs[i];
                    if (!npcPrefabs.TryGetValue(spec.Princess, out GameObject prefab) || prefab == null)
                    {
                        continue;
                    }

                    float t = PuteriSpecs.Length > 1 ? i / (float)(PuteriSpecs.Length - 1) : 0.5f;
                    float baseAngleDeg = Mathf.Lerp(-82f, 82f, t);

                    Vector3 placementPos = ResolvePlacementPosition(
                        center,
                        forward,
                        baseAngleDeg,
                        candidateRadii,
                        hasTeleporter,
                        teleporterPos,
                        placedPositions,
                        groundMask);
                    placedPositions.Add(placementPos);

                    Vector3 lookDir = center - placementPos;
                    lookDir.y = 0f;
                    Quaternion placementRot = lookDir.sqrMagnitude > 0.001f
                        ? Quaternion.LookRotation(lookDir.normalized, Vector3.up)
                        : Quaternion.identity;

                    GameObject instance = PrefabUtility.InstantiatePrefab(prefab, npcsRoot.transform) as GameObject;
                    if (instance == null)
                    {
                        continue;
                    }

                    instance.name = $"NPC_Puteri_{spec.Key}";
                    instance.transform.SetPositionAndRotation(placementPos, placementRot);
                    Undo.RegisterCreatedObjectUndo(instance, $"Place {instance.name}");
                    EditorUtility.SetDirty(instance);
                }

                EditorSceneManager.MarkSceneDirty(arenaScene);
                EditorSceneManager.SaveScene(arenaScene);
            }
            finally
            {
                if (!string.IsNullOrEmpty(originalScenePath) &&
                    !string.Equals(originalScenePath, ArenaScenePath, StringComparison.OrdinalIgnoreCase))
                {
                    EditorSceneManager.OpenScene(originalScenePath, OpenSceneMode.Single);
                }
            }
        }

        private static void EnsureDialogueCanvasInScene()
        {
            if (UnityEngine.Object.FindFirstObjectByType<DialogueManager>(FindObjectsInactive.Include) != null)
            {
                return;
            }

            GameObject dialoguePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(DialogueCanvasPrefabPath);
            if (dialoguePrefab == null)
            {
                Debug.LogError($"[ArenaPuteriSetupUtility] Missing DialogueCanvas prefab at '{DialogueCanvasPrefabPath}'.");
                return;
            }

            GameObject instance = PrefabUtility.InstantiatePrefab(dialoguePrefab) as GameObject;
            if (instance != null)
            {
                Undo.RegisterCreatedObjectUndo(instance, "Instantiate DialogueCanvas");
            }
        }

        private static void EnsureInteractionPromptCanvasInScene(GameObject promptCanvasPrefab)
        {
            if (promptCanvasPrefab == null)
            {
                return;
            }

            HubInteractionController[] existing = UnityEngine.Object.FindObjectsByType<HubInteractionController>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);
            for (int i = existing.Length - 1; i >= 0; i--)
            {
                if (existing[i] != null)
                {
                    Undo.DestroyObjectImmediate(existing[i].gameObject);
                }
            }

            GameObject instance = PrefabUtility.InstantiatePrefab(promptCanvasPrefab) as GameObject;
            if (instance != null)
            {
                Undo.RegisterCreatedObjectUndo(instance, "Instantiate InteractionPromptCanvas");
            }
        }

        private static void EnsureEventSystemInScene()
        {
            if (UnityEngine.Object.FindFirstObjectByType<EventSystem>(FindObjectsInactive.Include) != null)
            {
                return;
            }

            GameObject esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();
            Undo.RegisterCreatedObjectUndo(esGo, "Create EventSystem");
        }

        private static Vector3 ResolvePlacementPosition(
            Vector3 center,
            Vector3 forward,
            float baseAngleDeg,
            float[] candidateRadii,
            bool hasTeleporter,
            Vector3 teleporterPos,
            List<Vector3> placedPositions,
            int groundMask)
        {
            const float minNpcSpacingSqr = 3.0f * 3.0f;
            float[] angleOffsets = { 0f, -15f, 15f, -30f, 30f, 180f };

            for (int r = 0; r < candidateRadii.Length; r++)
            {
                float radius = candidateRadii[r];
                for (int a = 0; a < angleOffsets.Length; a++)
                {
                    float angle = baseAngleDeg + angleOffsets[a];
                    Vector3 dir = Quaternion.Euler(0f, angle, 0f) * forward;
                    Vector3 horizontalPos = center + dir * radius;

                    if (hasTeleporter)
                    {
                        Vector3 diff = horizontalPos - teleporterPos;
                        diff.y = 0f;
                        if (diff.magnitude < MinTeleporterClearance)
                        {
                            continue;
                        }
                    }

                    bool tooCloseToOtherNpc = false;
                    for (int p = 0; p < placedPositions.Count; p++)
                    {
                        Vector3 delta = horizontalPos - placedPositions[p];
                        delta.y = 0f;
                        if (delta.sqrMagnitude < minNpcSpacingSqr)
                        {
                            tooCloseToOtherNpc = true;
                            break;
                        }
                    }
                    if (tooCloseToOtherNpc)
                    {
                        continue;
                    }

                    Vector3 rayOrigin = new Vector3(horizontalPos.x, center.y + 15f, horizontalPos.z);
                    if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, 35f, groundMask, QueryTriggerInteraction.Ignore))
                    {
                        return hit.point;
                    }
                }
            }

            Vector3 fallbackDir = Quaternion.Euler(0f, baseAngleDeg, 0f) * forward;
            Vector3 fallbackPos = center + fallbackDir * 6.0f;
            if (hasTeleporter)
            {
                Vector3 toNpc = fallbackPos - teleporterPos;
                toNpc.y = 0f;
                if (toNpc.magnitude < MinTeleporterClearance)
                {
                    Vector3 pushDir = toNpc.sqrMagnitude > 0.001f ? toNpc.normalized : -forward;
                    fallbackPos = new Vector3(
                        teleporterPos.x + pushDir.x * MinTeleporterClearance,
                        center.y,
                        teleporterPos.z + pushDir.z * MinTeleporterClearance);
                }
            }

            return new Vector3(fallbackPos.x, center.y, fallbackPos.z);
        }

        private static void NormalizeModelScaleAndGroundOffset(Transform visualRoot, GameObject modelInstance)
        {
            Renderer[] renderers = modelInstance.GetComponentsInChildren<Renderer>(true);
            if (renderers == null || renderers.Length == 0)
            {
                return;
            }

            Bounds bounds = ComputeCombinedBounds(renderers);
            float height = bounds.size.y;
            if (height > 0.001f && (height < MinAcceptableHeight || height > MaxAcceptableHeight))
            {
                float scaleFactor = TargetNpcHeight / height;
                modelInstance.transform.localScale = Vector3.one * scaleFactor;
                bounds = ComputeCombinedBounds(renderers);
            }

            float feetOffsetY = visualRoot.position.y - bounds.min.y;
            if (Mathf.Abs(feetOffsetY) > 0.001f)
            {
                modelInstance.transform.position += new Vector3(0f, feetOffsetY, 0f);
            }
        }

        private static Bounds ComputeCombinedBounds(Renderer[] renderers)
        {
            Bounds combined = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                if (renderers[i] != null)
                {
                    combined.Encapsulate(renderers[i].bounds);
                }
            }

            return combined;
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
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }
    }
}
