using Gurindam.VFX;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Gurindam.EditorTools
{
    /// <summary>
    /// Editor validation, importer enforcement, and scene preview utilities for the SlashRibbon VFX pipeline.
    /// </summary>
    public static class SlashRibbonVfxEditorTools
    {
        private const string ShaderName = "Gurindam/VFX/SlashRibbon";
        private const string MaskTexturePath = "Assets/Art/VFX/Textures/T_SlashRibbon_Mask.png";
        private const string BaseMaterialPath = "Assets/Materials/VFX/M_SlashRibbon_Base.mat";
        private const string VolumeProfilePath = "Assets/Settings/DefaultVolumeProfile.asset";
        private const string PlayerPrefabPath = "Assets/Prefabs/Player.prefab";
        private const string PreviewRootName = "[Preview] SlashRibbons";

        private static readonly string[] FbxPaths =
        {
            "Assets/Art/VFX/Meshes/SlashRibbon_Horizontal.fbx",
            "Assets/Art/VFX/Meshes/SlashRibbon_Diagonal.fbx",
            "Assets/Art/VFX/Meshes/SlashRibbon_Finisher.fbx"
        };

        private static readonly string[] PrefabPaths =
        {
            "Assets/Prefabs/VFX/VFX_SlashRibbon_Horizontal.prefab",
            "Assets/Prefabs/VFX/VFX_SlashRibbon_Diagonal.prefab",
            "Assets/Prefabs/VFX/VFX_SlashRibbon_Finisher.prefab"
        };

        [MenuItem("Gurindam/VFX/Validate Slash Ribbon Setup")]
        public static void ValidateSetup()
        {
            int errors = 0;
            int warnings = 0;

            Shader shader = Shader.Find(ShaderName);
            if (shader == null || ShaderUtil.ShaderHasError(shader))
            {
                Debug.LogError($"[SlashRibbonVfx] Shader '{ShaderName}' is missing or has compile errors.");
                errors++;
            }

            foreach (string fbxPath in FbxPaths)
            {
                ModelImporter mi = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
                if (mi == null)
                {
                    Debug.LogError($"[SlashRibbonVfx] Missing ModelImporter at {fbxPath}.");
                    errors++;
                    continue;
                }

                if (mi.meshCompression != ModelImporterMeshCompression.Off || mi.addCollider || mi.isReadable)
                {
                    Debug.LogWarning($"[SlashRibbonVfx] Importer settings drift on {fbxPath} (Compression={mi.meshCompression}, Collider={mi.addCollider}, RW={mi.isReadable}). Run 'Reapply Slash Ribbon Import Settings'.");
                    warnings++;
                }
            }

            TextureImporter ti = AssetImporter.GetAtPath(MaskTexturePath) as TextureImporter;
            if (ti == null)
            {
                Debug.LogError($"[SlashRibbonVfx] Missing TextureImporter at {MaskTexturePath}.");
                errors++;
            }
            else if (ti.sRGBTexture || ti.wrapMode != TextureWrapMode.Clamp || ti.mipmapEnabled)
            {
                Debug.LogWarning($"[SlashRibbonVfx] Texture importer drift on {MaskTexturePath} (sRGB={ti.sRGBTexture}, Wrap={ti.wrapMode}, Mips={ti.mipmapEnabled}). Run 'Reapply Slash Ribbon Import Settings'.");
                warnings++;
            }

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(BaseMaterialPath);
            if (mat == null)
            {
                Debug.LogError($"[SlashRibbonVfx] Missing base material at {BaseMaterialPath}.");
                errors++;
            }
            else
            {
                if (mat.shader != shader)
                {
                    Debug.LogError($"[SlashRibbonVfx] {BaseMaterialPath} is not using '{ShaderName}'.");
                    errors++;
                }

                if (mat.GetTexture("_MaskTex") == null)
                {
                    Debug.LogError($"[SlashRibbonVfx] {BaseMaterialPath} is missing '_MaskTex'.");
                    errors++;
                }

                Color core = mat.GetColor("_CoreColor");
                Color rim = mat.GetColor("_RimColor");
                float coreMax = Mathf.Max(core.r, Mathf.Max(core.g, core.b));
                float rimMax = Mathf.Max(rim.r, Mathf.Max(rim.g, rim.b));

                if (rimMax <= 1.5f)
                {
                    Debug.LogWarning($"[SlashRibbonVfx] _RimColor max RGB ({rimMax:F2}) is <= 1.5 and may not bloom strongly.");
                    warnings++;
                }

                VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
                if (profile != null && profile.TryGet(out Bloom bloom))
                {
                    float threshold = bloom.threshold.value;
                    if (coreMax >= threshold)
                    {
                        Debug.LogWarning($"[SlashRibbonVfx] _CoreColor max RGB ({coreMax:F2}) >= Bloom threshold ({threshold:F2}); core ink may bloom.");
                        warnings++;
                    }
                    if (rimMax <= threshold)
                    {
                        Debug.LogWarning($"[SlashRibbonVfx] _RimColor max RGB ({rimMax:F2}) <= Bloom threshold ({threshold:F2}); rim may not bloom.");
                        warnings++;
                    }
                }
            }

            foreach (string prefabPath in PrefabPaths)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                if (prefab == null || prefab.GetComponent<SlashRibbonController>() == null)
                {
                    Debug.LogError($"[SlashRibbonVfx] Prefab invalid or missing SlashRibbonController: {prefabPath}");
                    errors++;
                }
            }

            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            if (playerPrefab == null)
            {
                Debug.LogError($"[SlashRibbonVfx] Missing {PlayerPrefabPath}.");
                errors++;
            }
            else
            {
                int missing = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(playerPrefab);
                if (missing > 0)
                {
                    Debug.LogError($"[SlashRibbonVfx] {PlayerPrefabPath} has {missing} missing script(s).");
                    errors++;
                }

                PlayerMeleeCombat melee = playerPrefab.GetComponent<PlayerMeleeCombat>();
                SlashVFXPool pool = playerPrefab.GetComponentInChildren<SlashVFXPool>(true);
                if (melee == null || pool == null)
                {
                    Debug.LogError($"[SlashRibbonVfx] {PlayerPrefabPath} is missing PlayerMeleeCombat or SlashVFXPool.");
                    errors++;
                }
                else
                {
                    SerializedObject so = new SerializedObject(melee);
                    if (so.FindProperty("slashVfxPool").objectReferenceValue == null)
                    {
                        Debug.LogError($"[SlashRibbonVfx] PlayerMeleeCombat.slashVfxPool is unassigned on {PlayerPrefabPath}.");
                        errors++;
                    }
                }
            }

            if (errors == 0 && warnings == 0)
            {
                Debug.Log("[SlashRibbonVfx] Validation passed with 0 errors and 0 warnings.");
            }
            else
            {
                Debug.Log($"[SlashRibbonVfx] Validation finished: {errors} error(s), {warnings} warning(s).");
            }
        }

        [MenuItem("Gurindam/VFX/Reapply Slash Ribbon Import Settings")]
        public static void ReapplyImportSettings()
        {
            foreach (string fbxPath in FbxPaths)
            {
                ModelImporter mi = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
                if (mi == null)
                {
                    continue;
                }

                mi.meshCompression = ModelImporterMeshCompression.Off;
                mi.addCollider = false;
                mi.isReadable = false;
                mi.importCameras = false;
                mi.importLights = false;
                mi.importBlendShapes = false;
                mi.materialImportMode = ModelImporterMaterialImportMode.None;
                mi.SaveAndReimport();
            }

            TextureImporter ti = AssetImporter.GetAtPath(MaskTexturePath) as TextureImporter;
            if (ti != null)
            {
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = false;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.alphaSource = TextureImporterAlphaSource.FromInput;
                ti.alphaIsTransparency = false;
                ti.mipmapEnabled = false;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.SaveAndReimport();
            }

            Debug.Log("[SlashRibbonVfx] Reapplied FBX and Mask Texture import settings.");
        }

        [MenuItem("Gurindam/VFX/Spawn Ribbon Preview in Scene")]
        public static void SpawnScenePreview()
        {
            ClearScenePreview();

            GameObject root = new GameObject(PreviewRootName);
            Undo.RegisterCreatedObjectUndo(root, "Spawn Slash Ribbon Preview");

            int progressId = Shader.PropertyToID("_Progress");
            int hdrId = Shader.PropertyToID("_HdrMultiplier");
            MaterialPropertyBlock block = new MaterialPropertyBlock();

            for (int i = 0; i < PrefabPaths.Length; i++)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPaths[i]);
                if (prefab == null)
                {
                    continue;
                }

                GameObject instance = PrefabUtility.InstantiatePrefab(prefab, root.transform) as GameObject;
                if (instance == null)
                {
                    continue;
                }

                instance.transform.localPosition = new Vector3((i - 1) * 3.5f, 1.0f, 0f);
                MeshRenderer mr = instance.GetComponentInChildren<MeshRenderer>(true);
                if (mr != null)
                {
                    mr.GetPropertyBlock(block);
                    block.SetFloat(progressId, 0.5f);
                    block.SetFloat(hdrId, i == 2 ? 1.6f : 1.0f);
                    mr.SetPropertyBlock(block);
                }
            }

            Selection.activeGameObject = root;
            Debug.Log("[SlashRibbonVfx] Spawned 3 preview ribbons at _Progress = 0.5.");
        }

        [MenuItem("Gurindam/VFX/Clear Ribbon Preview")]
        public static void ClearScenePreview()
        {
            GameObject existing = GameObject.Find(PreviewRootName);
            if (existing != null)
            {
                Undo.DestroyObjectImmediate(existing);
            }
        }
    }
}
