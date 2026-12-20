using System.Collections;
using UnityEngine;

/// <summary>
/// COURSE CONCEPT: Boss pattern / coroutines. Adam Smasher, about 3x the Subject's size.
/// He cycles through three attacks, each with a clear warning before it lands:
///   1. CHARGE  - he crouches and scrapes his feet (warning), then rushes across the arena LOW
///                (collider only 1.25 units tall, the Subject's jump is 2 units: jump over him).
///                If he hits the arena wall he is STUNNED for a few seconds: Bite does triple damage.
///   2. BURST   - a red aiming line at knee height, then a burst of low shots: jump them.
///   3. SLAM    - he leaps, a red glow marks the floor, he lands and sends a shockwave both ways: jump it.
/// Below half health he is ENRAGED: faster, shorter warnings, flashes red.
/// Stomping hurts him a little but can never finish him (Bite / Scratch must).
/// </summary>
public class AdamSmasher : Survivor
{
    [Header("Smasher")]
    public float chargeSpeed = 10f;
    public float chargeWarning = 0.9f;
    public float stunTime = 3f;
    public float burstWarning = 0.8f;
    public int burstShots = 5;
    public float slamWarning = 0.7f;
    public float shockwaveSpeed = 7.5f;
    public float stompDamage = 25f;

    public Projectile projectilePrefab;
    public Shockwave shockwavePrefab;
    public LineRenderer aimLine;
    public SpriteRenderer stunStars;

    [Header("Collider sizes (checked against the jump height of 2)")]
    public Vector2 standSize = new Vector2(1.5f, 3.3f);
    public Vector2 crouchSize = new Vector2(1.9f, 1.25f);

    public bool IsStunned { get; private set; }
    public bool IsEnraged => Health <= maxHealth * 0.5f;
    public override float EyeHeight => IsCrouched ? 0.8f : 2.6f;
    public override float BiteMultiplier => IsStunned ? 3f : 1f;

    bool IsCrouched => Col.size.y < standSize.y - 0.1f;
    bool running;
    float speedMul => IsEnraged ? 1.4f : 1f;
    float warnMul => IsEnraged ? 0.7f : 1f;
    Vector3 spriteBaseScale;

    protected override void Awake()
    {
        base.Awake();
        isBoss = true;
        canBeStomped = true;
        hurtsOnContact = true;
        contactDamage = 20f;
        spriteBaseScale = body.transform.localScale;
        SetCollider(standSize);
        if (aimLine != null) aimLine.enabled = false;
        if (stunStars != null) stunStars.enabled = false;
    }

    protected override SurvivorState CreateStartState() => null;    // the boss runs its own pattern below

    protected override void Update()
    {
        base.Update();
        GameManager gm = GameManager.Instance;
        if (IsInfected || IsDormant || gm == null || !gm.IsPlaying) return;

        if (!running) { running = true; StartCoroutine(Pattern()); }

        // Enraged: flash red.
        if (IsEnraged && body != null && !IsStunned)
            body.color = Mathf.FloorToInt(Time.time * 6f) % 2 == 0 ? new Color(1f, 0.35f, 0.3f) : baseColor;
        body.flipX = Facing < 0f;
    }

    void SetCollider(Vector2 size)
    {
        Col.size = size;
        Col.offset = new Vector2(0f, size.y / 2f);
        // The sprite squashes with the collider so what you see is what you must jump over.
        bool crouched = size.y < standSize.y - 0.1f;
        body.transform.localScale = crouched
            ? new Vector3(spriteBaseScale.x * 1.1f, spriteBaseScale.y * 0.55f, 1f)
            : spriteBaseScale;
    }

