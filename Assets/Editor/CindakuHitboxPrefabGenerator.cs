using Gurindam.Boss.Cindaku;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gurindam.EditorTools
{
    /// <summary>
    /// Generates dedicated-sized Cindaku BossAttackHitbox prefabs matching each attack's
    /// telegraph dimensions and wires them onto CindakuBoss instances in the active scene.
    /// </summary>
    public static class CindakuHitboxPrefabGenerator
    {
        private const string PrefabFolder = "Assets/Prefabs/Boss/Cindaku";
        private const string TemplatePrefabPath = PrefabFolder + "/Cindaku_GreyboxHitbox.prefab";

        private const string MeleePrefabPath = PrefabFolder + "/Cindaku_Hitbox_Melee.prefab";
        private const string AncestralThrustPrefabPath = PrefabFolder + "/Cindaku_Hitbox_AncestralThrust.prefab";
        private const string ProjectilePrefabPath = PrefabFolder + "/Cindaku_Hitbox_Projectile.prefab";
        private const string MistDashPrefabPath = PrefabFolder + "/Cindaku_Hitbox_MistDash.prefab";
        private const string HowlPulsePrefabPath = PrefabFolder + "/Cindaku_Hitbox_HowlPulse.prefab";
        private const string CircleHazardPrefabPath = PrefabFolder + "/Cindaku_Hitbox_CircleHazard.prefab";
        private const string LinearDashPrefabPath = PrefabFolder + "/Cindaku_Hitbox_LinearDash.prefab";
        private const string FinalSlamPrefabPath = PrefabFolder + "/Cindaku_Hitbox_FinalSlam.prefab";
        private const string AncestralRepulsePrefabPath = PrefabFolder + "/Cindaku_Hitbox_AncestralRepulse.prefab";

        [MenuItem("Gurindam/Boss/Generate & Wire Cindaku Hitbox Prefabs")]
        public static void GenerateAndWireAll()
        {
            GameObject template = AssetDatabase.LoadAssetAtPath<GameObject>(TemplatePrefabPath);
            if (template == null)
            {
                Debug.LogError($"[CindakuHitboxPrefabGenerator] Template prefab not found at '{TemplatePrefabPath}'.");
                return;
            }

            CreateOrUpdateBoxPrefab(template, MeleePrefabPath, new Vector3(3f, 1.5f, 2f));
            CreateOrUpdateBoxPrefab(template, AncestralThrustPrefabPath, new Vector3(1.5f, 1.5f, 8f));
            CreateOrUpdateSpherePrefab(template, ProjectilePrefabPath, 0.5f);
            CreateOrUpdateBoxPrefab(template, MistDashPrefabPath, new Vector3(2f, 1.5f, 25.5f));
            CreateOrUpdateCapsulePrefab(template, HowlPulsePrefabPath, 9.5625f, 2f);
            CreateOrUpdateCapsulePrefab(template, CircleHazardPrefabPath, 2f, 2f);
            CreateOrUpdateBoxPrefab(template, LinearDashPrefabPath, new Vector3(2f, 1.5f, 10f));
            CreateOrUpdateCapsulePrefab(template, FinalSlamPrefabPath, 6f, 2f);
            CreateOrUpdateCapsulePrefab(template, AncestralRepulsePrefabPath, 3.5f, 2f);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            CindakuBoss[] bosses = Object.FindObjectsByType<CindakuBoss>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            int wiredCount = 0;
            for (int i = 0; i < bosses.Length; i++)
            {
                WireExistingHitboxPrefabs(bosses[i]);
                wiredCount++;
            }

            if (wiredCount > 0)
            {
                EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            }

            Debug.Log($"[CindakuHitboxPrefabGenerator] Generated 9 hitbox prefabs and wired {wiredCount} CindakuBoss instance(s).");
        }

        /// <summary>
        /// Assigns any generated dedicated hitbox prefabs that exist in the AssetDatabase to <paramref name="boss"/>.
        /// </summary>
        public static void WireExistingHitboxPrefabs(CindakuBoss boss)
        {
            if (boss == null)
            {
                return;
            }

            Undo.RecordObject(boss, "Wire Cindaku Hitbox Prefabs");
            SerializedObject so = new SerializedObject(boss);
            SerializedProperty prefabsProp = so.FindProperty("hitboxPrefabs");
            if (prefabsProp == null)
            {
                return;
            }

            AssignPrefabIfPresent(prefabsProp, "meleeHitboxPrefab", MeleePrefabPath);
            AssignPrefabIfPresent(prefabsProp, "ancestralThrustPrefab", AncestralThrustPrefabPath);
            AssignPrefabIfPresent(prefabsProp, "projectileHitboxPrefab", ProjectilePrefabPath);
            AssignPrefabIfPresent(prefabsProp, "dashHitboxPrefab", MistDashPrefabPath);
            AssignPrefabIfPresent(prefabsProp, "howlPulseOuterRingPrefab", HowlPulsePrefabPath);
            AssignPrefabIfPresent(prefabsProp, "circleHazardPrefab", CircleHazardPrefabPath);
            AssignPrefabIfPresent(prefabsProp, "linearDashPrefab", LinearDashPrefabPath);
            AssignPrefabIfPresent(prefabsProp, "finalSlamPrefab", FinalSlamPrefabPath);
            AssignPrefabIfPresent(prefabsProp, "ancestralRepulsePrefab", AncestralRepulsePrefabPath);

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(boss);
        }

        private static void AssignPrefabIfPresent(SerializedProperty prefabsProp, string fieldName, string assetPath)
        {
            BossAttackHitbox hitbox = AssetDatabase.LoadAssetAtPath<BossAttackHitbox>(assetPath);
            if (hitbox == null)
            {
                return;
            }

            SerializedProperty fieldProp = prefabsProp.FindPropertyRelative(fieldName);
            if (fieldProp != null)
            {
                fieldProp.objectReferenceValue = hitbox;
            }
        }

        private static void CreateOrUpdateBoxPrefab(GameObject template, string outputPath, Vector3 size)
        {
            GameObject instance = Object.Instantiate(template);
            try
            {
                instance.transform.localScale = Vector3.one;
                BoxCollider box = instance.GetComponent<BoxCollider>();
                if (box == null)
                {
                    box = instance.AddComponent<BoxCollider>();
                }
                RemoveOtherColliders(instance, box);

                box.isTrigger = true;
                box.center = new Vector3(0f, size.y * 0.5f, 0f);
                box.size = size;
                SavePrefab(instance, outputPath);
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        private static void CreateOrUpdateSpherePrefab(GameObject template, string outputPath, float radius)
        {
            GameObject instance = Object.Instantiate(template);
            try
            {
                instance.transform.localScale = Vector3.one;
                SphereCollider sphere = instance.GetComponent<SphereCollider>();
                if (sphere == null)
                {
                    sphere = instance.AddComponent<SphereCollider>();
                }
                RemoveOtherColliders(instance, sphere);

                sphere.isTrigger = true;
                sphere.center = Vector3.zero;
                sphere.radius = radius;
                SavePrefab(instance, outputPath);
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        private static void CreateOrUpdateCapsulePrefab(GameObject template, string outputPath, float radius, float height)
        {
            GameObject instance = Object.Instantiate(template);
            try
            {
                instance.transform.localScale = Vector3.one;
                CapsuleCollider capsule = instance.GetComponent<CapsuleCollider>();
                if (capsule == null)
                {
                    capsule = instance.AddComponent<CapsuleCollider>();
                }
                RemoveOtherColliders(instance, capsule);

                capsule.isTrigger = true;
                capsule.direction = 1; // Y-axis
                capsule.radius = radius;
                capsule.height = Mathf.Max(height, radius * 2f);
                capsule.center = new Vector3(0f, height * 0.5f, 0f);
                SavePrefab(instance, outputPath);
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        private static void RemoveOtherColliders(GameObject instance, Collider keep)
        {
            Collider[] existingColliders = instance.GetComponents<Collider>();
            for (int i = 0; i < existingColliders.Length; i++)
            {
                if (existingColliders[i] != keep)
                {
                    Object.DestroyImmediate(existingColliders[i]);
                }
            }
        }

        private static void SavePrefab(GameObject instance, string outputPath)
        {
            string fileName = System.IO.Path.GetFileNameWithoutExtension(outputPath);
            instance.name = fileName;
            PrefabUtility.SaveAsPrefabAsset(instance, outputPath);
        }
    }
}
