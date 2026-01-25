using UnityEngine;
using System.Collections;

public class PlayerAttack : MonoBehaviour
{
    [Header("References")]
    private Animator animator;
    private PlayerState state;
    private PlayerCollision collision;
    private PlayerController controller;
    [SerializeField] private GameObject hitbox;

    [Header("Attack Settings")]
    [SerializeField] private float attackCooldown = 0.5f;
    [SerializeField] private bool canAttackWhileDashing = false;

    [Header("Combo Settings")]
    [SerializeField] private bool enableComboSystem = true;
    [SerializeField] private int maxComboCount = 3;
    [SerializeField] private float comboResetTime = 1.0f;
    [SerializeField] private float[] comboDamageMultipliers = new float[] { 1f, 1.2f, 1.5f };

    [Header("Parry Settings")]
    [SerializeField] private float parryDecayDuration = 1.0f;
    [SerializeField] private float minParryReduction = 0.5f;

    // Attack state
    private bool isAttacking = false;
    private int currentCombo = 0;
    private float lastAttackTime = 0f;
    private bool queueNextCombo = false;

    // Parry state
    private bool isParrying = false;
    private float parryStartTime = 0f;

    // Public properties
    public bool IsParrying => isParrying;
    public int CurrentCombo => currentCombo;

    void Awake()
    {
        animator = GetComponent<Animator>();
        state = GetComponent<PlayerState>();
        collision = GetComponent<PlayerCollision>();
        controller = GetComponent<PlayerController>();
    }

    void Start()
    {
        if (hitbox != null)
            hitbox.SetActive(false);
    }

    void Update()
    {
        if (state.isDead) return;

        // ✅ PARRY INPUT - Giữ chuột phải để parry liên tục
        if (Input.GetMouseButton(1))
        {
            if (!isParrying && !isAttacking)
            {
                StartParry();
            }
        }
        else if (Input.GetMouseButtonUp(1))
        {
            if (isParrying)
            {
                StopParry();
            }
        }

        // ✅ ATTACK INPUT
        if (!canAttackWhileDashing && controller != null && controller.IsDashing)
            return;

        if (isParrying)
            return;

        if (Input.GetMouseButtonDown(0))
        {
            Debug.Log($"🖱️ Mouse clicked! isAttacking={isAttacking}, currentCombo={currentCombo}");
            
            if (isAttacking)
            {
                // ✅ Chỉ cho phép queue nếu CHƯA đạt max combo
                if (currentCombo < maxComboCount)
                {
                    if (!queueNextCombo) // Chỉ queue 1 lần
                    {
                        queueNextCombo = true;
                        Debug.Log($"🎯 QUEUED combo {currentCombo} → {currentCombo + 1}");
                    }
                }
                else
                {
                    // ✅ Đã đạt max combo (combo 3) → KHÔNG queue
                    Debug.Log($"❌ Max combo reached ({maxComboCount}) - Cannot queue more attacks");
                }
            }
            else
            {
                // Không đang attack → Bắt đầu attack mới
                Debug.Log($"⚔️ Starting new attack!");
                PerformAttack();
            }
        }

        // ✅ COMBO RESET - Chỉ reset khi không attack
        if (enableComboSystem && !isAttacking && Time.time - lastAttackTime > comboResetTime)
        {
            ResetCombo();
        }
    }

    void PerformAttack()
    {
        Debug.Log($"🔵 PerformAttack() CALLED - Current combo BEFORE: {currentCombo}");
        
        // ✅ Tăng combo - LOGIC MỚI
        if (enableComboSystem)
        {
            // Kiểm tra xem có phải đang trong chuỗi combo không
            bool isInComboChain = (Time.time - lastAttackTime) <= comboResetTime;
            
            if (isInComboChain && currentCombo > 0 && currentCombo < maxComboCount)
            {
                // Đang trong combo chain → Tăng lên
                currentCombo++;
                Debug.Log($"⚔️ COMBO CONTINUES: {currentCombo - 1} → {currentCombo}");
            }
            else if (!isInComboChain || currentCombo == 0)
            {
                // Combo mới hoặc đã reset → Bắt đầu từ 1
                currentCombo = 1;
                Debug.Log($"⚔️ NEW COMBO STARTED: {currentCombo}");
            }
            else
            {
                // Đã đạt max combo → Giữ nguyên (không nên xảy ra)
                Debug.Log($"⚠️ At max combo: {currentCombo}");
            }
            
            Debug.Log($"⚔️ PERFORMING ATTACK {currentCombo}/{maxComboCount} | Time since last: {Time.time - lastAttackTime:F2}s");
        }
        else
        {
            currentCombo = 1;
        }

        lastAttackTime = Time.time;
        queueNextCombo = false;

        Debug.Log($"🔵 About to StartCoroutine(AttackRoutine) for attack {currentCombo}");
        StartCoroutine(AttackRoutine());
        Debug.Log($"🔵 StartCoroutine COMPLETED for attack {currentCombo}");
    }

