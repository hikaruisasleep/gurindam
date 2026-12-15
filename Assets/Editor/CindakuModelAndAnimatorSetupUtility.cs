using Gurindam.Boss.Cindaku;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Gurindam.EditorTools
{
    /// <summary>
    /// Rebuilds Cindaku.controller from MUTANT PACK clips and attaches CINDAKU FIX FINAL ANIMATION.fbx
    /// onto CindakuBoss without hand-editing serialized YAML files.
    /// </summary>
    public static class CindakuModelAndAnimatorSetupUtility
    {
        public const string ModelFbxPath = "Assets/Art/Characters/CINDAKU/CINDAKU FIX FINAL ANIMATION.fbx";
        public const string ControllerPath = "Assets/Art/Characters/CINDAKU/Cindaku.controller";
        public const string MutantPackFolder = "Assets/Animations/MUTANT PACK";
        // CINDAKU FIX FINAL ANIMATION.fbx faces +Z natively.
        private const float ModelForwardYawOffset = 0f;

        private const string IdleClipFbx = MutantPackFolder + "/Mutant Idle.fbx";
        private const string WalkClipFbx = MutantPackFolder + "/Mutant Walking.fbx";
        private const string RunClipFbx = MutantPackFolder + "/Mutant Run.fbx";
        private const string SwipeClipFbx = MutantPackFolder + "/Mutant Swiping.fbx";
        private const string PunchClipFbx = MutantPackFolder + "/Mutant Punch.fbx";
        private const string JumpClipFbx = MutantPackFolder + "/Jump Attack.fbx";
        private const string RoarClipFbx = MutantPackFolder + "/Mutant Roaring.fbx";
        private const string DieClipFbx = MutantPackFolder + "/Mutant Dying.fbx";

        [MenuItem("Gurindam/Boss/Rebuild Cindaku Animator Controller")]
        public static AnimatorController RebuildCindakuAnimatorController()
        {
            AnimationClip idleClip = LoadFirstAnimationClip(IdleClipFbx);
            AnimationClip walkClip = LoadFirstAnimationClip(WalkClipFbx);
            AnimationClip runClip = LoadFirstAnimationClip(RunClipFbx);
            AnimationClip swipeClip = LoadFirstAnimationClip(SwipeClipFbx);
            AnimationClip punchClip = LoadFirstAnimationClip(PunchClipFbx);
            AnimationClip jumpClip = LoadFirstAnimationClip(JumpClipFbx);
            AnimationClip roarClip = LoadFirstAnimationClip(RoarClipFbx);
            AnimationClip dieClip = LoadFirstAnimationClip(DieClipFbx);

            if (idleClip == null || walkClip == null || runClip == null || swipeClip == null ||
                punchClip == null || jumpClip == null || roarClip == null || dieClip == null)
            {
                Debug.LogError("[CindakuModelAndAnimatorSetupUtility] Failed to load one or more required MUTANT PACK animation clips.");
                return null;
            }

            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            }

            // Remove existing parameters so only the canonical contract remains.
            for (int i = controller.parameters.Length - 1; i >= 0; i--)
            {
                controller.RemoveParameter(i);
            }

            controller.AddParameter(CindakuAnimatorController.MoveSpeedParam, AnimatorControllerParameterType.Float);
            controller.AddParameter(CindakuAnimatorController.IsStaggeredParam, AnimatorControllerParameterType.Bool);
            controller.AddParameter(CindakuAnimatorController.IsDeadParam, AnimatorControllerParameterType.Bool);
            controller.AddParameter(CindakuAnimatorController.AttackSwipeParam, AnimatorControllerParameterType.Trigger);
            controller.AddParameter(CindakuAnimatorController.AttackPunchParam, AnimatorControllerParameterType.Trigger);
            controller.AddParameter(CindakuAnimatorController.AttackJumpParam, AnimatorControllerParameterType.Trigger);
            controller.AddParameter(CindakuAnimatorController.RoarParam, AnimatorControllerParameterType.Trigger);
            controller.AddParameter(CindakuAnimatorController.DieParam, AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;
            ClearStateMachine(stateMachine);
            RemoveOrphanedBlendTrees(ControllerPath);

            BlendTree locomotionTree = new BlendTree
            {
                name = "Locomotion",
                blendType = BlendTreeType.Simple1D,
                blendParameter = CindakuAnimatorController.MoveSpeedParam,
                useAutomaticThresholds = false
            };
            AssetDatabase.AddObjectToAsset(locomotionTree, controller);
            locomotionTree.AddChild(idleClip, 0f);
            locomotionTree.AddChild(walkClip, 0.5f);
            locomotionTree.AddChild(runClip, 1f);

            AnimatorState locomotionState = stateMachine.AddState("Locomotion");
            locomotionState.motion = locomotionTree;
            stateMachine.defaultState = locomotionState;

            AnimatorState attackSwipeState = stateMachine.AddState("AttackSwipe");
            attackSwipeState.motion = swipeClip;

            AnimatorState attackPunchState = stateMachine.AddState("AttackPunch");
            attackPunchState.motion = punchClip;

            AnimatorState attackJumpState = stateMachine.AddState("AttackJump");
            attackJumpState.motion = jumpClip;

            AnimatorState roarState = stateMachine.AddState("Roar");
            roarState.motion = roarClip;

            AnimatorState staggeredState = stateMachine.AddState("Staggered");
            staggeredState.motion = idleClip;
            staggeredState.speed = 0.45f;

            AnimatorState dieState = stateMachine.AddState("Die");
            dieState.motion = dieClip;

            AddAnyStateTriggerTransition(stateMachine, attackSwipeState, CindakuAnimatorController.AttackSwipeParam, true, 0.1f, true);
            AddExitToLocomotion(attackSwipeState, locomotionState, 0.85f, 0.15f);

            AddAnyStateTriggerTransition(stateMachine, attackPunchState, CindakuAnimatorController.AttackPunchParam, true, 0.1f, true);
            AddExitToLocomotion(attackPunchState, locomotionState, 0.85f, 0.15f);

            AddAnyStateTriggerTransition(stateMachine, attackJumpState, CindakuAnimatorController.AttackJumpParam, true, 0.1f, true);
            AddExitToLocomotion(attackJumpState, locomotionState, 0.85f, 0.15f);

            AddAnyStateTriggerTransition(stateMachine, roarState, CindakuAnimatorController.RoarParam, true, 0.1f, false);
            AddExitToLocomotion(roarState, locomotionState, 0.9f, 0.15f);

            AnimatorStateTransition enterStagger = stateMachine.AddAnyStateTransition(staggeredState);
            enterStagger.hasExitTime = false;
            enterStagger.duration = 0.12f;
            enterStagger.canTransitionToSelf = false;
            enterStagger.AddCondition(AnimatorConditionMode.If, 0f, CindakuAnimatorController.IsStaggeredParam);
            enterStagger.AddCondition(AnimatorConditionMode.IfNot, 0f, CindakuAnimatorController.IsDeadParam);

            AnimatorStateTransition exitStagger = staggeredState.AddTransition(locomotionState);
            exitStagger.hasExitTime = false;
            exitStagger.duration = 0.15f;
            exitStagger.AddCondition(AnimatorConditionMode.IfNot, 0f, CindakuAnimatorController.IsStaggeredParam);

            AddAnyStateTriggerTransition(stateMachine, dieState, CindakuAnimatorController.DieParam, false, 0.1f, false);

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            Debug.Log($"[CindakuModelAndAnimatorSetupUtility] Rebuilt AnimatorController at '{ControllerPath}'.", controller);
            return controller;
        }

        [MenuItem("Gurindam/Boss/Attach Cindaku Model & Animator (Selected or Active Scene)")]
        public static void AttachCindakuModelAndAnimator()
        {
            CindakuBoss boss = Selection.activeGameObject != null
                ? Selection.activeGameObject.GetComponentInParent<CindakuBoss>(true)
                : null;

            if (boss == null)
            {
                boss = Object.FindFirstObjectByType<CindakuBoss>(FindObjectsInactive.Include);
            }

            if (boss == null)
            {
                Debug.LogWarning("[CindakuModelAndAnimatorSetupUtility] No CindakuBoss found in Selection or active scene.");
                return;
            }

            AnimatorController controller = RebuildCindakuAnimatorController();
            if (controller == null)
            {
                return;
            }

            GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelFbxPath);
            if (modelAsset == null)
            {
                Debug.LogError($"[CindakuModelAndAnimatorSetupUtility] Model FBX not found at '{ModelFbxPath}'.");
                return;
            }

            Undo.RegisterCompleteObjectUndo(boss.gameObject, "Attach Cindaku Model & Animator");

            MeshRenderer rootGreyboxRenderer = boss.GetComponent<MeshRenderer>();
            if (rootGreyboxRenderer != null)
            {
                Undo.RecordObject(rootGreyboxRenderer, "Disable Greybox MeshRenderer");
                rootGreyboxRenderer.enabled = false;
            }

            Transform existingChild = boss.transform.Find("CindakuModel");
            GameObject modelGo = existingChild != null ? existingChild.gameObject : null;
            bool isNewModel = modelGo == null;
            if (isNewModel)
            {
                modelGo = PrefabUtility.InstantiatePrefab(modelAsset, boss.transform) as GameObject;
                if (modelGo == null)
                {
                    Debug.LogError($"[CindakuModelAndAnimatorSetupUtility] Failed to instantiate '{ModelFbxPath}'.");
                    return;
                }

                modelGo.name = "CindakuModel";
                Undo.RegisterCreatedObjectUndo(modelGo, "Instantiate CindakuModel");
            }

            Undo.RecordObject(modelGo.transform, "Reset CindakuModel Transform");
            if (isNewModel)
            {
                modelGo.transform.localPosition = Vector3.zero;
                modelGo.transform.localScale = Vector3.one;
            }
            modelGo.transform.localRotation = Quaternion.Euler(0f, ModelForwardYawOffset, 0f);

            Animator modelAnimator = modelGo.GetComponent<Animator>();
            if (modelAnimator == null)
            {
                modelAnimator = modelGo.GetComponentInChildren<Animator>(true);
            }
            if (modelAnimator == null)
            {
                modelAnimator = Undo.AddComponent<Animator>(modelGo);
            }

            Undo.RecordObject(modelAnimator, "Configure CindakuModel Animator");
            modelAnimator.runtimeAnimatorController = controller;
            modelAnimator.applyRootMotion = false;
            modelAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            CindakuAnimatorController animController = boss.GetComponent<CindakuAnimatorController>();
            if (animController == null)
            {
                animController = Undo.AddComponent<CindakuAnimatorController>(boss.gameObject);
            }

            SerializedObject animSo = new SerializedObject(animController);
            animSo.FindProperty("animator").objectReferenceValue = modelAnimator;
            animSo.ApplyModifiedProperties();

            SerializedObject bossSo = new SerializedObject(boss);
            bossSo.FindProperty("animatorController").objectReferenceValue = animController;
            bossSo.ApplyModifiedProperties();

            CindakuVisualFeedback visualFeedback = boss.GetComponent<CindakuVisualFeedback>();
            if (visualFeedback != null)
            {
                SerializedObject visualSo = new SerializedObject(visualFeedback);
                visualSo.FindProperty("applyPhaseColorTint").boolValue = false;
                visualSo.ApplyModifiedProperties();
            }

            EditorUtility.SetDirty(boss.gameObject);
            if (boss.gameObject.scene.IsValid())
            {
                EditorSceneManager.MarkSceneDirty(boss.gameObject.scene);
            }

            float boundsHeight = ComputeCombinedRendererHeight(modelGo);
            Debug.Log(
                $"[CindakuModelAndAnimatorSetupUtility] Attached 'CindakuModel' and wired CindakuAnimatorController on '{boss.name}'. " +
                $"Combined Renderer bounds height: {boundsHeight:F2}m. Check scale/ground offset in Scene view and save the scene.",
                boss);
        }

        private static AnimationClip LoadFirstAnimationClip(string fbxPath)
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
            for (int i = 0; i < assets.Length; i++)
            {
                if (assets[i] is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                {
                    return clip;
                }
            }

            Debug.LogError($"[CindakuModelAndAnimatorSetupUtility] No AnimationClip found in '{fbxPath}'.");
            return null;
        }

        private static void ClearStateMachine(AnimatorStateMachine stateMachine)
        {
            for (int i = stateMachine.anyStateTransitions.Length - 1; i >= 0; i--)
            {
                stateMachine.RemoveAnyStateTransition(stateMachine.anyStateTransitions[i]);
            }

            for (int i = stateMachine.states.Length - 1; i >= 0; i--)
            {
                stateMachine.RemoveState(stateMachine.states[i].state);
            }

            for (int i = stateMachine.stateMachines.Length - 1; i >= 0; i--)
            {
                stateMachine.RemoveStateMachine(stateMachine.stateMachines[i].stateMachine);
            }
        }

        private static void RemoveOrphanedBlendTrees(string controllerPath)
        {
            Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(controllerPath);
            for (int i = 0; i < subAssets.Length; i++)
            {
                if (subAssets[i] is BlendTree)
                {
                    AssetDatabase.RemoveObjectFromAsset(subAssets[i]);
                    Object.DestroyImmediate(subAssets[i], true);
                }
            }
        }

        private static void AddAnyStateTriggerTransition(
            AnimatorStateMachine stateMachine,
            AnimatorState destination,
            string triggerParam,
            bool requireAlive,
            float duration,
            bool canTransitionToSelf)
        {
            AnimatorStateTransition transition = stateMachine.AddAnyStateTransition(destination);
            transition.hasExitTime = false;
            transition.duration = duration;
            transition.canTransitionToSelf = canTransitionToSelf;
            transition.AddCondition(AnimatorConditionMode.If, 0f, triggerParam);
            if (requireAlive)
            {
                transition.AddCondition(AnimatorConditionMode.IfNot, 0f, CindakuAnimatorController.IsDeadParam);
            }
        }

        private static void AddExitToLocomotion(
            AnimatorState fromState,
            AnimatorState locomotionState,
            float exitTime,
            float duration)
        {
            AnimatorStateTransition transition = fromState.AddTransition(locomotionState);
            transition.hasExitTime = true;
            transition.exitTime = exitTime;
            transition.duration = duration;
        }

        private static float ComputeCombinedRendererHeight(GameObject root)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                return 0f;
            }

            Bounds combined = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                combined.Encapsulate(renderers[i].bounds);
            }

            return combined.size.y;
        }
    }
}
