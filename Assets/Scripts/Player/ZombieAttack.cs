using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// COURSE CONCEPT: Cooldowns + overlap checks (CRC: ZombieAttack).
/// J = Scratch: quick, short reach, low damage.  K = Bite: slow, high damage (best on a stunned Adam Smasher).
/// Each attack has its own cooldown. Hits anything IDamageable in a box in front of the Subject.
/// </summary>
[RequireComponent(typeof(ZombieController))]
public class ZombieAttack : MonoBehaviour
{
    public PlayerTuning tuning;
    public Animator animator;

    public bool IsAttacking => Time.time < attackEndTime;

    ZombieController controller;
    ZombieHealth health;
    float nextScratch, nextBite, attackEndTime;

    static readonly int ScratchHash = Animator.StringToHash("Scratch");
    static readonly int BiteHash = Animator.StringToHash("Bite");

    void Awake()
    {
        controller = GetComponent<ZombieController>();
        health = GetComponent<ZombieHealth>();
    }

    void Update()
    {
        GameManager gm = GameManager.Instance;
        if (health.IsDead || (gm != null && !gm.IsPlaying) || !controller.InputEnabled || ZombieController.Autoplay) return;

        Keyboard kb = Keyboard.current;
        Gamepad gp = Gamepad.current;
        bool scratch = (kb != null && kb.jKey.wasPressedThisFrame) || (gp != null && gp.buttonWest.wasPressedThisFrame);
        bool bite = (kb != null && kb.kKey.wasPressedThisFrame) || (gp != null && gp.buttonNorth.wasPressedThisFrame);

        if (scratch) TryScratch();
        if (bite) TryBite();
    }

    public void BotAttack() { TryScratch(); }

    void TryScratch()
    {
        if (Time.time < nextScratch) return;
        nextScratch = Time.time + tuning.scratchCooldown;
        attackEndTime = Time.time + 0.2f;
        if (animator != null) animator.SetTrigger(ScratchHash);
        AudioManager.Play(Sfx.Scratch, 0.7f);
        Hit(tuning.scratchDamage, tuning.scratchRange, false);
    }

    void TryBite()
    {
        if (Time.time < nextBite) return;
        nextBite = Time.time + tuning.biteCooldown;
        attackEndTime = Time.time + 0.35f;
        if (animator != null) animator.SetTrigger(BiteHash);
        AudioManager.Play(Sfx.Bite);
        Hit(tuning.biteDamage, tuning.biteRange, true);
    }

    /// <summary>Damage everything in a box in front of the Subject (each object only once per attack).</summary>
    void Hit(float damage, float range, bool isBite)
    {
        float dir = controller.Facing;
        Vector2 center = (Vector2)transform.position + new Vector2(dir * (0.3f + range / 2f), 0.6f);
        Vector2 size = new Vector2(range, 1.2f);
        Collider2D[] hits = Physics2D.OverlapBoxAll(center, size, 0f);

        var done = new System.Collections.Generic.HashSet<IDamageable>();
        bool hitSomething = false;
        foreach (Collider2D h in hits)
        {
            IDamageable target = h.GetComponentInParent<IDamageable>();
            if (target == null || done.Contains(target)) continue;
            if (ReferenceEquals(target, health)) continue;
            done.Add(target);

            float amount = damage;
            Survivor s = h.GetComponentInParent<Survivor>();
            if (s != null && isBite) amount *= s.BiteMultiplier;      // e.g. Smasher stunned against a wall
            target.TakeDamage(amount);
            hitSomething = true;
        }

        Vector2 fxPos = center + new Vector2(dir * range * 0.3f, 0f);
        Fx.Burst(fxPos, isBite ? new Color(0.6f, 1f, 0.3f) : new Color(0.85f, 1f, 0.7f), hitSomething ? 10 : 3, hitSomething ? 4f : 2f);
        if (hitSomething) CameraFollow.Shake(isBite ? 0.15f : 0.06f, 0.1f);
    }

    void OnDrawGizmosSelected()
    {
        if (tuning == null) return;
        float dir = Application.isPlaying && controller != null ? controller.Facing : 1f;
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(transform.position + new Vector3(dir * (0.3f + tuning.biteRange / 2f), 0.6f), new Vector3(tuning.biteRange, 1.2f));
    }
}
