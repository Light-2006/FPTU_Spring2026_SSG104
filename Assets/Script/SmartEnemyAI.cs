using UnityEngine;
using System.Collections;

public class SmartEnemyAI : MonoBehaviour
{
    [Header("References")]
    private Rigidbody2D rb;
    private Animator animator;
    private EnemyHealth health;
    private Transform player;
    [SerializeField] private GameObject attackHitbox;
    [SerializeField] private Transform groundCheck;
    [SerializeField] private Transform wallCheck;
    [SerializeField] private LayerMask groundLayer;

    [Header("Detection")]
    [SerializeField] private float detectionRange = 8f;
    [SerializeField] private float attackRange = 1.5f;
    [SerializeField] private float losePlayerRange = 12f;

    [Header("Movement")]
    [SerializeField] private float patrolSpeed = 2f;
    [SerializeField] private float chaseSpeed = 4f;
    [SerializeField] private float retreatSpeed = 3f;
    [SerializeField] private float patrolWaitTime = 2f;
    [SerializeField] private float maxPatrolDistance = 5f;

    [Header("Combat")]
    [SerializeField] private float attackCooldown = 1.5f;
    [SerializeField] private float attackDuration = 0.5f;
    [SerializeField] private int attackDamage = 15; // ✅ Sẽ được sử dụng
    [SerializeField] private float lowHealthThreshold = 0.3f;
    [SerializeField] private float safeDistance = 3f;

    [Header("AI Behavior")]
    [SerializeField] private float keepDistanceRange = 2f;
    [SerializeField] private float aggressiveHealthThreshold = 0.7f;
    [SerializeField] private float returnToSpawnDistance = 15f;

    // State Machine
    private enum EnemyState
    {
        Idle,
        Patrol,
        Chase,
        Attack,
        Retreat,
        KeepDistance,
        ReturnToSpawn
    }

