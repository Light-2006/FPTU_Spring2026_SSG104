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
    [SerializeField] private float visionAngle = 120f;
    [SerializeField] private bool requireLineOfSight = true;

    [Header("Movement")]
    [SerializeField] private float patrolSpeed = 2f;
    [SerializeField] private float chaseSpeed = 4f;
    [SerializeField] private float retreatSpeed = 3f;
    [SerializeField] private float rushSpeed = 7f;
    [SerializeField] private float rushDuration = 0.5f;
    [SerializeField] private float patrolWaitTime = 2f;
    [SerializeField] private float maxPatrolDistance = 5f;

    [Header("Combat")]
    [SerializeField] private float attackCooldown = 1.5f;
    [SerializeField] private float attackDuration = 0.5f;
    [SerializeField] private float attackWindupTime = 0.2f;
    [SerializeField] private float attackActiveTime = 0.3f;
    [SerializeField] private int attackDamage = 15;
    [SerializeField] private float lowHealthThreshold = 0.3f;
    [SerializeField] private float safeDistance = 3f;
    [SerializeField] private float comboAttackChance = 0.3f;
    [SerializeField] private int maxComboAttacks = 3;
    [SerializeField] private float attackLungeDistance = 1f;

    [Header("AI Behavior")]
    [SerializeField] private float keepDistanceRange = 2f;
    [SerializeField] private float aggressiveHealthThreshold = 0.7f;
    [SerializeField] private float returnToSpawnDistance = 15f;
    [SerializeField] private float reactionTime = 0.2f;
    [SerializeField] private float predictPlayerMovement = 0.3f;

    [Header("Advanced Tactics")]
    [SerializeField] private bool canDodge = true;
    [SerializeField] private float dodgeChance = 0.4f;
    [SerializeField] private float dodgeDistance = 2f;
    [SerializeField] private float dodgeCooldown = 3f;
    [SerializeField] private bool canCircleStrafe = true;
    [SerializeField] private float circleDistance = 3f;
    [SerializeField] private bool canFeint = true;
    [SerializeField] private float feintChance = 0.25f;

    // State Machine
    private enum EnemyState
    {
        Idle,
        Patrol,
        Chase,
        Attack,
        Retreat,
        KeepDistance,
        ReturnToSpawn,
        Dodge,
        CircleStrafe,
        Stunned,
        Rush
    }

    private EnemyState currentState = EnemyState.Idle;
    private EnemyState previousState = EnemyState.Idle;
    private Vector3 spawnPosition;
    private Vector3 patrolTarget;
    private float lastAttackTime = -999f;
    private float lastDodgeTime = -999f;
    private float stateTimer = 0f;
    private bool isFacingRight = true;
    private bool isAttacking = false;
    private float currentSpeed;
    private bool hasDetectedPlayer = false;

    // Advanced AI variables
    private Vector3 lastPlayerPosition;
    private Vector3 predictedPlayerPosition;
    private float reactionTimer = 0f;
    private int currentComboCount = 0;
    private bool isFeinting = false;
    private float circleDirection = 1f;
    private float stunDuration = 0f;

    // Memory & Learning
    private int timesHitByPlayer = 0;
    private int successfulHits = 0;
    private float playerAttackPattern = 0f;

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
            EnemyAttackHitbox hitboxScript = attackHitbox.GetComponent<EnemyAttackHitbox>();
            if (hitboxScript != null)
            {
                hitboxScript.SetDamage(attackDamage);
            }
        }
        else
        {
            Debug.LogError("⚠️ ATTACK HITBOX NOT ASSIGNED IN INSPECTOR!");
        }
            
        ChangeState(EnemyState.Idle);
        circleDirection = Random.value > 0.5f ? 1f : -1f;
        
        Debug.Log("✅ SmartEnemyAI initialized successfully");
    }

    void Update()
    {
        if (player == null)
        {
            Debug.LogWarning("⚠️ Player is NULL!");
            return;
        }

        stateTimer += Time.deltaTime;
        reactionTimer += Time.deltaTime;

        // Update predicted player position
        if (reactionTimer >= reactionTime)
        {
            UpdatePlayerPrediction();
            reactionTimer = 0f;
        }

        // Handle stun state
        if (currentState == EnemyState.Stunned)
        {
            stunDuration -= Time.deltaTime;
            if (stunDuration <= 0)
            {
                ChangeState(EnemyState.Chase);
            }
            return;
        }

        // Check for dodge opportunity
        if (canDodge && ShouldDodge())
        {
            ChangeState(EnemyState.Dodge);
        }
        
        // State machine logic
        switch (currentState)
        {
            case EnemyState.Idle:
                HandleIdleState();
                break;
            case EnemyState.Patrol:
                HandlePatrolState();
                break;
            case EnemyState.Rush:
                HandleRushState();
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
            case EnemyState.Dodge:
                HandleDodgeState();
                break;
            case EnemyState.CircleStrafe:
                HandleCircleStrafeState();
                break;
        }

        UpdateAnimation();
    }

    void FixedUpdate()
    {
        // ✅ FIX: Chỉ áp dụng velocity khi KHÔNG attack và KHÔNG stunned
        if (!isAttacking && currentState != EnemyState.Idle && currentState != EnemyState.Stunned && currentState != EnemyState.Attack)
        {
            rb.linearVelocity = new Vector2(currentSpeed * (isFacingRight ? 1 : -1), rb.linearVelocity.y);
        }
        else if (isAttacking || currentState == EnemyState.Attack)
        {
            // Dừng hẳn khi attack
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
        }
    }

    // ==================== PLAYER PREDICTION ====================

    void UpdatePlayerPrediction()
    {
        if (player == null) return;

        Vector3 playerVelocity = (player.position - lastPlayerPosition) / Time.deltaTime;
        predictedPlayerPosition = player.position + playerVelocity * predictPlayerMovement;
        lastPlayerPosition = player.position;

        // Detect player attack pattern
        PlayerState playerState = player.GetComponent<PlayerState>();
        if (playerState != null && playerState.isAttack)
        {
            playerAttackPattern += Time.deltaTime;
        }
        else
        {
            playerAttackPattern = Mathf.Max(0, playerAttackPattern - Time.deltaTime * 0.5f);
        }
    }

    bool CanSeePlayer()
    {
        if (player == null) return false;
        
        if (!requireLineOfSight) return true;

        Vector2 directionToPlayer = (player.position - transform.position).normalized;
        Vector2 facingDirection = isFacingRight ? Vector2.right : Vector2.left;

        // Check angle
        float angle = Vector2.Angle(facingDirection, directionToPlayer);
        if (angle > visionAngle / 2f) return false;

        // Check line of sight
        RaycastHit2D hit = Physics2D.Raycast(transform.position, directionToPlayer, detectionRange, groundLayer);
        return hit.collider == null || hit.collider.CompareTag("Player");
    }

    // ==================== DODGE SYSTEM ====================

    bool ShouldDodge()
    {
        if (Time.time - lastDodgeTime < dodgeCooldown) return false;
        if (isAttacking) return false;

        PlayerState playerState = player?.GetComponent<PlayerState>();
        if (playerState == null) return false;

        if (playerState.isAttack && Random.value < dodgeChance)
        {
            float distToPlayer = Vector2.Distance(transform.position, player.position);
            return distToPlayer < attackRange * 2f;
        }

        return false;
    }

    void HandleDodgeState()
    {
        if (stateTimer < 0.3f)
        {
            currentSpeed = -retreatSpeed * 1.5f;
        }
        else
        {
            lastDodgeTime = Time.time;
            
            float distToPlayer = Vector2.Distance(transform.position, player.position);
            if (distToPlayer <= attackRange * 1.5f && Time.time - lastAttackTime >= attackCooldown)
            {
                ChangeState(EnemyState.Attack);
            }
            else
            {
                ChangeState(EnemyState.Chase);
            }
        }
    }

    // ==================== CIRCLE STRAFE ====================

    void HandleCircleStrafeState()
    {
        float distToPlayer = Vector2.Distance(transform.position, player.position);

        if (distToPlayer > circleDistance + 2f || distToPlayer < attackRange)
        {
            ChangeState(EnemyState.Chase);
            return;
        }

        if (distToPlayer <= attackRange && Time.time - lastAttackTime >= attackCooldown)
        {
            ChangeState(EnemyState.Attack);
            return;
        }

        // Move in circle around player
        Vector2 toPlayer = (player.position - transform.position).normalized;
        Vector2 perpendicular = new Vector2(-toPlayer.y, toPlayer.x) * circleDirection;
        
        currentSpeed = chaseSpeed * 0.8f;
        FaceTarget(player.position.x);

        if (IsWallAhead() || !IsGroundAhead())
        {
            circleDirection *= -1;
        }

        if (stateTimer > 3f && Random.value < 0.3f)
        {
            ChangeState(EnemyState.Chase);
        }
    }

    // ==================== STATE HANDLERS ====================

    void HandleRushState()
    {
        float distToPlayer = Vector2.Distance(transform.position, player.position);

        // ✅ FIX: Thêm điều kiện kiểm tra player còn trong tầm nhìn
        if (!CanSeePlayer() && stateTimer > 0.5f)
        {
            Debug.Log("⚠️ Lost sight of player during rush");
            ChangeState(EnemyState.Chase);
            return;
        }

        if (stateTimer >= rushDuration || distToPlayer <= attackRange * 1.2f)
        {
            Debug.Log("⚡ Rush completed! Distance: " + distToPlayer);
            
            if (distToPlayer <= attackRange * 1.5f && Time.time - lastAttackTime >= attackCooldown)
            {
                ChangeState(EnemyState.Attack);
            }
            else
            {
                ChangeState(EnemyState.Chase);
            }
            return;
        }

        currentSpeed = rushSpeed;
        FaceTarget(player.position.x);

        if (IsWallAhead() || !IsGroundAhead())
        {
            ChangeState(EnemyState.Chase);
        }
    }

    void HandleIdleState()
    {
        currentSpeed = 0;
        
        if (stateTimer >= patrolWaitTime)
        {
            float distToPlayer = Vector2.Distance(transform.position, player.position);
            
            // ✅ FIX: Đơn giản hóa logic phát hiện
            if (distToPlayer <= detectionRange && CanSeePlayer())
            {
                if (!hasDetectedPlayer)
                {
                    hasDetectedPlayer = true;
                    Debug.Log("🎯 DETECTED PLAYER! Starting Rush!");
                    ChangeState(EnemyState.Rush);
                }
                else
                {
                    ChangeState(EnemyState.Chase);
                }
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

        // ✅ FIX: Luôn kiểm tra player trước
        if (distToPlayer <= detectionRange && CanSeePlayer())
        {
            if (!hasDetectedPlayer)
            {
                hasDetectedPlayer = true;
                Debug.Log("🎯 DETECTED PLAYER WHILE PATROLLING!");
                ChangeState(EnemyState.Rush);
            }
            else
            {
                ChangeState(EnemyState.Chase);
            }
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

        // ✅ FIX: Kiểm tra player có còn visible không
        bool canStillSeePlayer = CanSeePlayer();

        if (distToSpawn > returnToSpawnDistance)
        {
            Debug.Log("⬅️ Too far from spawn, returning...");
            ChangeState(EnemyState.ReturnToSpawn);
            return;
        }

        // ✅ FIX: Chỉ mất player khi ĐÃ ra khỏi tầm nhìn VÀ quá xa
        if (distToPlayer > losePlayerRange || (!canStillSeePlayer && distToPlayer > detectionRange * 1.5f))
        {
            Debug.Log("❌ Lost player! Distance: " + distToPlayer);
            ChangeState(EnemyState.ReturnToSpawn);
            return;
        }

        if (healthPercent < lowHealthThreshold)
        {
            ChangeState(EnemyState.Retreat);
            return;
        }

        // ✅ FIX: Kiểm tra tấn công TRƯỚC các tactic khác
        if (distToPlayer <= attackRange && Time.time - lastAttackTime >= attackCooldown)
        {
            Debug.Log($"⚔️ In attack range! Distance: {distToPlayer:F2} <= {attackRange}");
            
            if (canFeint && Random.value < feintChance)
            {
                StartCoroutine(PerformFeint());
            }
            else
            {
                ChangeState(EnemyState.Attack);
            }
            return;
        }

        // Circle strafe
        if (canCircleStrafe && distToPlayer > attackRange * 1.2f && distToPlayer < circleDistance && Random.value < 0.3f)
        {
            ChangeState(EnemyState.CircleStrafe);
            return;
        }

        // Keep distance
        if (distToPlayer < keepDistanceRange && distToPlayer > attackRange * 1.2f)
        {
            ChangeState(EnemyState.KeepDistance);
            return;
        }

        // ✅ FIX: Di chuyển đuổi theo player
        currentSpeed = chaseSpeed;
        FaceTarget(player.position.x);

        if (IsWallAhead() || !IsGroundAhead())
        {
            currentSpeed = 0;
            if (stateTimer > 1f)
            {
                ChangeState(EnemyState.KeepDistance);
            }
        }
    }

    void HandleAttackState()
    {
        // ✅ FIX: Dừng hẳn movement
        currentSpeed = 0;
        
        if (!isAttacking)
        {
            Debug.Log("🗡️ Starting attack coroutine...");
            StartCoroutine(PerformAttack());
        }
    }

    void HandleRetreatState()
    {
        float distToPlayer = Vector2.Distance(transform.position, player.position);
        float healthPercent = (float)health.GetCurrentHealth() / health.maxHealth;

        if (healthPercent > lowHealthThreshold + 0.15f && distToPlayer > safeDistance * 0.8f)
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

        if (distToPlayer > keepDistanceRange + 1.5f)
        {
            ChangeState(EnemyState.Chase);
            return;
        }

        // ✅ FIX: Kiểm tra attack range chính xác hơn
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
            hasDetectedPlayer = false; // Reset để có thể rush lại
            timesHitByPlayer = 0;
            successfulHits = 0;
            Debug.Log("🏠 Returned to spawn");
            return;
        }

        if (distToPlayer <= detectionRange && distToSpawn < returnToSpawnDistance * 0.7f && CanSeePlayer())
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
        currentComboCount++;

        // ✅ Face player
        if (player != null)
        {
            FaceTarget(player.position.x);
        }

        Debug.Log($"⚔️ Enemy performing attack {currentComboCount}");

        // ✅ Trigger animation
        if (animator != null)
        {
            animator.SetTrigger("Attack");
            Debug.Log("🎬 Attack animation triggered");
        }

        // ✅ Windup
        yield return new WaitForSeconds(attackWindupTime);

        // ✅ Lunge forward
        if (player != null)
        {
            float distToPlayer = Vector2.Distance(transform.position, player.position);
            if (distToPlayer <= attackRange * 1.5f)
            {
                Vector2 lungeDirection = (player.position - transform.position).normalized;
                float lungeAmount = Mathf.Min(attackLungeDistance, distToPlayer * 0.5f);
                transform.position += (Vector3)(lungeDirection * lungeAmount);
                Debug.Log($"💨 Enemy lunged {lungeAmount} units");
            }
        }

        // ✅ ENABLE HITBOX
        if (attackHitbox != null)
        {
            attackHitbox.SetActive(true);
            Debug.Log("🔥 Attack hitbox ENABLED");
        }
        else
        {
            Debug.LogError("❌ Attack hitbox is NULL!");
        }

        // ✅ Active hit window
        yield return new WaitForSeconds(attackActiveTime);

        // ✅ DISABLE HITBOX
        if (attackHitbox != null)
        {
            attackHitbox.SetActive(false);
            Debug.Log("🛑 Attack hitbox DISABLED");
        }

        // ✅ Recovery time
        float recoveryTime = attackDuration - attackWindupTime - attackActiveTime;
        if (recoveryTime > 0)
        {
            yield return new WaitForSeconds(recoveryTime);
        }

        // ✅ Check for combo
        bool shouldCombo = currentComboCount < maxComboAttacks && 
                          Random.value < comboAttackChance &&
                          player != null &&
                          Vector2.Distance(transform.position, player.position) <= attackRange * 1.2f;

        if (shouldCombo)
        {
            Debug.Log($"🔥 COMBO! Continuing to attack {currentComboCount + 1}");
            yield return new WaitForSeconds(0.1f);
            isAttacking = false;
            StartCoroutine(PerformAttack());
            yield break;
        }

        currentComboCount = 0;
        isAttacking = false;

        Debug.Log("✅ Attack finished");

        // ✅ Decide next state
        if (player != null)
        {
            float distToPlayer = Vector2.Distance(transform.position, player.position);
            
            if (distToPlayer <= detectionRange)
            {
                if (canCircleStrafe && Random.value < 0.4f)
                {
                    ChangeState(EnemyState.CircleStrafe);
                }
                else if (distToPlayer < attackRange * 0.8f)
                {
                    ChangeState(EnemyState.KeepDistance);
                }
                else
                {
                    ChangeState(EnemyState.Chase);
                }
            }
            else
            {
                ChangeState(EnemyState.Idle);
            }
        }
        else
        {
            ChangeState(EnemyState.Idle);
        }
    }

    IEnumerator PerformFeint()
    {
        isFeinting = true;
        
        if (animator != null)
        {
            animator.SetTrigger("Attack");
        }

        yield return new WaitForSeconds(0.15f);

        isFeinting = false;
        ChangeState(EnemyState.Dodge);
    }

    // ==================== DAMAGE SYSTEM ====================

    public void OnTakeDamage(int damage)
    {
        timesHitByPlayer++;

        if (timesHitByPlayer > 3 && currentState != EnemyState.Retreat)
        {
            dodgeChance = Mathf.Min(0.7f, dodgeChance + 0.1f);
            
            if (Random.value < 0.5f)
            {
                ChangeState(EnemyState.Retreat);
            }
        }

        if (Random.value < 0.3f)
        {
            stunDuration = 0.3f;
            ChangeState(EnemyState.Stunned);
        }
    }

    public void OnSuccessfulHit()
    {
        successfulHits++;

        if (successfulHits > timesHitByPlayer)
        {
            attackCooldown = Mathf.Max(0.8f, attackCooldown - 0.1f);
            comboAttackChance = Mathf.Min(0.6f, comboAttackChance + 0.05f);
        }
    }

    // ==================== HELPER FUNCTIONS ====================

    void ChangeState(EnemyState newState)
    {
        if (currentState == newState) return;

        Debug.Log($"🔄 State change: {currentState} → {newState}");

        previousState = currentState;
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
            case EnemyState.Rush:
                Debug.Log("⚡ RUSHING AT PLAYER!");
                break;
            case EnemyState.CircleStrafe:
                circleDirection = Random.value > 0.5f ? 1f : -1f;
                break;
            case EnemyState.ReturnToSpawn:
                hasDetectedPlayer = false;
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
        
        bool isMoving = Mathf.Abs(currentSpeed) > 0.1f && !isAttacking;
        animator.SetBool("isMoving", isMoving);
        animator.SetBool("isAttacking", isAttacking);
    }

    // ==================== GIZMOS ====================

    void OnDrawGizmosSelected()
    {
        // Detection range
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);

        // Attack range
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);

        // Lose player range
        Gizmos.color = Color.blue;
        Gizmos.DrawWireSphere(transform.position, losePlayerRange);

        // Circle distance
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, circleDistance);

        if (Application.isPlaying)
        {
            // Spawn position
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(spawnPosition, 0.5f);
            Gizmos.DrawWireSphere(spawnPosition, maxPatrolDistance);

            // Vision cone
            Vector3 facingDir = isFacingRight ? Vector3.right : Vector3.left;
            Vector3 leftBoundary = Quaternion.Euler(0, 0, visionAngle / 2) * facingDir;
            Vector3 rightBoundary = Quaternion.Euler(0, 0, -visionAngle / 2) * facingDir;
            
            Gizmos.color = new Color(1f, 1f, 0f, 0.3f);
            Gizmos.DrawRay(transform.position, leftBoundary * detectionRange);
            Gizmos.DrawRay(transform.position, rightBoundary * detectionRange);

            // Line to player
            if (player != null)
            {
                Gizmos.color = CanSeePlayer() ? Color.green : Color.red;
                Gizmos.DrawLine(transform.position, player.position);
            }
        }
    }
}