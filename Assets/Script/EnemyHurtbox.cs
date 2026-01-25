using UnityEngine;

public class EnemyHurtbox : MonoBehaviour
{
    private EnemyHealth health;

    void Awake()
    {
        health = GetComponentInParent<EnemyHealth>();
    }

    public void TakeDamage(int damage)
    {
        health.TakeDamage(damage);
    }
}