    IEnumerator Pattern()
    {
        ScoreEvents.RaiseBossHealthChanged(displayName, Health, maxHealth);
        yield return new WaitForSeconds(0.8f);
        int step = 0;
        while (!IsInfected)
        {
            switch (step % 3)
            {
                case 0: yield return Charge(); break;
                case 1: yield return Burst(); break;
                case 2: yield return Slam(); break;
            }
            step++;
            // Short pause between attacks: walk a little towards the Subject.
            float t = 0f;
            float rest = IsEnraged ? 0.7f : 1.2f;
            while (t < rest && !IsInfected)
            {
                t += Time.deltaTime;
                FaceHero();
                if (Detection.DistanceToHero > 4f && !ShouldTurn(Facing)) { Move(Facing, walkSpeed * speedMul); anim.Play(SpriteAnimator.Mode.Walk); }
                else { StopMoving(); anim.Play(SpriteAnimator.Mode.Idle); }
                yield return null;
            }
        }
    }

    void FaceHero() { Facing = Detection.DirectionToHero; }

    // ---------------- 1. CHARGE ----------------
    IEnumerator Charge()
    {
        FaceHero();
        StopMoving();
        // Warning: crouch + flashing + scraping sound.
        anim.Play(SpriteAnimator.Mode.Duck);
        SetCollider(crouchSize);
        AudioManager.Play(Sfx.Charge);
        ScoreEvents.RaiseMessage("SMASHER IS CHARGING - JUMP OVER HIM!");
        float t = 0f;
        while (t < chargeWarning * warnMul)
        {
            t += Time.deltaTime;
            if (Mathf.FloorToInt(t * 10f) % 2 == 0) Fx.Burst(transform.position + new Vector3(-Facing * 0.8f, 0.1f), new Color(0.8f, 0.8f, 0.8f, 0.5f), 1, 2f);
            yield return null;
        }

        // Rush until a wall.
        anim.Play(SpriteAnimator.Mode.Run);
        float dir = Facing;
        float maxTime = 4f;
        while (maxTime > 0f && !IsInfected)
        {
            maxTime -= Time.deltaTime;
            Move(dir, chargeSpeed * speedMul);
            float halfW = Col.size.x / 2f;
            if (Solid.Blocks((Vector2)transform.position + Vector2.up * 0.5f, new Vector2(dir, 0f), halfW + 0.3f)) break;
            yield return null;
        }
        StopMoving();
        SetCollider(standSize);
        if (IsInfected) yield break;

        // Hit the wall: STUNNED.
        AudioManager.Play(Sfx.WallHit);
        CameraFollow.Shake(0.45f, 0.4f);
        Fx.Burst(transform.position + new Vector3(dir * 0.9f, 1.5f), new Color(1f, 0.85f, 0.4f), 18, 6f);
        yield return Stun();
    }

    IEnumerator Stun()
    {
        IsStunned = true;
        hurtsOnContact = false;           // safe to walk up and bite
        ScoreEvents.RaiseMessage("STUNNED! BITE HIM (K) - triple damage");
        anim.Play(SpriteAnimator.Mode.Hurt);
        if (stunStars != null) stunStars.enabled = true;
        body.color = new Color(0.7f, 0.75f, 1f);
        float t = 0f;
        while (t < stunTime && !IsInfected)
        {
            t += Time.deltaTime;
            if (stunStars != null) stunStars.transform.localRotation = Quaternion.Euler(0, 0, t * 360f);
            yield return null;
        }
        if (stunStars != null) stunStars.enabled = false;
        body.color = baseColor;
        IsStunned = false;
        hurtsOnContact = true;
    }

