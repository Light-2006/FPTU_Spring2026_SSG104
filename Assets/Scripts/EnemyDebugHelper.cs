using UnityEngine;

public class EnemyDebugHelper : MonoBehaviour
{
    [Header("References")]
    private SmartEnemyAI ai;
    private EnemyHealth health;
    [SerializeField] private GameObject attackHitbox;

    [Header("Debug Display")]
    [SerializeField] private bool showDebugInfo = true;
    [SerializeField] private Color gizmoColor = Color.red;

    private void Awake()
    {
        ai = GetComponent<SmartEnemyAI>();
        health = GetComponent<EnemyHealth>();
    }

    private void Start()
    {
        // ✅ KIỂM TRA SETUP
        Debug.Log("========== ENEMY DEBUG HELPER ==========");
        
        if (ai == null)
        {
            Debug.LogError("❌ SmartEnemyAI component NOT FOUND!");
        }
        else
        {
            Debug.Log("✅ SmartEnemyAI component found");
        }

        if (health == null)
        {
            Debug.LogError("❌ EnemyHealth component NOT FOUND!");
        }
        else
        {
            Debug.Log($"✅ EnemyHealth found - HP: {health.GetCurrentHealth()}/{health.maxHealth}");
        }

        if (attackHitbox == null)
        {
            Debug.LogError("❌ Attack Hitbox NOT ASSIGNED in Inspector!");
        }
        else
        {
            Debug.Log($"✅ Attack Hitbox assigned: {attackHitbox.name}");
            
            // Kiểm tra components của hitbox
            Collider2D hitboxCollider = attackHitbox.GetComponent<Collider2D>();
            if (hitboxCollider == null)
            {
                Debug.LogError("❌ Attack Hitbox missing Collider2D!");
            }
            else
            {
                Debug.Log($"✅ Hitbox has Collider2D: {hitboxCollider.GetType().Name}");
                Debug.Log($"   - IsTrigger: {hitboxCollider.isTrigger}");
            }

            EnemyAttackHitbox hitboxScript = attackHitbox.GetComponent<EnemyAttackHitbox>();
            if (hitboxScript == null)
            {
                Debug.LogError("❌ Attack Hitbox missing EnemyAttackHitbox script!");
            }
            else
            {
                Debug.Log("✅ EnemyAttackHitbox script found");
            }

            Debug.Log($"   - Initial active state: {attackHitbox.activeSelf}");
        }

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
        {
            Debug.LogError("❌ Player NOT FOUND! Make sure Player has 'Player' tag");
        }
        else
        {
            Debug.Log($"✅ Player found: {player.name}");
        }

        Debug.Log("========================================");
    }

    private void OnDrawGizmos()
    {
        if (!showDebugInfo) return;

        // Draw attack range
        Gizmos.color = new Color(1f, 0f, 0f, 0.3f);
        Gizmos.DrawWireSphere(transform.position, 1.5f); // attackRange default

        // Draw detection range
        Gizmos.color = new Color(1f, 1f, 0f, 0.2f);
        Gizmos.DrawWireSphere(transform.position, 8f); // detectionRange default
    }

    private void OnDrawGizmosSelected()
    {
        if (!showDebugInfo) return;

        // Draw more detailed info when selected
        Gizmos.color = Color.cyan;
        
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            // Draw line to player
            Gizmos.DrawLine(transform.position, player.transform.position);
            
            // Draw distance text would go here (can't draw text in Gizmos)
            float dist = Vector2.Distance(transform.position, player.transform.position);
            Debug.DrawLine(transform.position, player.transform.position, Color.green);
        }
    }

    // ✅ PUBLIC METHOD ĐỂ TEST ATTACK
    [ContextMenu("Force Test Attack")]
    public void ForceTestAttack()
    {
        if (attackHitbox == null)
        {
            Debug.LogError("❌ Cannot test attack - hitbox not assigned!");
            return;
        }

        Debug.Log("🧪 FORCING TEST ATTACK!");
        StartCoroutine(TestAttackSequence());
    }

    private System.Collections.IEnumerator TestAttackSequence()
    {
        Debug.Log("▶️ Test Attack: Starting...");
        
        // Enable hitbox
        attackHitbox.SetActive(true);
        Debug.Log("✅ Test Attack: Hitbox ENABLED");

        yield return new WaitForSeconds(0.5f);

        // Disable hitbox
        attackHitbox.SetActive(false);
        Debug.Log("✅ Test Attack: Hitbox DISABLED");
        
        Debug.Log("⏹️ Test Attack: Complete!");
    }
}