using Gurindam.Boss.Cindaku;
using UnityEditor;
using UnityEngine;

namespace Gurindam.EditorTools
{
    /// <summary>
    /// One-click Editor utility to clean missing scripts and wire CindakuBoss modular components.
    /// </summary>
    public static class CindakuBossSetupUtility
    {
        [MenuItem("Gurindam/Boss/Setup Cindaku Boss on Selected Object")]
        public static void SetupSelectedCindaku()
        {
            GameObject target = Selection.activeGameObject;
            if (target == null)
            {
                Debug.LogWarning("[CindakuBossSetupUtility] Select a GameObject in the Hierarchy first.");
                return;
            }

            Undo.RegisterCompleteObjectUndo(target, "Setup Cindaku Boss");
            GameObjectUtility.RemoveMonoBehavioursWithMissingScript(target);

            CindakuHealth health = EnsureComponent<CindakuHealth>(target);
            CindakuStateMachine stateMachine = EnsureComponent<CindakuStateMachine>(target);
            CindakuArenaContext arena = EnsureComponent<CindakuArenaContext>(target);
            TelegraphHitboxSpawner telegraphSpawner = EnsureComponent<TelegraphHitboxSpawner>(target);
            CindakuVisualFeedback visualFeedback = EnsureComponent<CindakuVisualFeedback>(target);
            CindakuAnimatorController animatorController = EnsureComponent<CindakuAnimatorController>(target);
            Rigidbody rb = EnsureComponent<Rigidbody>(target);
            CindakuBoss boss = EnsureComponent<CindakuBoss>(target);

            SerializedObject so = new SerializedObject(boss);
            so.FindProperty("health").objectReferenceValue = health;
            so.FindProperty("stateMachine").objectReferenceValue = stateMachine;
            so.FindProperty("arena").objectReferenceValue = arena;
            so.FindProperty("telegraphSpawner").objectReferenceValue = telegraphSpawner;
            so.FindProperty("visualFeedback").objectReferenceValue = visualFeedback;
            so.FindProperty("animatorController").objectReferenceValue = animatorController;
            so.FindProperty("rb").objectReferenceValue = rb;
            so.ApplyModifiedProperties();

            CindakuHitboxPrefabGenerator.WireExistingHitboxPrefabs(boss);
            EditorUtility.SetDirty(target);
            Debug.Log(
                $"[CindakuBossSetupUtility] Wired CindakuBoss on '{target.name}'. " +
                "Verify CindakuBoss.hitboxPrefabs, CindakuArenaContext (arenaCenter/floorReference/playerTransform), " +
                "and CindakuSpawner.cindakuPrefabOrInstance in the Inspector.",
                target);
        }

        private static T EnsureComponent<T>(GameObject target) where T : Component
        {
            T existing = target.GetComponent<T>();
            return existing != null ? existing : Undo.AddComponent<T>(target);
        }
    }
}
