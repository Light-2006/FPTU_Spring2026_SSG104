using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [Header("Move")]
    public float moveSpeed = 8f;
    public float jumpForce = 14f;

    [Header("Jump Assist")]
    public float coyoteTime = 0.1f;
    public float jumpBufferTime = 0.1f;

    [Header("Dash")]
    public float dashSpeed = 20f;
    public float dashDuration = 0.15f;
    public float dashCooldown = 0.8f;

    [Header("Ground Check")]
    public Transform groundCheck;
    public float groundCheckRadius = 0.2f;
    public LayerMask groundLayer;

    [Header("Attack Freeze Settings")]
    [SerializeField] private bool freezeOnGroundAttack = true;
    [SerializeField] private bool freezeOnAirAttack = true;

    private Animator animator;
    private Rigidbody2D rb;
    private PlayerState state;
    private float moveInput;
    bool isFacingRight = true;

    private bool isGrounded;
    private float coyoteCounter;
    private float jumpBufferCounter;

    private bool isDashing;
    private float dashTime;
    private float dashCooldownTimer;
    private int facingDir = 1;

    public bool IsDashing => isDashing;

    void Awake()
    {
        animator = GetComponent<Animator>();
        rb = GetComponent<Rigidbody2D>();
        state = GetComponent<PlayerState>();
    }

    void Update()
    {
        // ✅ CHỈ DASH lock input hoàn toàn
        if (isDashing) return;

        // ✅ ATTACK: CHỈ lock input di chuyển, KHÔNG lock animator update
        if (state != null && state.isAttack)
        {
            // Vẫn update animation để attack animation chạy
            UpdateAnimation();
            return;
        }

        HandleInput();
        HandleFlip();
        UpdateAnimation();
    }

    void FixedUpdate()
    {
        CheckGrounded();

        if (isDashing)
        {
            rb.linearVelocity = new Vector2(facingDir * dashSpeed, 0);
            dashTime -= Time.fixedDeltaTime;

            if (dashTime <= 0)
                EndDash();

            return;
        }

        if (state != null && state.isAttack)
        {
            HandleAttackFreeze();
            dashCooldownTimer -= Time.fixedDeltaTime;
            return;
        }

        HandleMovement();
        HandleJump();

        dashCooldownTimer -= Time.fixedDeltaTime;
    }

    void HandleInput()
    {
        moveInput = Input.GetAxisRaw("Horizontal");

        if (moveInput != 0)
            facingDir = (int)Mathf.Sign(moveInput);

        if (Input.GetButtonDown("Jump"))
            jumpBufferCounter = jumpBufferTime;
        else
            jumpBufferCounter -= Time.deltaTime;

        if (Input.GetKeyDown(KeyCode.LeftShift) && dashCooldownTimer <= 0)
        {
            StartDash();
        }
    }

    void HandleMovement()
    {
        rb.linearVelocity = new Vector2(moveInput * moveSpeed, rb.linearVelocity.y);
    }

    void HandleJump()
    {
        if (jumpBufferCounter > 0 && coyoteCounter > 0)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            jumpBufferCounter = 0;
        }
    }

    void HandleAttackFreeze()
    {
        if (isGrounded && freezeOnGroundAttack)
        {
            rb.linearVelocity = Vector2.zero;
        }
        else if (!isGrounded && freezeOnAirAttack)
        {
            rb.linearVelocity = Vector2.zero;
            rb.gravityScale = 0;
        }
    }

    public void OnAttackFinished()
    {
        if (!isGrounded)
        {
            rb.gravityScale = 4;
        }
    }

    void HandleFlip()
    {
        if (moveInput > 0 && !isFacingRight)
        {
            Flip();
        }
        else if (moveInput < 0 && isFacingRight)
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

    void CheckGrounded()
    {
        isGrounded = Physics2D.OverlapCircle(
            groundCheck.position,
            groundCheckRadius,
            groundLayer
        );

        if (isGrounded)
            coyoteCounter = coyoteTime;
        else
            coyoteCounter -= Time.fixedDeltaTime;
    }

    void StartDash()
    {
        isDashing = true;
        dashTime = dashDuration;
        dashCooldownTimer = dashCooldown;
        rb.gravityScale = 0;
    }

    void EndDash()
    {
        isDashing = false;
        rb.gravityScale = 4;
    }

    private void UpdateAnimation()
    {
        // ✅ QUAN TRỌNG: Chỉ set isRunning và isJump khi KHÔNG attack
        bool isAttacking = (state != null && state.isAttack);
        
        if (!isAttacking)
        {
            bool isRunning = Mathf.Abs(rb.linearVelocity.x) > 0.1f;
            bool isJumping = !isGrounded;
            animator.SetBool("isRunning", isRunning);
            animator.SetBool("isJump", isJumping);
        }
        else
        {
            // Khi attack, tắt các animation khác để attack ưu tiên
            animator.SetBool("isRunning", false);
            animator.SetBool("isJump", false);
        }
        
        bool isDash = isDashing;
        animator.SetBool("isDash", isDash);
    }
}