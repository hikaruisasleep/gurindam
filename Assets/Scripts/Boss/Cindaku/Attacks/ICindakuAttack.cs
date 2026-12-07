namespace Gurindam.Boss.Cindaku
{
    /// <summary>
    /// Contract for deterministic, cancellable Cindaku attack modules.
    /// </summary>
    public interface ICindakuAttack
    {
        string AttackName { get; }
        void Enter(CindakuAttackContext context);

        /// <summary>
        /// Advances the attack by dt seconds. Returns true when finished.
        /// </summary>
        bool Tick(float dt, CindakuAttackContext context);

        /// <summary>
        /// Immediately cleans up any spawned markers, phantoms, or transient state.
        /// </summary>
        void Cancel(CindakuAttackContext context);
    }
}
