using UnityEngine;

public class EnemyAttackHitbox : MonoBehaviour
{
    [SerializeField] private int damage = 15;

    public void SetDamage(int newDamage)
    {
        damage = newDamage;
    }

    void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            PlayerHealth playerHealth = collision.GetComponent<PlayerHealth>();
            if (playerHealth != null)
            {
                playerHealth.TakeDamage(damage);
                
                SmartEnemyAI ai = GetComponentInParent<SmartEnemyAI>();
                if (ai != null)
                {
                    ai.OnSuccessfulHit();
                }
            }
        }
    }

    void OnDrawGizmos()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col != null)
        {
            Gizmos.color = gameObject.activeInHierarchy ? 
                new Color(1f, 0f, 0f, 0.7f) : 
                new Color(1f, 0.5f, 0f, 0.3f);
            
            Gizmos.DrawWireCube(col.bounds.center, col.bounds.size);
            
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
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(col.bounds.center, col.bounds.size);
        }
    }
}
