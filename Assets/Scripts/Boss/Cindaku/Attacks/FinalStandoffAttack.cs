using UnityEngine;

namespace Gurindam.Boss.Cindaku
{
    /// <summary>
    /// Final Standoff (5% HP): 2.0s arena-covering slam with a parryable window right before impact (US-M8).
    /// Completes cleanly with a brief recovery so Cindaku can repeat the standoff if the player dodges instead of parrying.
    /// </summary>
    public sealed class FinalStandoffAttack : ICindakuAttack
    {
        private readonly FinalStandoffConfig config;
        private float remainingTime;

        public string AttackName => "FinalStandoff";

        public FinalStandoffAttack(FinalStandoffConfig config)
        {
            this.config = config;
        }

        public void Enter(CindakuAttackContext context)
        {
            Vector3 center = context.Arena.GetGroundPosition(context.Arena.ArenaCenter);
            if (context.BossTransform != null)
            {
                context.BossTransform.position = center;
            }

            float windup = Mathf.Max(0.1f, config.slamWindup);
            float active = Mathf.Max(0.05f, config.finalSlamData.activeDuration);
            float recovery = Mathf.Max(0f, config.postSlamRecovery);
            float radius = context.Arena.FinalStandoffRadius;

            remainingTime = windup + active + recovery;

            context.TelegraphSpawner.SpawnTelegraph(
                TelegraphShape.Circle,
                center,
                Quaternion.identity,
                new Vector3(radius * 2f, 1f, radius * 2f),
                windup,
                context.HitboxPrefabs.finalSlamPrefab,
                config.finalSlamData,
                context.BossObject,
                onParried: context.OnParried,
                parryLeadIn: config.parryLeadIn);
        }

        public bool Tick(float dt, CindakuAttackContext context)
        {
            if (dt <= 0f)
            {
                return false;
            }

            remainingTime -= dt;
            return remainingTime <= 0f;
        }

        public void Cancel(CindakuAttackContext context)
        {
        }
    }
}
