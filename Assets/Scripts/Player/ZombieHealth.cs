using UnityEngine;

/// <summary>
/// COURSE CONCEPT: Encapsulation + events (CRC: ZombieHealth).
/// ALL damage to the Subject goes through TakeDamage here. It handles invulnerability frames,
/// knockback, the hurt flash and death, and raises ScoreEvents.HealthChanged for the HUD.
/// </summary>
public class ZombieHealth : MonoBehaviour, IDamageable
{
    public PlayerTuning tuning;
    public SpriteRenderer spriteRenderer;
    public Animator animator;

    public float Current { get; private set; }
    public float Max => tuning.maxHealth;
    public bool IsDead { get; private set; }
    public string LastDamageCause { get; private set; } = "Unknown";

    ZombieController controller;
    float invulnerableUntil;

    static readonly int HurtHash = Animator.StringToHash("Hurt");

    void Awake()
    {
        controller = GetComponent<ZombieController>();
        Current = tuning.maxHealth;      // full health on every floor start and every respawn
    }

    void Start()
    {
        ScoreEvents.RaiseHealthChanged(Current, Max);
    }

    void Update()
    {
        // Blink while invulnerable.
        if (!IsDead && Time.time < invulnerableUntil)
            spriteRenderer.enabled = Mathf.FloorToInt(Time.time * 16f) % 2 == 0;
        else spriteRenderer.enabled = true;
    }

    /// <summary>IDamageable version (no direction).</summary>
    public void TakeDamage(float amount) => TakeDamage(amount, transform.position.x - controller.Facing, "Unknown");

    public void TakeDamage(float amount, float sourceX, string cause)
    {
        if (IsDead || amount <= 0f || Time.time < invulnerableUntil) return;
        GameManager gm = GameManager.Instance;
        if (gm != null && !gm.IsPlaying) return;

        Current = Mathf.Max(0f, Current - amount);
        LastDamageCause = cause;
        invulnerableUntil = Time.time + tuning.invulnerableTime;
        ScoreEvents.RaiseHealthChanged(Current, Max);

        controller.Knockback(sourceX, tuning.knockback);
        if (animator != null) animator.SetTrigger(HurtHash);
        AudioManager.Play(Sfx.Hurt);
        CameraFollow.Shake(0.18f, 0.15f);
        Fx.Burst(transform.position + Vector3.up * 0.6f, new Color(1f, 0.35f, 0.3f), 8, 3f);

        if (Current <= 0f) Die(cause);
    }

    public void Heal(float amount)
    {
        if (IsDead) return;
        Current = Mathf.Min(Max, Current + amount);
        ScoreEvents.RaiseHealthChanged(Current, Max);
    }

    public void Die(string cause)
    {
        if (IsDead) return;
        IsDead = true;
        Current = 0f;
        LastDamageCause = cause;
        ScoreEvents.RaiseHealthChanged(0f, Max);
        controller.Freeze();
        spriteRenderer.color = new Color(1f, 0.5f, 0.5f);
        if (GameManager.Instance != null) GameManager.Instance.PlayerDied(cause);
    }
}
