using UnityEngine;

public class AttackHitbox : MonoBehaviour
{
    public int baseDamage = 20;
    private PlayerAttack playerAttack;

    void Awake()
    {
        playerAttack = GetComponentInParent<PlayerAttack>();
    }

    void OnDrawGizmos()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireCube(col.bounds.center, col.bounds.size);
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!collision.CompareTag("Enemy"))
        {
            return;
        }

        int finalDamage = baseDamage;
        if (playerAttack != null)
        {
            float multiplier = playerAttack.GetComboDamageMultiplier();
            finalDamage = Mathf.RoundToInt(baseDamage * multiplier);
        }

        if (collision.TryGetComponent<EnemyHurtbox>(out var hurtbox))
        {
            hurtbox.TakeDamage(finalDamage);
            return;
        }

        if (collision.TryGetComponent<IDamageable>(out var target))
        {
            target.TakeDamage(finalDamage);
        }
    }
}