using System.Collections;
using UnityEngine;

/// <summary>
/// COURSE CONCEPT: Inheritance + State pattern (CRC: Survivor).
/// Base class for every Arasaka staff member. Holds speed, score value and health, runs the
/// current SurvivorState, and handles being taken down (Infect) and removed.
/// ArmedSurvivor, AdamSmasher and Director extend it.
/// Staff are smaller than the Subject and each type has its own colour and silhouette.
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
public class Survivor : MonoBehaviour, IDamageable
{
    [Header("Identity")]
    public string displayName = "Scientist";
    public string levelId;

    [Header("Stats (editable when playtesting)")]
    public float walkSpeed = 1.2f;
    public float fleeSpeed = 3.5f;
    public int scoreValue = 100;
    public float maxHealth = 30f;

    [Header("Contact")]
    public bool canBeStomped = true;
    public bool hurtsOnContact = false;
    public float contactDamage = 15f;

    [Header("Behaviour")]
    public bool isBoss = false;
    public bool carriesKeycard = false;
    public GameObject keycardPrefab;

    [Header("Look")]
    public SpriteRenderer body;
    public SpriteAnimator anim;

    public float Health { get; protected set; }
    public float Facing { get; protected set; } = -1f;
    public bool IsInfected { get; private set; }
    public bool IsDormant { get; private set; }
    public virtual float EyeHeight => 0.7f;
    /// <summary>Bite damage multiplier (AdamSmasher returns more while stunned).</summary>
    public virtual float BiteMultiplier => 1f;
    public SurvivorState CurrentState { get; private set; }
    public SurvivorDetection Detection { get; private set; }
    public Rigidbody2D Body { get; private set; }
    public BoxCollider2D Col { get; private set; }

    protected Color baseColor;
    float flashTimer;

    protected virtual void Awake()
    {
        Body = GetComponent<Rigidbody2D>();
        Col = GetComponent<BoxCollider2D>();
        Detection = GetComponent<SurvivorDetection>();
        Body.freezeRotation = true;
        Health = maxHealth;
        baseColor = body != null ? body.color : Color.white;
        Facing = Random.value < 0.5f ? -1f : 1f;
    }

    protected virtual void Start()
    {
        ChangeState(CreateStartState());
    }

    /// <summary>Unarmed staff wander; ArmedSurvivor overrides this to patrol.</summary>
    protected virtual SurvivorState CreateStartState() => new IdleWanderState(this);

    /// <summary>The state that reacts to seeing the Subject (flee for unarmed, attack for armed).</summary>
    public virtual SurvivorState CreateAlertState() => new FleeState(this);

    public void ChangeState(SurvivorState next)
    {
        CurrentState?.Exit();
        CurrentState = next;
        CurrentState?.Enter();
    }

    protected virtual void Update()
    {
        if (flashTimer > 0f)
        {
            flashTimer -= Time.deltaTime;
            if (flashTimer <= 0f && body != null && !IsInfected) body.color = baseColor;
        }

        GameManager gm = GameManager.Instance;
        if (IsDormant || gm == null || !gm.IsPlaying)
        {
            if (!IsInfected) StopMoving();
            return;
        }
        CurrentState?.Update();

        if (body != null) body.flipX = Facing < 0f;
        if (transform.position.y < -3f) Destroy(gameObject);    // fell into a pit
    }

    // ================= Movement helpers used by the states =================

    public void Move(float direction, float speed)
    {
        Facing = Mathf.Sign(direction);
        Body.linearVelocity = new Vector2(Facing * speed, Body.linearVelocity.y);
    }

    public void StopMoving()
    {
        if (Body.bodyType == RigidbodyType2D.Dynamic)
            Body.linearVelocity = new Vector2(0f, Body.linearVelocity.y);
    }

    public bool IsGrounded => Solid.Blocks((Vector2)transform.position + Vector2.up * 0.1f, Vector2.down, 0.2f);