    // ---------------- 2. BURST ----------------
    IEnumerator Burst()
    {
        FaceHero();
        StopMoving();
        anim.Play(SpriteAnimator.Mode.Aim);
        Vector2 muzzle = (Vector2)transform.position + new Vector2(Facing * 1.0f, 0.5f);
        // Warning: red line along the floor at knee height.
        if (aimLine != null)
        {
            aimLine.enabled = true;
            aimLine.SetPosition(0, muzzle);
            aimLine.SetPosition(1, muzzle + new Vector2(Facing * 30f, 0f));
        }
        AudioManager.Play(Sfx.LaserCharge, 0.5f);
        float t = 0f;
        while (t < burstWarning * warnMul)
        {
            t += Time.deltaTime;
            if (aimLine != null)
            {
                Color c = Mathf.FloorToInt(t * 14f) % 2 == 0 ? new Color(1f, 0.15f, 0.15f, 0.9f) : new Color(1f, 0.5f, 0.3f, 0.4f);
                aimLine.startColor = aimLine.endColor = c;
            }
            yield return null;
        }
        if (aimLine != null) aimLine.enabled = false;

        anim.Play(SpriteAnimator.Mode.Attack);
        int shots = IsEnraged ? burstShots + 2 : burstShots;
        for (int i = 0; i < shots && !IsInfected; i++)
        {
            Projectile p = Instantiate(projectilePrefab, muzzle, Quaternion.identity, transform.parent);
            p.Launch(new Vector2(Facing, 0f), 11f, 14f, 30f, "Smasher's gunfire");
            Fx.Flash(muzzle, new Color(1f, 0.7f, 0.3f), 0.9f, 0.06f);
            AudioManager.Play(Sfx.Shoot, 0.7f);
            CameraFollow.Shake(0.06f, 0.06f);
            yield return new WaitForSeconds(0.14f);
        }
    }

    // ---------------- 3. SLAM ----------------
    IEnumerator Slam()
    {
        FaceHero();
        StopMoving();
        anim.Play(SpriteAnimator.Mode.Jump);
        ScoreEvents.RaiseMessage("GROUND SLAM - jump the shockwave!");
        // Leap up.
        Body.linearVelocity = new Vector2(0f, 9f);
        AudioManager.Play(Sfx.Jump, 1f);
        // Warning: glowing floor marks under him.
        float t = 0f;
        while (t < slamWarning * warnMul)
        {
            t += Time.deltaTime;
            Fx.Flash(new Vector2(transform.position.x - 2f, GroundY + 0.1f), new Color(1f, 0.2f, 0.1f, 0.35f), 1.2f, 0.05f);
            Fx.Flash(new Vector2(transform.position.x + 2f, GroundY + 0.1f), new Color(1f, 0.2f, 0.1f, 0.35f), 1.2f, 0.05f);
            yield return null;
        }
        // Slam down.
        Body.linearVelocity = new Vector2(0f, -20f);
        float wait = 1.5f;
        while (!IsGrounded && wait > 0f) { wait -= Time.deltaTime; yield return null; }
        if (IsInfected) yield break;

        anim.Play(SpriteAnimator.Mode.Duck);
        AudioManager.Play(Sfx.Slam);
        CameraFollow.Shake(0.6f, 0.45f);
        Fx.Burst(transform.position, new Color(1f, 0.6f, 0.3f), 24, 7f);
        for (int s = -1; s <= 1; s += 2)
        {
            Shockwave w = Instantiate(shockwavePrefab, transform.position + new Vector3(s * 1f, 0f), Quaternion.identity, transform.parent);
            w.Launch(s, shockwaveSpeed * speedMul);
        }
        yield return new WaitForSeconds(0.5f);
    }

    float GroundY
    {
        get
        {
            RaycastHit2D h = Physics2D.Raycast(transform.position + Vector3.up * 0.5f, Vector2.down, 20f, Solid.Mask);
            return h.collider != null ? h.point.y : transform.position.y;
        }
    }

    // ---------------- Damage rules ----------------

    /// <summary>A stomp hurts, but can never take him down: he always keeps at least 1 health from stomps.</summary>
    public override void OnStomped(ZombieController hero)
    {
        float dmg = Mathf.Min(stompDamage, Health - 1f);
        if (dmg > 0f) base.TakeDamage(dmg);
        else ScoreEvents.RaiseMessage("Stomping won't finish him - BITE!");
    }

    public override void TakeDamage(float amount)
    {
        base.TakeDamage(amount);
    }

    protected override void OnInfected()
    {
        StopAllCoroutines();
        if (aimLine != null) aimLine.enabled = false;
        if (stunStars != null) stunStars.enabled = false;
        SetCollider(standSize);
        CameraFollow.Shake(0.6f, 0.6f);
        AudioManager.Play(Sfx.Explosion);
        ScoreEvents.RaiseMessage("ADAM SMASHER IS DOWN");
    }
}
