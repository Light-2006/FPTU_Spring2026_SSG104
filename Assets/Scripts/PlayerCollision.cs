using UnityEngine;

public class PlayerCollision : MonoBehaviour
{
    private PlayerHealth playerHealth;
    private PlayerState playerState;
    private PlayerController playerController;
    private PlayerAttack playerAttack;
    
    [SerializeField] private int contactDamage = 20;
    [SerializeField] private float damageInvincibilityTime = 0.5f;
    [SerializeField] private float attackIframeExtension = 0.2f;
    
    private float lastDamageTime = -999f;
    private float attackEndTime = -999f;

    private void Awake()
    {
        playerHealth = GetComponent<PlayerHealth>();
        playerState = GetComponent<PlayerState>();
        playerController = GetComponent<PlayerController>();
        playerAttack = GetComponent<PlayerAttack>();
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!CanTakeDamage(collision))
            return;

        TakeDamageFromEnemy(collision.gameObject);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (!CanTakeDamage(collision.collider))
            return;

        TakeDamageFromEnemy(collision.gameObject);
    }

    private bool CanTakeDamage(Collider2D collision)
    {
        if (Time.time - lastDamageTime < damageInvincibilityTime)
        {
            return false;
        }

        if (collision.GetComponent<AttackHitbox>() != null)
        {
            return false;
        }

        if (playerController != null && playerController.IsDashing)
        {
            return false;
        }

        if (playerAttack != null && playerAttack.IsParrying)
        {
            return true;
        }

        if (playerState != null && (playerState.isAttack || Time.time - attackEndTime < attackIframeExtension))
        {
            return false;
        }

        if (!collision.CompareTag("Enemy"))
        {
            return false;
        }

        if (collision.GetComponent<EnemyHurtbox>() != null)
        {
            return false;
        }

        return true;
    }

    private void TakeDamageFromEnemy(GameObject enemy)
    {
        int finalDamage = contactDamage;

        if (playerAttack != null && playerAttack.IsParrying)
        {
            float reduction = playerAttack.GetParryDamageReduction();
            finalDamage = Mathf.RoundToInt(contactDamage * (1f - reduction));
            
            if (reduction >= 1f)
            {
                return;
            }
        }

        if (finalDamage > 0)
        {
            playerHealth.TakeDamage(finalDamage);
            lastDamageTime = Time.time;
        }
    }

    public void OnAttackEnd()
    {
        attackEndTime = Time.time;
    }
}