    /// <summary>
    /// True if walking further in 'direction' would hit a wall or walk off a platform edge.
    /// Patrolling and fleeing staff use this to turn around.
    /// </summary>
    public bool ShouldTurn(float direction)
    {
        float halfW = Col.size.x * Mathf.Abs(transform.localScale.x) / 2f;
        Vector2 pos = transform.position;
        bool wall = Solid.Blocks(pos + Vector2.up * 0.4f, new Vector2(direction, 0f), halfW + 0.25f);
        bool groundAhead = Solid.Blocks(pos + new Vector2(direction * (halfW + 0.2f), 0.3f), Vector2.down, 0.8f);
        return wall || (IsGrounded && !groundAhead);
    }

    // ================= Damage and takedown =================

    public virtual void TakeDamage(float amount)
    {
        if (IsInfected || IsDormant) return;
        Health -= amount;
        Flash();
        if (anim != null) anim.FlashHurt();
        Fx.Burst(transform.position + Vector3.up * EyeHeight, new Color(1f, 0.9f, 0.5f), 6, 3f);
        AudioManager.Play(isBoss ? Sfx.MetalHit : Sfx.Hurt, isBoss ? 0.8f : 0.4f);
        if (isBoss) ScoreEvents.RaiseBossHealthChanged(displayName, Mathf.Max(0f, Health), maxHealth);

        if (Health <= 0f) Infect();
        else if (CurrentState is IdleWanderState || CurrentState is PatrolState) ChangeState(CreateAlertState());
    }

    /// <summary>The Subject landed on this staff member.</summary>
    public virtual void OnStomped(ZombieController hero)
    {
        Infect();
    }

    protected void Flash()
    {
        if (body == null) return;
        body.color = new Color(1f, 0.45f, 0.45f);
        flashTimer = 0.1f;
    }

    /// <summary>
    /// Taken down. Stylised, no gore: the staff member turns green, slumps, and is removed.
    /// Counts as a takedown and gives score. A guard carrying the keycard drops it here.
    /// </summary>
    public void Infect()
    {
        if (IsInfected) return;
        IsInfected = true;
        Health = 0f;
        ChangeState(new InfectedState(this));
        if (isBoss) ScoreEvents.RaiseBossHealthChanged(displayName, 0f, maxHealth);

        GameManager gm = GameManager.Instance;
        if (gm != null) gm.RegisterTakedown(this);

        if (carriesKeycard && keycardPrefab != null)
            Instantiate(keycardPrefab, transform.position + Vector3.up * 1f, Quaternion.identity, transform.parent);

        AudioManager.Play(Sfx.Takedown);
        Fx.Burst(transform.position + Vector3.up * 0.6f, new Color(0.45f, 1f, 0.35f), 14, 4f);
        Fx.Popup(transform.position + Vector3.up * (EyeHeight + 0.8f), "+" + scoreValue, new Color(0.7f, 1f, 0.5f));
        OnInfected();
    }

    protected virtual void OnInfected() { }

    /// <summary>Removal: fade out, then destroy (called from InfectedState).</summary>
    public void Remove(float delay) => StartCoroutine(RemoveRoutine(delay));

    IEnumerator RemoveRoutine(float delay)
    {
        yield return new WaitForSeconds(delay);
        float t = 0f;
        Color c = body != null ? body.color : Color.white;
        while (t < 0.6f)
        {
            t += Time.deltaTime;
            if (body != null) body.color = new Color(c.r, c.g, c.b, 1f - t / 0.6f);
            yield return null;
        }
        Destroy(gameObject);
    }

    // ================= Boss arena helpers =================

    public void SetDormant(bool dormant)
    {
        IsDormant = dormant;
        if (dormant) StopMoving();
    }

    public void SetVisible(bool visible)
    {
        foreach (SpriteRenderer sr in GetComponentsInChildren<SpriteRenderer>()) sr.enabled = visible;
        Col.enabled = visible;
        Body.simulated = visible;
    }
}
