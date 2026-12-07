using UnityEngine;

namespace Gurindam.Boss.Cindaku
{
    /// <summary>
    /// Phase 3: Concurrent ground-circle hazard and delayed (0.3s) linear dash.
    /// Every 3rd dash is a parryable body-slam after its anticipation timer completes (US-M8).
    /// </summary>
    public sealed class DualityComboAttack : ICindakuAttack
    {
        private enum SubState
        {
            WaitingDashDelay,
            DashAnticipation,
            BodyDashing,
            LinearDashActive
        }

        private readonly DualityComboConfig config;
        private SubState subState;
        private float timer;
        private int executionCount;
        private Vector3 bodyDashStart;
        private Vector3 bodyDashEnd;
        private Quaternion dashRotation;

        public string AttackName => "DualityCombo";
        public int ExecutionCount => executionCount;

        public DualityComboAttack(DualityComboConfig config)
        {
            this.config = config;
        }

        public void ResetCounter()
        {
            executionCount = 0;
        }

        public void Enter(CindakuAttackContext context)
        {
            subState = SubState.WaitingDashDelay;
            timer = Mathf.Max(0f, config.dashDelay);

            Vector3 targetPos = context.Arena.HasPlayer
                ? context.Arena.GetGroundPosition(context.Arena.PlayerPosition)
                : context.Arena.GetGroundPosition(context.BossTransform != null ? context.BossTransform.position : Vector3.zero);

            context.TelegraphSpawner.SpawnTelegraph(
                TelegraphShape.Circle,
                targetPos,
                Quaternion.identity,
                new Vector3(4f, 1f, 4f),
                Mathf.Max(0.05f, config.circleAnticipation),
                context.HitboxPrefabs.circleHazardPrefab,
                config.circleHazardData,
                context.BossObject);
        }

        public bool Tick(float dt, CindakuAttackContext context)
        {
            if (dt <= 0f)
            {
                return false;
            }

            timer -= dt;

            switch (subState)
            {
                case SubState.WaitingDashDelay:
                    if (timer <= 0f)
                    {
                        StartDash(context);
                    }
                    return false;

                case SubState.DashAnticipation:
                    if (timer <= 0f)
                    {
                        subState = SubState.BodyDashing;
                        timer = Mathf.Max(0.05f, config.linearDashData.activeDuration);
                    }
                    return false;

                case SubState.BodyDashing:
                {
                    float activeDur = Mathf.Max(0.05f, config.linearDashData.activeDuration);
                    float t = Mathf.Clamp01((activeDur - Mathf.Max(0f, timer)) / activeDur);
                    if (context.BossTransform != null)
                    {
                        context.BossTransform.position = Vector3.Lerp(bodyDashStart, bodyDashEnd, t);
                    }
                    return timer <= 0f;
                }

                case SubState.LinearDashActive:
                    return timer <= 0f;
            }

            return true;
        }

        public void Cancel(CindakuAttackContext context)
        {
        }

        private void StartDash(CindakuAttackContext context)
        {
            executionCount++;
            int nth = Mathf.Max(1, config.bodyDashEveryNth);
            bool isBodyDash = (executionCount % nth) == 0;
            float anticipation = Mathf.Max(0.05f, config.dashAnticipation);

            Vector3 bossPos = context.BossTransform != null ? context.BossTransform.position : Vector3.zero;
            Quaternion fallbackRot = context.BossTransform != null ? context.BossTransform.rotation : Quaternion.identity;
            dashRotation = context.Arena.GetFacingToPlayer(bossPos, fallbackRot);

            if (context.BossTransform != null)
            {
                context.BossTransform.rotation = dashRotation;
            }

            Vector3 dashForward = dashRotation * Vector3.forward;
            float minDashDistance = config.minDashDistance > 0f
                ? config.minDashDistance
                : DualityComboConfig.DefaultMinDashDistance;

            if (isBodyDash)
            {
                subState = SubState.DashAnticipation;
                timer = anticipation;

                BossHitboxData bodyDashData = config.linearDashData;
                bodyDashData.isParryable = true;
                bodyDashData.speed = 0f;

                float distanceToPlayer = 0f;
                if (context.Arena.HasPlayer)
                {
                    Vector3 toPlayer = context.Arena.PlayerPosition - bossPos;
                    toPlayer.y = 0f;
                    distanceToPlayer = toPlayer.magnitude;
                }

                float dashDistance = Mathf.Max(minDashDistance, distanceToPlayer);
                bodyDashStart = bossPos;
                bodyDashEnd = context.Arena.ClampToFloor(bossPos + dashForward * dashDistance);
                Vector3 midPos = context.Arena.GetGroundPosition((bodyDashStart + bodyDashEnd) * 0.5f);

                context.TelegraphSpawner.SpawnTelegraph(
                    TelegraphShape.Line,
                    midPos,
                    dashRotation,
                    new Vector3(2f, 1f, dashDistance),
                    anticipation,
                    context.HitboxPrefabs.linearDashPrefab,
                    bodyDashData,
                    context.BossObject,
                    onParried: context.OnParried,
                    parryLeadIn: anticipation);
            }
            else
            {
                subState = SubState.LinearDashActive;
                timer = anticipation + Mathf.Max(0.05f, config.linearDashData.activeDuration);

                context.TelegraphSpawner.SpawnTelegraph(
                    TelegraphShape.Line,
                    context.Arena.GetGroundPosition(bossPos + dashForward * (minDashDistance * 0.5f)),
                    dashRotation,
                    new Vector3(2f, 1f, minDashDistance),
                    anticipation,
                    context.HitboxPrefabs.linearDashPrefab,
                    config.linearDashData,
                    context.BossObject);
            }
        }
    }
}
