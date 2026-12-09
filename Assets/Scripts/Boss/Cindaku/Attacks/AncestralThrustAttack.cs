using UnityEngine;

namespace Gurindam.Boss.Cindaku
{
    /// <summary>
    /// Phase 1: Parryable straight-line lunge queued after Silek Harimau + Talisman Fan (US-M6).
    /// </summary>
    public sealed class AncestralThrustAttack : ICindakuAttack
    {
        private enum SubState
        {
            Anticipation,
            Lunging
        }

        private readonly AncestralThrustConfig config;
        private SubState subState;
        private float timer;
        private float lungeDuration;
        private Vector3 lungeStartPos;
        private Vector3 lungeEndPos;

        public string AttackName => "AncestralThrust";

        public AncestralThrustAttack(AncestralThrustConfig config)
        {
            this.config = config;
        }

        public void Enter(CindakuAttackContext context)
        {
            subState = SubState.Anticipation;
            float anticipation = Mathf.Max(0.05f, config.anticipation);
            lungeDuration = Mathf.Max(0.05f, config.hitboxData.activeDuration);
            timer = anticipation;

            Vector3 bossPos = context.BossTransform != null ? context.BossTransform.position : Vector3.zero;
            Quaternion fallbackRot = context.BossTransform != null ? context.BossTransform.rotation : Quaternion.identity;
            Quaternion facing = context.Arena.GetFacingToPlayer(bossPos, fallbackRot);

            if (context.BossTransform != null)
            {
                context.BossTransform.rotation = facing;
            }

            lungeStartPos = bossPos;
            lungeEndPos = context.Arena.ClampToFloor(bossPos + (facing * Vector3.forward) * config.lungeDistance);

            Vector3 groundPos = context.Arena.GetGroundPosition(bossPos);
            context.TelegraphSpawner.SpawnTelegraph(
                TelegraphShape.Line,
                groundPos + facing * Vector3.forward * 4f,
                facing,
                new Vector3(1.5f, 1f, 8f),
                anticipation,
                context.HitboxPrefabs.ancestralThrustPrefab ?? context.HitboxPrefabs.meleeHitboxPrefab,
                config.hitboxData,
                context.BossObject,
                onParried: context.OnParried,
                parryLeadIn: anticipation);
        }

        public bool Tick(float dt, CindakuAttackContext context)
        {
            if (dt <= 0f)
            {
                return false;
            }

            timer -= dt;

            if (subState == SubState.Anticipation)
            {
                if (timer <= 0f)
                {
                    subState = SubState.Lunging;
                    timer = lungeDuration;
                }
                return false;
            }

            float elapsed = lungeDuration - Mathf.Max(0f, timer);
            float t = lungeDuration > 0f ? Mathf.Clamp01(elapsed / lungeDuration) : 1f;
            if (context.BossTransform != null)
            {
                context.BossTransform.position = Vector3.Lerp(lungeStartPos, lungeEndPos, t);
            }

            return timer <= 0f;
        }

        public void Cancel(CindakuAttackContext context)
        {
        }
    }
}
