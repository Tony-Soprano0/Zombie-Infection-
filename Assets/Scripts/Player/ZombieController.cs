using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// COURSE CONCEPT: Physics movement + jump design (CRC: ZombieController).
/// Side-view movement for the Subject (the zombie hero):
///  - input is READ in Update (so no key press is missed) and QUEUED; physics happens in FixedUpdate,
///  - left/right with acceleration, Rigidbody2D.linearVelocity, rotation Z frozen,
///  - jump from JumpDesign (height 2, time to apex 0.5 => gravity -16, jump speed 8),
///    0.1 s coyote time and a short jump buffer, short hop when Space is released early,
///  - landing on staff = stomp (bounce), touching armed staff from the side hurts,
///  - hitting a supply crate from below with the head opens it,
///  - kept inside the level left/right; falling into a pit loses the floor.
/// Animator parameters Speed, VelocityY and Grounded come from the body's REAL velocity.
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(CapsuleCollider2D))]
public class ZombieController : MonoBehaviour
{
    public PlayerTuning tuning;
    public SpriteRenderer spriteRenderer;
    public Animator animator;

    public bool IsGrounded { get; private set; }
    public float Facing { get; private set; } = 1f;
    public Rigidbody2D Body => rb;
    public bool InputEnabled { get; set; } = true;

    /// <summary>Test-only: "-autoplay" on the command line makes a simple bot run the level.</summary>
    public static bool Autoplay;

    Rigidbody2D rb;
    CapsuleCollider2D col;
    ZombieHealth health;
    ZombieAttack attack;

    // Queued input (read in Update, used in FixedUpdate)
    float moveInput;
    float jumpBufferTimer;
    bool jumpHeld;
    bool jumpReleased;

    float coyoteTimer;
    bool isJumping;
    float lastVy;
    float slowFactor = 1f, slowUntil;
    float knockbackUntil;
    float levelWidth = 9999f;
    MovingPlatform platform;
    bool wasGrounded;
    float stepTimer;

