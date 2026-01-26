using UnityEngine;

public class EnemyAttackHitbox : MonoBehaviour
{
    [SerializeField] private int damage = 15;
    [SerializeField] private bool showDebugLogs = true;

    private void OnEnable()
    {
        if (showDebugLogs)
        {
            Debug.Log($"🔥 {gameObject.name} - Hitbox ENABLED (Damage: {damage})");
        }
    }

    private void OnDisable()
    {
        if (showDebugLogs)
        {
            Debug.Log($"🛑 {gameObject.name} - Hitbox DISABLED");
        }
    }

    // ✅ Method để SmartEnemyAI set damage động
    public void SetDamage(int newDamage)
    {
        damage = newDamage;
        if (showDebugLogs)
        {
            Debug.Log($"⚙️ {gameObject.name} - Damage set to: {damage}");
        }
    }

    void OnTriggerEnter2D(Collider2D collision)
    {
        if (showDebugLogs)
        {
            Debug.Log($"💥 {gameObject.name} - Collision detected with: {collision.gameObject.name} (Tag: {collision.tag})");
        }

        if (collision.CompareTag("Player"))
        {
            PlayerHealth playerHealth = collision.GetComponent<PlayerHealth>();
            if (playerHealth != null)
            {
                playerHealth.TakeDamage(damage);
                Debug.Log($"✅ HIT PLAYER! Dealt {damage} damage to {collision.gameObject.name}");
                
                // ✅ Thông báo cho AI về successful hit
                SmartEnemyAI ai = GetComponentInParent<SmartEnemyAI>();
                if (ai != null)
                {
                    ai.OnSuccessfulHit();
                    if (showDebugLogs)
                    {
                        Debug.Log("📊 Notified AI about successful hit");
                    }
                }
            }
            else
            {
                Debug.LogWarning($"⚠️ Player collision detected but PlayerHealth component not found on {collision.gameObject.name}");
            }
        }
        else
        {
            if (showDebugLogs)
            {
                Debug.Log($"❌ Not a player - ignoring collision with {collision.gameObject.name}");
            }
        }
    }

    void OnDrawGizmos()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col != null)
        {
            // Red when active, orange when inactive
            Gizmos.color = gameObject.activeInHierarchy ? 
                new Color(1f, 0f, 0f, 0.7f) : 
                new Color(1f, 0.5f, 0f, 0.3f);
            
            Gizmos.DrawWireCube(col.bounds.center, col.bounds.size);
            
            // Draw filled cube when active
            if (gameObject.activeInHierarchy)
            {
                Gizmos.color = new Color(1f, 0f, 0f, 0.2f);
                Gizmos.DrawCube(col.bounds.center, col.bounds.size);
            }
        }
    }

    void OnDrawGizmosSelected()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col != null)
        {
            // Highlight when selected
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(col.bounds.center, col.bounds.size);
        }
    }
}