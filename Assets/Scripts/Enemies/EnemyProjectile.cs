using UnityEngine;

namespace Gurindam.Enemies
{
    /// <summary>
    /// Simple forward-moving projectile fired by <see cref="EnemyRanged"/>.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    [RequireComponent(typeof(Rigidbody))]
    public class EnemyProjectile : MonoBehaviour
    {
        [SerializeField] private float speed = 11f;
        [SerializeField] private float damage = 10f;
        [SerializeField] private float knockbackForce = 4f;
        [SerializeField] private float lifetime = 4f;
        [SerializeField] private LayerMask obstacleMask;

        private Vector3 moveDirection = Vector3.forward;
        private GameObject owner;
        private bool initialized;
        private bool consumed;

        private void Awake()
        {
            Rigidbody rb = GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = true;
                rb.useGravity = false;
            }

            Collider col = GetComponent<Collider>();
            if (col != null)
            {
                col.isTrigger = true;
            }
        }

        public void Initialize(GameObject shooter, Vector3 direction, float overrideDamage = -1f, float overrideSpeed = -1f)
        {
            owner = shooter;
            direction.y = 0f;
            moveDirection = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.forward;

            if (overrideDamage > 0f) damage = overrideDamage;
            if (overrideSpeed > 0f) speed = overrideSpeed;

            transform.rotation = Quaternion.LookRotation(moveDirection);
            initialized = true;
            if (Application.isPlaying)
            {
                Destroy(gameObject, lifetime);
            }
        }

        private void Update()
        {
            if (!initialized)
            {
                moveDirection = transform.forward;
                initialized = true;
            }

            transform.position += moveDirection * (speed * Time.deltaTime);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (consumed || other == null) return;
            if (owner != null && (other.gameObject == owner || other.transform.IsChildOf(owner.transform)))
            {
                return;
            }

            if (other.CompareTag("Player") || other.GetComponentInParent<Player>() != null)
            {
                IDamageable damageable = other.GetComponentInParent<IDamageable>();
                if (damageable != null)
                {
                    damageable.TakeDamage(new DamageInfo
                    {
                        damage = damage,
                        knockbackForce = knockbackForce,
                        hitDirection = moveDirection,
                        attacker = owner != null ? owner : gameObject
                    });
                }

                consumed = true;
                Collider col = GetComponent<Collider>();
                if (col != null) col.enabled = false;
                Destroy(gameObject);
                return;
            }

            if (obstacleMask.value != 0 && ((1 << other.gameObject.layer) & obstacleMask.value) != 0)
            {
                consumed = true;
                Collider col = GetComponent<Collider>();
                if (col != null) col.enabled = false;
                Destroy(gameObject);
            }
        }
    }
}