    IEnumerator AttackRoutine()
    {
        isAttacking = true;
        state.isAttack = true;

        // ✅ Đảm bảo hitbox tắt trước khi bắt đầu
        DisableHitbox();

        // ✅ Setup animator
        animator.ResetTrigger("isAttack");
        
        if (enableComboSystem && maxComboCount > 1)
        {
            animator.SetInteger("ComboCount", currentCombo);
        }
        
        yield return null;
        
        animator.SetTrigger("isAttack");
        Debug.Log($"🗡️ ANIMATION TRIGGERED - Attack {currentCombo}/{maxComboCount}");

        // ✅ Đợi attack animation chạy
        yield return new WaitForSeconds(attackCooldown);

        // ✅ LUÔN LUÔN tắt hitbox sau khi attack xong
        DisableHitbox();
        Debug.Log($"🔴 Hitbox DISABLED after attack {currentCombo}");

        // ✅ Kiểm tra xem có nên tiếp tục combo không
        bool shouldContinueCombo = queueNextCombo && currentCombo < maxComboCount;
        
        Debug.Log($"✅ Attack {currentCombo} FINISHED - Queued={queueNextCombo}, WillContinue={shouldContinueCombo}");

        // ✅ Nếu đã đạt max combo → RESET về 0 để lần tấn công tiếp theo bắt đầu từ combo 1
        if (currentCombo >= maxComboCount)
        {
            Debug.Log($"🔄 Max combo reached - Resetting to 0 for next attack cycle");
            currentCombo = 0;
            animator.SetInteger("ComboCount", 0);
        }

        // ✅ Reset states
        isAttacking = false;
        state.isAttack = false;
        animator.ResetTrigger("isAttack");
        
        if (controller != null)
        {
            controller.OnAttackFinished();
        }

        if (collision != null)
        {
            collision.OnAttackEnd();
        }

        // ✅ Chỉ tiếp tục combo nếu chưa đạt max
        if (shouldContinueCombo)
        {
            Debug.Log($"🔥🔥🔥 CONTINUING COMBO {currentCombo} → {currentCombo + 1}");
            yield return new WaitForSeconds(0.05f); // Delay nhỏ để mượt
            PerformAttack();
        }
        else
        {
            Debug.Log($"⏹️ Combo chain ended at {currentCombo}");
        }
    }

    void ResetCombo()
    {
        if (currentCombo > 0)
        {
            Debug.Log($"🔄 COMBO RESET ({currentCombo} → 0)");
            currentCombo = 0;
            animator.SetInteger("ComboCount", 0);
            queueNextCombo = false;
        }
    }

    void StartParry()
    {
        if (isParrying) return;

        isParrying = true;
        parryStartTime = Time.time;
        state.isAttack = true;

        animator.SetBool("isParry", true);
        Debug.Log("🛡️ PARRY STARTED!");
    }

    void StopParry()
    {
        if (!isParrying) return;

        isParrying = false;
        state.isAttack = false;

        animator.SetBool("isParry", false);
        Debug.Log("🛡️ PARRY STOPPED!");

        if (controller != null)
        {
            controller.OnAttackFinished();
        }
    }

    public float GetParryDamageReduction()
    {
        if (!isParrying) return 0f;

        float timeSinceParryStart = Time.time - parryStartTime;

        if (timeSinceParryStart <= 0.5f)
        {
            return 1f; // 100% reduction
        }

        float decayProgress = (timeSinceParryStart - 0.5f) / parryDecayDuration;
        decayProgress = Mathf.Clamp01(decayProgress);
        float reduction = Mathf.Lerp(1f, minParryReduction, decayProgress);

        return reduction;
    }

    public float GetComboDamageMultiplier()
    {
        if (!enableComboSystem || currentCombo <= 0) return 1f;

        int index = Mathf.Clamp(currentCombo - 1, 0, comboDamageMultipliers.Length - 1);
        return comboDamageMultipliers[index];
    }

    public void EnableHitbox()
    {
        if (hitbox != null)
            hitbox.SetActive(true);
    }

    public void DisableHitbox()
    {
        if (hitbox != null)
            hitbox.SetActive(false);
    }
}