    static readonly int SpeedHash = Animator.StringToHash("Speed");
    static readonly int VelocityYHash = Animator.StringToHash("VelocityY");
    static readonly int GroundedHash = Animator.StringToHash("Grounded");

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<CapsuleCollider2D>();
        health = GetComponent<ZombieHealth>();
        attack = GetComponent<ZombieAttack>();
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        ApplyJumpDesign();
    }

    /// <summary>Gravity scale from the jump design numbers (editable in the PlayerTuning asset).</summary>
    public void ApplyJumpDesign()
    {
        rb.gravityScale = JumpDesign.GravityScale(tuning.jumpHeight, tuning.timeToApex);
    }

    public void SetLevelWidth(float width) { levelWidth = width; }

    // ======================= INPUT (Update) =======================

    void Update()
    {
        GameManager gm = GameManager.Instance;
        bool canAct = InputEnabled && (gm == null || gm.IsPlaying) && !health.IsDead;

        if (!canAct)
        {
            moveInput = 0f;
            jumpHeld = false;
        }
        else if (Autoplay) AutoplayInput();
        else
        {
            Keyboard kb = Keyboard.current;
            Gamepad gp = Gamepad.current;
            float x = 0f;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) x -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) x += 1f;
            }
            if (gp != null && Mathf.Abs(gp.leftStick.x.ReadValue()) > 0.3f) x = Mathf.Sign(gp.leftStick.x.ReadValue());
            moveInput = Mathf.Clamp(x, -1f, 1f);

            bool pressed = (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame))
                           || (gp != null && gp.buttonSouth.wasPressedThisFrame);
            bool held = (kb != null && (kb.spaceKey.isPressed || kb.wKey.isPressed || kb.upArrowKey.isPressed))
                        || (gp != null && gp.buttonSouth.isPressed);

            if (pressed) jumpBufferTimer = tuning.jumpBufferTime;   // queue the jump
            if (jumpHeld && !held) jumpReleased = true;
            jumpHeld = held;
        }

        if (jumpBufferTimer > 0f) jumpBufferTimer -= Time.deltaTime;

        // Face the way we move (not while attacking so the attack goes where it was aimed).
        if (Mathf.Abs(moveInput) > 0.01f && !attack.IsAttacking) Facing = Mathf.Sign(moveInput);
        spriteRenderer.flipX = Facing < 0f;

        UpdateAnimator();
    }

    void UpdateAnimator()
    {
        if (animator == null) return;
        Vector2 v = rb.linearVelocity;
        float relX = v.x - (platform != null ? platform.Velocity.x : 0f);
        animator.SetFloat(SpeedHash, Mathf.Abs(relX));
        animator.SetFloat(VelocityYHash, v.y);
        animator.SetBool(GroundedHash, IsGrounded);
    }

    // ======================= PHYSICS (FixedUpdate) =======================

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        CheckGround();

        if (IsGrounded)
        {
            coyoteTimer = tuning.coyoteTime;
            isJumping = false;
            if (!wasGrounded && lastVy < -3f)
            {
                AudioManager.Play(Sfx.Land, 0.5f);
                Fx.Burst(transform.position, new Color(0.8f, 0.8f, 0.8f, 0.6f), 4, 1.5f);
            }
        }
        else coyoteTimer -= dt;
        wasGrounded = IsGrounded;

        Vector2 v = rb.linearVelocity;

        // ---- horizontal ----
        float slow = Time.time < slowUntil ? slowFactor : 1f;
        float target = moveInput * tuning.runSpeed * slow;
        float platformVx = IsGrounded && platform != null ? platform.Velocity.x : 0f;
        float accel = IsGrounded ? tuning.groundAcceleration : tuning.airAcceleration;
        if (Time.time >= knockbackUntil)
            v.x = Mathf.MoveTowards(v.x - platformVx, target, accel * dt) + platformVx;

        // ---- jump (buffered + coyote time) ----
        if (jumpBufferTimer > 0f && coyoteTimer > 0f)
        {
            v.y = JumpDesign.JumpSpeed(tuning.jumpHeight, tuning.timeToApex) * (Time.time < slowUntil ? 0.85f : 1f);
            jumpBufferTimer = 0f;
            coyoteTimer = 0f;
            isJumping = true;
            IsGrounded = false;
            AudioManager.Play(Sfx.Jump, 0.6f);
        }
        // Short hop: releasing jump early cuts the rise.
        if (jumpReleased)
        {
            if (isJumping && v.y > 0f) v.y *= tuning.jumpCutMultiplier;
            jumpReleased = false;
        }
        v.y = Mathf.Max(v.y, -tuning.maxFallSpeed);

        // ---- stay inside the level (left/right) ----
        Vector2 p = rb.position;
        if (p.x < 0.4f && v.x < 0f) { v.x = 0f; rb.position = new Vector2(0.4f, p.y); }
        if (p.x > levelWidth - 0.4f && v.x > 0f) { v.x = 0f; rb.position = new Vector2(levelWidth - 0.4f, p.y); }

        rb.linearVelocity = v;

        // Footsteps
        if (IsGrounded && Mathf.Abs(target) > 0.1f)
        {
            stepTimer -= dt;
            if (stepTimer <= 0f) { AudioManager.Play(Sfx.Step, 0.25f); stepTimer = 0.28f; }
        }

        CheckStaffContacts(v);
        lastVy = rb.linearVelocity.y;

        // ---- pit ----
        if (p.y < -2.5f && GameManager.Instance != null) GameManager.Instance.PlayerFell();
    }

    /// <summary>Ground check: a thin box under the feet against solid (Default layer) colliders.</summary>
    void CheckGround()
    {
        IsGrounded = false;
        platform = null;
        if (rb.linearVelocity.y > 0.01f) return;    // moving up = not standing (lets us jump through one-way platforms)

        Vector2 feet = (Vector2)transform.position + Vector2.up * 0.02f;
        Collider2D[] hits = Physics2D.OverlapBoxAll(feet, new Vector2(col.size.x * 0.85f, 0.1f), 0f, Solid.Mask);
        foreach (Collider2D h in hits)
        {
            if (h.isTrigger) continue;
            IsGrounded = true;
            MovingPlatform mp = h.GetComponentInParent<MovingPlatform>();
            if (mp != null) platform = mp;
        }
    }

    /// <summary>
    /// Stomp or get hurt. Player and Enemy layers do not physically collide, so we check overlap here:
    /// if we are falling and our feet are above the middle of the staff member, it's a stomp.
    /// </summary>
    void CheckStaffContacts(Vector2 v)
    {
        if (health.IsDead) return;
        Bounds mine = col.bounds;
        Collider2D[] hits = Physics2D.OverlapBoxAll(mine.center, mine.size * 0.95f, 0f, LayerMask.GetMask("Enemy"));
        foreach (Collider2D h in hits)
        {
            Survivor s = h.GetComponentInParent<Survivor>();
            if (s == null || s.IsInfected || s.IsDormant) continue;

            bool falling = lastVy <= 0.5f;
            if (falling && mine.min.y > h.bounds.center.y && s.canBeStomped)
            {
                s.OnStomped(this);
                // Bounce: higher if jump is held, like in Mario.
                float bounce = jumpHeld ? tuning.stompBounceSpeed * 1.35f : tuning.stompBounceSpeed;
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, bounce);
                isJumping = true;
                AudioManager.Play(Sfx.Stomp);
                CameraFollow.Shake(0.08f, 0.1f);
                return;
            }
            if (s.hurtsOnContact) health.TakeDamage(s.contactDamage, h.bounds.center.x, "Touched " + s.displayName);
        }
    }

    /// <summary>Head hits a crate from below. The contact normal points down when we hit something above us.</summary>
    void OnCollisionEnter2D(Collision2D collision)
    {
        SupplyCrate crate = collision.collider.GetComponentInParent<SupplyCrate>();
        if (crate == null) return;
        foreach (ContactPoint2D c in collision.contacts)
        {
            if (c.normal.y < -0.5f && lastVy > 0f)
            {
                crate.Hit();
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, -1f);
                break;
            }
        }
    }

    // ======================= Called by other scripts =======================

    /// <summary>Sedative gas slows the hero for as long as he stays inside it.</summary>
    public void ApplySlow(float factor)
    {
        slowFactor = factor;
        slowUntil = Time.time + 0.15f;
    }

    public void Knockback(float fromX, Vector2 force)
    {
        float dir = transform.position.x >= fromX ? 1f : -1f;
        rb.linearVelocity = new Vector2(dir * force.x, force.y);
        knockbackUntil = Time.time + 0.2f;
        IsGrounded = false;
    }

    public void Freeze()
    {
        rb.linearVelocity = Vector2.zero;
        moveInput = 0f;
        InputEnabled = false;
    }

    // ======================= Test bot =======================

    float botAttackTimer, botStuckTimer, botLastX;

    /// <summary>Very small bot: runs right, jumps at walls, pits and enemies, scratches. Only used for testing levels.</summary>
    void AutoplayInput()
    {
        moveInput = 1f;
        Vector2 pos = transform.position;
        bool wall = Solid.Blocks(pos + Vector2.up * 0.5f, Vector2.right, 0.9f);
        bool pit = !Solid.Blocks(pos + new Vector2(1.2f, 0.3f), Vector2.down, 4f);
        bool enemy = Physics2D.OverlapBox(pos + new Vector2(1.8f, 0.6f), new Vector2(2f, 1.2f), 0f, LayerMask.GetMask("Enemy")) != null;

        if (IsGrounded && (wall || pit || enemy)) jumpBufferTimer = tuning.jumpBufferTime;
        jumpHeld = true;

        botAttackTimer -= Time.deltaTime;
        if (botAttackTimer <= 0f) { attack.BotAttack(); botAttackTimer = 0.4f; }

        // Stuck? jump.
        botStuckTimer += Time.deltaTime;
        if (botStuckTimer > 1f)
        {
            if (Mathf.Abs(pos.x - botLastX) < 0.3f) jumpBufferTimer = tuning.jumpBufferTime;
            botLastX = pos.x;
            botStuckTimer = 0f;
        }
    }
}
