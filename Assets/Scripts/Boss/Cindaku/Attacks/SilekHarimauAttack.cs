using UnityEngine;

namespace Gurindam.Boss.Cindaku
{
    /// <summary>
    /// Phase 1: 2-3 chained directional crescent strikes with forward step motion (US-M6).
    /// </summary>
    public sealed class SilekHarimauAttack : ICindakuAttack
    {
        private enum SubState
        {
            Anticipation,
            Recovery
        }

        private readonly SilekHarimauConfig config;
        private SubState subState;
        private int strikeIndex;
        private float timer;
        private Quaternion currentFacing;

        public string AttackName => "SilekHarimau";

        public SilekHarimauAttack(SilekHarimauConfig config)
        {
            this.config = config;
        }

        public void Enter(CindakuAttackContext context)
        {
            strikeIndex = 0;
            BeginStrike(context);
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
                if (context.BossTransform != null)
                {
                    Vector3 forward = currentFacing * Vector3.forward;
                    context.BossTransform.Translate(forward * (config.stepForwardSpeed * 0.25f * dt), Space.World);
                }

                if (timer <= 0f)
                {
                    subState = SubState.Recovery;
                    timer = Mathf.Max(0.05f, config.recoveryBetweenHits);
                }
                return false;
            }

            if (timer <= 0f)
            {
                strikeIndex++;
                if (strikeIndex >= Mathf.Max(1, config.comboCount))
                {
                    return true;
                }
                BeginStrike(context);
            }

            return false;
        }

        public void Cancel(CindakuAttackContext context)
        {
            // Telegraphs and hitboxes are cancelled centrally by TelegraphHitboxSpawner.
        }

        private void BeginStrike(CindakuAttackContext context)
        {
            subState = SubState.Anticipation;
            timer = Mathf.Max(0.05f, config.anticipation);

            Vector3 bossPos = context.BossTransform != null ? context.BossTransform.position : Vector3.zero;
            Quaternion fallbackRot = context.BossTransform != null ? context.BossTransform.rotation : Quaternion.identity;
            currentFacing = context.Arena.GetFacingToPlayer(bossPos, fallbackRot);

            if (context.BossTransform != null)
            {
                context.BossTransform.rotation = currentFacing;
            }

            Vector3 groundPos = context.Arena.GetGroundPosition(bossPos);
            context.TelegraphSpawner.SpawnTelegraph(
                TelegraphShape.Crescent,
                groundPos + currentFacing * Vector3.forward * 1.5f,
                currentFacing,
                new Vector3(3f, 1f, 2f),
                config.anticipation,
                context.HitboxPrefabs.meleeHitboxPrefab,
                config.hitboxData,
                context.BossObject);
        }
    }
}