    private EnemyState currentState = EnemyState.Idle;
    private Vector3 spawnPosition;
    private Vector3 patrolTarget;
    private float lastAttackTime = -999f;
    private float stateTimer = 0f;
    private bool isFacingRight = true;
    private bool isAttacking = false;
    private float currentSpeed;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        health = GetComponent<EnemyHealth>();
        player = GameObject.FindGameObjectWithTag("Player")?.transform;
    }

    void Start()
    {
        spawnPosition = transform.position;
        SetNewPatrolTarget();
        
        if (attackHitbox != null)
        {
            attackHitbox.SetActive(false);
            
            // ✅ THIẾT LẬP DAMAGE CHO HITBOX
            EnemyAttackHitbox hitboxScript = attackHitbox.GetComponent<EnemyAttackHitbox>();
            if (hitboxScript != null)
            {
                hitboxScript.SetDamage(attackDamage);
            }
        }
            
        ChangeState(EnemyState.Idle);
    }

    void Update()
    {
        if (player == null) return;

        stateTimer += Time.deltaTime;
        
        // State machine logic
        switch (currentState)
        {
            case EnemyState.Idle:
                HandleIdleState();
                break;
            case EnemyState.Patrol:
                HandlePatrolState();
                break;
            case EnemyState.Chase:
                HandleChaseState();
                break;
            case EnemyState.Attack:
                HandleAttackState();
                break;
            case EnemyState.Retreat:
                HandleRetreatState();
                break;
            case EnemyState.KeepDistance:
                HandleKeepDistanceState();
                break;
            case EnemyState.ReturnToSpawn:
                HandleReturnToSpawnState();
                break;
        }

        UpdateAnimation();
    }

    void FixedUpdate()
    {
        if (!isAttacking && currentState != EnemyState.Idle)
        {
            rb.linearVelocity = new Vector2(currentSpeed * (isFacingRight ? 1 : -1), rb.linearVelocity.y);
        }
    }

    // ==================== STATE HANDLERS ====================

    void HandleIdleState()
    {
        currentSpeed = 0;
        
        if (stateTimer >= patrolWaitTime)
        {
            float distToPlayer = Vector2.Distance(transform.position, player.position);
            
            if (distToPlayer <= detectionRange)
            {
                ChangeState(EnemyState.Chase);
            }
            else
            {
                ChangeState(EnemyState.Patrol);
            }
        }
    }

    void HandlePatrolState()
    {
        float distToPatrolTarget = Mathf.Abs(transform.position.x - patrolTarget.x);
        float distToPlayer = Vector2.Distance(transform.position, player.position);
        float distToSpawn = Vector2.Distance(transform.position, spawnPosition);

        if (distToPlayer <= detectionRange)
        {
            ChangeState(EnemyState.Chase);
            return;
        }

        if (distToSpawn > maxPatrolDistance)
        {
            ChangeState(EnemyState.ReturnToSpawn);
            return;
        }

        if (distToPatrolTarget < 0.5f)
        {
            SetNewPatrolTarget();
            ChangeState(EnemyState.Idle);
            return;
        }

        if (IsWallAhead() || !IsGroundAhead())
        {
            SetNewPatrolTarget();
            Flip();
        }

        currentSpeed = patrolSpeed;
        FaceTarget(patrolTarget.x);
    }

    void HandleChaseState()
    {
        float distToPlayer = Vector2.Distance(transform.position, player.position);
        float distToSpawn = Vector2.Distance(transform.position, spawnPosition);
        float healthPercent = (float)health.GetCurrentHealth() / health.maxHealth;
        float playerHealthPercent = GetPlayerHealthPercent();

        if (distToSpawn > returnToSpawnDistance)
        {
            ChangeState(EnemyState.ReturnToSpawn);
            return;
        }

        if (distToPlayer > losePlayerRange)
        {
            ChangeState(EnemyState.ReturnToSpawn);
            return;
        }

        if (healthPercent < lowHealthThreshold)
        {
            ChangeState(EnemyState.Retreat);
            return;
        }

        if (distToPlayer <= attackRange && Time.time - lastAttackTime >= attackCooldown)
        {
            ChangeState(EnemyState.Attack);
            return;
        }

        if (playerHealthPercent < aggressiveHealthThreshold)
        {
            currentSpeed = chaseSpeed * 1.2f;
            FaceTarget(player.position.x);
        }
        else if (distToPlayer < keepDistanceRange && distToPlayer > attackRange)
        {
            ChangeState(EnemyState.KeepDistance);
            return;
        }
        else
        {
            currentSpeed = chaseSpeed;
            FaceTarget(player.position.x);
        }

        if (IsWallAhead() || !IsGroundAhead())
        {
            currentSpeed = 0;
        }
    }

    void HandleAttackState()
    {
        currentSpeed = 0;
        
        if (!isAttacking)
        {
            StartCoroutine(PerformAttack());
        }
    }

    void HandleRetreatState()
    {
        float distToPlayer = Vector2.Distance(transform.position, player.position);
        float healthPercent = (float)health.GetCurrentHealth() / health.maxHealth;

        if (healthPercent > lowHealthThreshold + 0.1f)
        {
            ChangeState(EnemyState.Chase);
            return;
        }

        if (distToPlayer >= safeDistance)
        {
            ChangeState(EnemyState.KeepDistance);
            return;
        }

        currentSpeed = retreatSpeed;
        FaceAwayFromTarget(player.position.x);

        if (IsWallAhead() || !IsGroundAhead())
        {
            Flip();
        }
    }

    void HandleKeepDistanceState()
    {
        float distToPlayer = Vector2.Distance(transform.position, player.position);
        float healthPercent = (float)health.GetCurrentHealth() / health.maxHealth;

        if (healthPercent < lowHealthThreshold)
        {
            ChangeState(EnemyState.Retreat);
            return;
        }

        if (distToPlayer > keepDistanceRange + 1f)
        {
            ChangeState(EnemyState.Chase);
            return;
        }

        if (distToPlayer <= attackRange && Time.time - lastAttackTime >= attackCooldown)
        {
            ChangeState(EnemyState.Attack);
            return;
        }

        if (distToPlayer < keepDistanceRange)
        {
            currentSpeed = patrolSpeed;
            FaceAwayFromTarget(player.position.x);
        }
        else
        {
            currentSpeed = 0;
            FaceTarget(player.position.x);
        }
    }

    void HandleReturnToSpawnState()
    {
        float distToSpawn = Vector2.Distance(transform.position, spawnPosition);
        float distToPlayer = Vector2.Distance(transform.position, player.position);

        if (distToSpawn < 0.5f)
        {
            ChangeState(EnemyState.Idle);
            return;
        }

        if (distToPlayer <= detectionRange && distToSpawn < returnToSpawnDistance * 0.7f)
        {
            ChangeState(EnemyState.Chase);
            return;
        }

        currentSpeed = patrolSpeed;
        FaceTarget(spawnPosition.x);

        if (IsWallAhead() || !IsGroundAhead())
        {
            if (stateTimer > 2f)
            {
                transform.position = spawnPosition;
                ChangeState(EnemyState.Idle);
            }
            else
            {
                Flip();
            }
        }
    }

    // ==================== COMBAT ====================

    IEnumerator PerformAttack()
    {
        isAttacking = true;
        lastAttackTime = Time.time;
        currentSpeed = 0;

        FaceTarget(player.position.x);

        if (animator != null)
        {
            animator.SetTrigger("Attack");
        }

        yield return new WaitForSeconds(0.2f);

        if (attackHitbox != null)
            attackHitbox.SetActive(true);

        yield return new WaitForSeconds(attackDuration);

        if (attackHitbox != null)
            attackHitbox.SetActive(false);

        isAttacking = false;

        float distToPlayer = Vector2.Distance(transform.position, player.position);
        if (distToPlayer <= detectionRange)
        {
            ChangeState(EnemyState.Chase);
        }
        else
        {
            ChangeState(EnemyState.Idle);
        }
    }

    // ==================== HELPER FUNCTIONS ====================

    void ChangeState(EnemyState newState)
    {
        if (currentState == newState) return;

        currentState = newState;
        stateTimer = 0f;

        switch (newState)
        {
            case EnemyState.Idle:
                currentSpeed = 0;
                break;
            case EnemyState.Patrol:
                SetNewPatrolTarget();
                break;
        }
    }

    void SetNewPatrolTarget()
    {
        float randomOffset = Random.Range(-maxPatrolDistance, maxPatrolDistance);
        patrolTarget = new Vector3(spawnPosition.x + randomOffset, transform.position.y, transform.position.z);
        FaceTarget(patrolTarget.x);
    }

    void FaceTarget(float targetX)
    {
        if (targetX > transform.position.x && !isFacingRight)
        {
            Flip();
        }
        else if (targetX < transform.position.x && isFacingRight)
        {
            Flip();
        }
    }

    void FaceAwayFromTarget(float targetX)
    {
        if (targetX > transform.position.x && isFacingRight)
        {
            Flip();
        }
        else if (targetX < transform.position.x && !isFacingRight)
        {
            Flip();
        }
    }

    void Flip()
    {
        isFacingRight = !isFacingRight;
        Vector3 scale = transform.localScale;
        scale.x *= -1;
        transform.localScale = scale;
    }

    bool IsWallAhead()
    {
        if (wallCheck == null) return false;
        
        Vector2 direction = isFacingRight ? Vector2.right : Vector2.left;
        RaycastHit2D hit = Physics2D.Raycast(wallCheck.position, direction, 0.5f, groundLayer);
        return hit.collider != null;
    }

    bool IsGroundAhead()
    {
        if (groundCheck == null) return true;
        
        Vector2 checkPos = (Vector2)groundCheck.position + (isFacingRight ? Vector2.right : Vector2.left) * 0.5f;
        return Physics2D.OverlapCircle(checkPos, 0.2f, groundLayer);
    }

    float GetPlayerHealthPercent()
    {
        if (player == null) return 1f;
        
        PlayerHealth playerHealth = player.GetComponent<PlayerHealth>();
        if (playerHealth == null) return 1f;
        
        return (float)playerHealth.GetCurrentHealth() / playerHealth.maxHealth;
    }

    void UpdateAnimation()
    {
        if (animator == null) return;
        
        bool isMoving = Mathf.Abs(currentSpeed) > 0.1f;
        animator.SetBool("isMoving", isMoving);
        animator.SetBool("isAttacking", isAttacking);
    }

    // ==================== GIZMOS ====================

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);

        Gizmos.color = Color.blue;
        Gizmos.DrawWireSphere(transform.position, losePlayerRange);

        if (Application.isPlaying)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(spawnPosition, 0.5f);
            Gizmos.DrawWireSphere(spawnPosition, maxPatrolDistance);
        }
    }
}