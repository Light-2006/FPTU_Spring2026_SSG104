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
            Debug.Log("Player is dashing - INVINCIBLE!");
            return false;
        }

        // ✅ CHECK PARRY - Miễn nhiễm hoàn toàn nếu đang parry
        if (playerAttack != null && playerAttack.IsParrying)
        {
            float reduction = playerAttack.GetParryDamageReduction();
            Debug.Log($"🛡️ PARRY! Damage Reduction: {reduction * 100}%");
            // Nếu reduction = 1 (100%), return false để không nhận damage
            // Nếu reduction < 1, sẽ xử lý ở TakeDamageFromEnemy
            return true; // Vẫn cho qua để tính toán damage reduction
        }

        if (playerState != null && (playerState.isAttack || Time.time - attackEndTime < attackIframeExtension))
        {
            Debug.Log("Player is attacking - INVINCIBLE!");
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

        // ✅ APPLY PARRY DAMAGE REDUCTION
        if (playerAttack != null && playerAttack.IsParrying)
        {
            float reduction = playerAttack.GetParryDamageReduction();
            finalDamage = Mathf.RoundToInt(contactDamage * (1f - reduction));
            
            if (reduction >= 1f)
            {
                Debug.Log("🛡️ PERFECT PARRY! No damage taken!");
                return; // Không nhận damage
            }
            else
            {
                Debug.Log($"🛡️ Parry reduced damage from {contactDamage} to {finalDamage} ({reduction * 100}% reduction)");
            }
        }

        if (finalDamage > 0)
        {
            Debug.Log("💥 Player taking " + finalDamage + " damage from: " + enemy.name);
            playerHealth.TakeDamage(finalDamage);
            lastDamageTime = Time.time;
        }
    }

    public void OnAttackEnd()
    {
        attackEndTime = Time.time;
    }
}