using UnityEngine;
public struct DamageInfo
{
    public float damage;
    public float knockbackForce;
    public Vector3 hitDirection;
    public GameObject attacker;
    public bool isCritical;
    public float stunDuration;
    public float slowDuration;
    public float slowMultiplier;
    public bool isRanged;
}
public interface IDamageable
{
    void TakeDamage(DamageInfo damageInfo);
}