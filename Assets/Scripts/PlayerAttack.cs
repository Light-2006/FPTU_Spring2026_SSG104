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

    private bool isAttacking = false;
    private int currentCombo = 0;
    private float lastAttackTime = 0f;
    private bool queueNextCombo = false;

    private bool isParrying = false;
    private float parryStartTime = 0f;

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

        if (!canAttackWhileDashing && controller != null && controller.IsDashing)
            return;

        if (isParrying)
            return;

        if (Input.GetMouseButtonDown(0))
        {
            if (isAttacking)
            {
                if (currentCombo < maxComboCount)
                {
                    if (!queueNextCombo)
                    {
                        queueNextCombo = true;
                    }
                }
            }
            else
            {
                PerformAttack();
            }
        }

        if (enableComboSystem && !isAttacking && Time.time - lastAttackTime > comboResetTime)
        {
            ResetCombo();
        }
    }

    void PerformAttack()
    {
        if (enableComboSystem)
        {
            bool isInComboChain = (Time.time - lastAttackTime) <= comboResetTime;
            
            if (isInComboChain && currentCombo > 0 && currentCombo < maxComboCount)
            {
                currentCombo++;
            }
            else if (!isInComboChain || currentCombo == 0)
            {
                currentCombo = 1;
            }
        }
        else
        {
            currentCombo = 1;
        }

        lastAttackTime = Time.time;
        queueNextCombo = false;

        StartCoroutine(AttackRoutine());
    }

    IEnumerator AttackRoutine()
    {
        isAttacking = true;
        state.isAttack = true;

        DisableHitbox();

        animator.ResetTrigger("isAttack");
        
        if (enableComboSystem && maxComboCount > 1)
        {
            animator.SetInteger("ComboCount", currentCombo);
        }
        
        yield return null;
        
        animator.SetTrigger("isAttack");

        yield return new WaitForSeconds(attackCooldown);

        DisableHitbox();

        bool shouldContinueCombo = queueNextCombo && currentCombo < maxComboCount;

        if (currentCombo >= maxComboCount)
        {
            currentCombo = 0;
            animator.SetInteger("ComboCount", 0);
        }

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

        if (shouldContinueCombo)
        {
            yield return new WaitForSeconds(0.05f);
            PerformAttack();
        }
    }

    void ResetCombo()
    {
        if (currentCombo > 0)
        {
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
    }

    void StopParry()
    {
        if (!isParrying) return;

        isParrying = false;
        state.isAttack = false;

        animator.SetBool("isParry", false);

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
            return 1f;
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