using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider))]
[RequireComponent(typeof(Rigidbody))]
public class HurtboxEnemy : MonoBehaviour
{
    [Header("Damage Stats")]
    public float damage = 10f;
    public float knockbackForce = 5f;
    public float lifetime = 2f;
    public float speed = 5f;

    [Header("Targeting")]
    [Tooltip("Which layers should this hurtbox damage? (Defaults to Player)")]
    public LayerMask targetMask;
    private Vector3 moveDirection;
    private GameObject attacker;
    private HashSet<IDamageable> hitTargets = new HashSet<IDamageable>();

    private void Awake()
    {
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb == null)
        {
            rb = gameObject.AddComponent<Rigidbody>();
        }
        rb.isKinematic = true;
        rb.useGravity = false;

        if (targetMask.value == 0)
        {
            targetMask = LayerMask.GetMask("Player");
        }
    }

    public void Initialize(GameObject attacker, Vector3 direction)
    {
        this.attacker = attacker;
        this.moveDirection = direction.normalized;

        Destroy(gameObject, lifetime);
    }

    void Update()
    {
        transform.Translate(Vector3.forward * speed * Time.deltaTime);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (attacker != null && (other.gameObject == attacker || other.transform.IsChildOf(attacker.transform)))
        {
            return;
        }

        if (((1 << other.gameObject.layer) & targetMask) != 0)
        {
            IDamageable damageable = other.GetComponentInParent<IDamageable>();

            if (damageable != null && !hitTargets.Contains(damageable))
            {
                hitTargets.Add(damageable);

                DamageInfo info = new DamageInfo
                {
                    damage = this.damage,
                    knockbackForce = this.knockbackForce,
                    hitDirection = this.moveDirection,
                    attacker = this.attacker
                };
                damageable.TakeDamage(info);
                Destroy(gameObject);
            }
        }
    }
}