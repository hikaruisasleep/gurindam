using UnityEngine;

namespace Gurindam.Boss.Cindaku
{
    /// <summary>
    /// Phase 2: Perimeter feints + arena-crossing dashes, ending the 3rd dash at center arena with parryable Howl Pulse (US-M7).
    /// </summary>
    public sealed class MistStalkAttack : ICindakuAttack
    {
        private enum SubState
        {
            Feinting,
            DashAnticipation,
            Dashing,
            HowlAnticipation,
            HowlActive
        }

        private readonly MistStalkConfig config;
        private SubState subState;
        private int dashIndex;
        private int feintsRemaining;
        private float timer;
        private Vector3 dashStartPos;
        private Vector3 dashEndPos;
        private Quaternion dashRotation;

        public string AttackName => "MistStalk";

        public MistStalkAttack(MistStalkConfig config)
        {
            this.config = config;
        }

        public void Enter(CindakuAttackContext context)
        {
            dashIndex = 0;
            StartFeintSequence(context);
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
                case SubState.Feinting:
                    if (timer <= 0f)
                    {
                        if (feintsRemaining > 0)
                        {
                            feintsRemaining--;
                            SnapToRandomPerimeter(context);
                            timer = Mathf.Max(0.05f, config.feintInterval);
                        }
                        else
                        {
                            BeginDashAnticipation(context);
                        }
                    }
                    return false;

                case SubState.DashAnticipation:
                    if (timer <= 0f)
                    {
                        subState = SubState.Dashing;
                        timer = Mathf.Max(0.05f, config.dashData.activeDuration);
                    }
                    return false;

                case SubState.Dashing:
                {
                    float activeDur = Mathf.Max(0.05f, config.dashData.activeDuration);
                    float t = Mathf.Clamp01((activeDur - Mathf.Max(0f, timer)) / activeDur);
                    if (context.BossTransform != null)
                    {
                        context.BossTransform.position = Vector3.Lerp(dashStartPos, dashEndPos, t);
                    }

                    if (timer <= 0f)
                    {
                        dashIndex++;
                        if (dashIndex < Mathf.Max(1, config.dashes))
                        {
                            StartFeintSequence(context);
                        }
                        else
                        {
                            BeginHowlPulse(context);
                        }
                    }
                    return false;
                }

                case SubState.HowlAnticipation:
                    if (timer <= 0f)
                    {
                        subState = SubState.HowlActive;
                        timer = Mathf.Max(0.05f, config.howlOuterData.activeDuration);
                    }
                    return false;

                case SubState.HowlActive:
                    return timer <= 0f;
            }

            return true;
        }

        public void Cancel(CindakuAttackContext context)
        {
        }

        private void StartFeintSequence(CindakuAttackContext context)
        {
            subState = SubState.Feinting;
            feintsRemaining = context.RandomIntRange(1, 3);
            SnapToRandomPerimeter(context);
            timer = Mathf.Max(0.05f, config.feintInterval);
        }

        private void SnapToRandomPerimeter(CindakuAttackContext context)
        {
            Vector3 center = context.Arena.GetGroundPosition(context.Arena.ArenaCenter);
            float radius = context.Arena.CurrentArenaRadius;
            float angle = context.RandomFloatRange(0f, 360f);
            Vector3 offset = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * radius;

            dashStartPos = center + offset;
            dashEndPos = center - offset;
            Vector3 toCenter = (center - dashStartPos).normalized;
            dashRotation = toCenter.sqrMagnitude > 0.001f ? Quaternion.LookRotation(toCenter) : Quaternion.identity;

            if (context.BossTransform != null)
            {
                context.BossTransform.SetPositionAndRotation(dashStartPos, dashRotation);
            }
        }

        private void BeginDashAnticipation(CindakuAttackContext context)
        {
            subState = SubState.DashAnticipation;
            float anticipation = Mathf.Max(0.05f, config.dashAnticipation);
            timer = anticipation;

            Vector3 center = context.Arena.GetGroundPosition(context.Arena.ArenaCenter);
            float radius = context.Arena.CurrentArenaRadius;

            context.TelegraphSpawner.SpawnTelegraph(
                TelegraphShape.Line,
                center,
                dashRotation,
                new Vector3(2f, 1f, radius * 2f),
                anticipation,
                context.HitboxPrefabs.dashHitboxPrefab,
                config.dashData,
                context.BossObject);
        }

        private void BeginHowlPulse(CindakuAttackContext context)
        {
            subState = SubState.HowlAnticipation;
            float anticipation = Mathf.Max(0.05f, config.howlAnticipation);
            timer = anticipation;

            Vector3 center = context.Arena.GetGroundPosition(context.Arena.ArenaCenter);
            float radius = context.Arena.CurrentArenaRadius;

            if (context.BossTransform != null)
            {
                context.BossTransform.position = center;
            }

            context.TelegraphSpawner.SpawnTelegraph(
                TelegraphShape.Circle,
                center,
                Quaternion.identity,
                new Vector3(radius * 1.5f, 1f, radius * 1.5f),
                anticipation,
                context.HitboxPrefabs.howlPulseOuterRingPrefab,
                config.howlOuterData,
                context.BossObject,
                onParried: context.OnParried,
                parryLeadIn: anticipation);
        }
    }
}
